using System.Diagnostics;
using System.Net;
using System.Net.Sockets;
using System.Text;
using System.Text.Json;

namespace BookingSimulator.Api.Tests.Http;

/// <summary>
/// Chạy API thật (đúng <c>Program.cs</c>) trong một tiến trình riêng. Môi trường Production nên không đọc User
/// Secrets: không bao giờ chạm khóa thật. Một máy chủ loopback đóng vai HotelOps cũ để chứng minh Simulator
/// không còn gọi ra ngoài.
/// </summary>
public sealed class RunningApiTests
{
    private const string SyncKey = "test-sync-key-0123456789";

    private const string TwoRooms = """
        {"rooms":[
          {"roomId":10,"branchId":413,"branchCode":"DVBV","branchName":"Chi nhánh Bùi Viện","code":"101",
           "operationalStatus":"READY","readiness":"READY","isBlocked":false,"rowVersion":"AAAA",
           "floor":"Tầng 1","floorNumber":1,"roomTypeCode":"STD","roomTypeName":"Standard","capacity":2,"cleaningStatus":null},
          {"roomId":11,"branchId":413,"branchCode":"DVBV","branchName":"Chi nhánh Bùi Viện","code":"102",
           "operationalStatus":"RESERVED","readiness":"PENDING_CLEANING","isBlocked":false,"rowVersion":"BBBB",
           "floor":"Tầng 1","floorNumber":1,"roomTypeCode":"STD","roomTypeName":"Standard","capacity":2,"cleaningStatus":null}
        ]}
        """;

    /// <summary>
    /// Mô hình một chiều: HotelOps đẩy phòng và đồng bộ yêu cầu, Simulator không bao giờ mở kết nối ra ngoài, kể cả
    /// khi máy còn cấu hình cũ trỏ tới HotelOps.
    /// @ears .sdd/features/booking-simulator/SPEC.md#REQ-217
    /// </summary>
    [Fact]
    public async Task The_simulator_never_connects_out_even_with_the_old_hotelops_setting_present()
    {
        using var oldHotelOps = new LoopbackServer();
        await using var api = await RunningApi.StartAsync(SyncKey, legacyHotelOpsUrl: $"http://127.0.0.1:{oldHotelOps.Port}");

        await api.Client.GetAsync("/api/rooms");
        await api.Sync(HttpMethod.Put, "/api/sync/rooms", TwoRooms);
        await api.Client.GetAsync("/api/rooms");
        await api.PostActionAsync("""{"action":"RESERVE","rowVersion":"AAAA"}""");
        await api.Sync(HttpMethod.Get, "/api/sync/requests");
        await Task.Delay(500);

        Assert.Equal(0, oldHotelOps.Connections);
    }

    /// <summary>@ears .sdd/features/booking-simulator/SPEC.md#REQ-209</summary>
    [Fact]
    public async Task The_board_is_refused_until_hotelops_pushes_the_rooms()
    {
        await using var api = await RunningApi.StartAsync(SyncKey);

        var response = await api.Client.GetAsync("/api/rooms");

        await AssertError(response, HttpStatusCode.ServiceUnavailable, "ROOMS_NOT_SYNCED");
    }

    /// <summary>
    /// @ears .sdd/features/booking-simulator/SPEC.md#REQ-216
    /// @ears .sdd/features/booking-simulator/SPEC.md#REQ-203
    /// </summary>
    [Fact]
    public async Task Pushed_rooms_appear_on_the_board_with_reception_statuses_and_row_versions()
    {
        await using var api = await RunningApi.StartAsync(SyncKey);

        var push = await api.Sync(HttpMethod.Put, "/api/sync/rooms", TwoRooms);
        var board = JsonDocument.Parse(await (await api.Client.GetAsync("/api/rooms")).Content.ReadAsStringAsync());

        Assert.Equal(HttpStatusCode.NoContent, push.StatusCode);
        var rooms = board.RootElement.GetProperty("rooms").EnumerateArray().ToList();
        Assert.False(board.RootElement.GetProperty("stale").GetBoolean());
        Assert.Equal(["101", "102"], rooms.Select(item => item.GetProperty("room").GetProperty("roomCode").GetString()));
        Assert.Equal("READY", rooms[0].GetProperty("room").GetProperty("status").GetString());
        Assert.Equal("AAAA", rooms[0].GetProperty("rowVersion").GetString());
        Assert.Equal(["RESERVE"], rooms[0].GetProperty("availableActions").EnumerateArray().Select(a => a.GetString()));
        Assert.Equal("RESERVED", rooms[1].GetProperty("room").GetProperty("status").GetString());
        Assert.Equal("PENDING_CLEANING", rooms[1].GetProperty("room").GetProperty("secondaryReadiness").GetString());
        Assert.False(rooms[0].GetProperty("room").TryGetProperty("turnoverNo", out _));
    }

    /// <summary>@ears .sdd/features/booking-simulator/SPEC.md#REQ-216</summary>
    [Theory]
    [InlineData("""{}""")]
    [InlineData("""{"rooms":null}""")]
    [InlineData("""{"rooms":[null]}""")]
    [InlineData("""{"rooms":[{"roomId":1}]}""")]
    [InlineData("""{"rooms":[{"roomId":"abc"}]}""")]
    [InlineData("""{"rooms":"x"}""")]
    [InlineData("""{"rooms":""")]
    [InlineData("null")]
    [InlineData("")]
    public async Task A_bad_push_is_refused_and_the_previous_rooms_stay(string body)
    {
        await using var api = await RunningApi.StartAsync(SyncKey);
        await api.Sync(HttpMethod.Put, "/api/sync/rooms", TwoRooms);

        var response = await api.Sync(HttpMethod.Put, "/api/sync/rooms", body);

        var payload = await AssertError(response, HttpStatusCode.BadRequest, "VALIDATION_ERROR");
        Assert.DoesNotContain("BookingSimulator", payload, StringComparison.Ordinal);
        Assert.DoesNotContain("System.", payload, StringComparison.Ordinal);
        var board = JsonDocument.Parse(await (await api.Client.GetAsync("/api/rooms")).Content.ReadAsStringAsync());
        Assert.Equal(2, board.RootElement.GetProperty("rooms").GetArrayLength());
    }

    /// <summary>@ears .sdd/features/booking-simulator/SPEC.md#REQ-216</summary>
    [Fact]
    public async Task A_push_names_the_room_and_field_that_is_wrong()
    {
        await using var api = await RunningApi.StartAsync(SyncKey);

        var response = await api.Sync(HttpMethod.Put, "/api/sync/rooms",
            """{"rooms":[{"roomId":1,"branchCode":"DVBV","code":"101","operationalStatus":"READY","readiness":"READY"}]}""");

        var payload = await AssertError(response, HttpStatusCode.BadRequest, "VALIDATION_ERROR");
        Assert.Contains("Phòng thứ 1 thiếu rowVersion", payload, StringComparison.Ordinal);
    }

    /// <summary>@ears .sdd/features/booking-simulator/SPEC.md#REQ-209</summary>
    [Fact]
    public async Task Rooms_not_pushed_for_a_while_are_marked_stale_and_offer_no_action_until_pushed_again()
    {
        await using var api = await RunningApi.StartAsync(SyncKey, staleAfterSeconds: 1);
        await api.Sync(HttpMethod.Put, "/api/sync/rooms", TwoRooms);

        await Task.Delay(TimeSpan.FromSeconds(1.6));
        var stale = JsonDocument.Parse(await (await api.Client.GetAsync("/api/rooms")).Content.ReadAsStringAsync());
        await api.Sync(HttpMethod.Put, "/api/sync/rooms", TwoRooms);
        var fresh = JsonDocument.Parse(await (await api.Client.GetAsync("/api/rooms")).Content.ReadAsStringAsync());

        Assert.True(stale.RootElement.GetProperty("stale").GetBoolean());
        Assert.All(stale.RootElement.GetProperty("rooms").EnumerateArray(),
            item => Assert.Equal(0, item.GetProperty("availableActions").GetArrayLength()));
        Assert.False(fresh.RootElement.GetProperty("stale").GetBoolean());
        Assert.NotEqual(0, fresh.RootElement.GetProperty("rooms")[0].GetProperty("availableActions").GetArrayLength());
    }

    /// <summary>@ears .sdd/features/booking-simulator/SPEC.md#REQ-211</summary>
    [Fact]
    public async Task An_action_is_queued_for_hotelops_and_the_room_shows_it_is_waiting()
    {
        await using var api = await RunningApi.StartAsync(SyncKey);
        await api.Sync(HttpMethod.Put, "/api/sync/rooms", TwoRooms);

        var first = await api.PostActionAsync("""{"action":"RESERVE","rowVersion":"AAAA"}""");
        var second = await api.PostActionAsync("""{"action":"CANCEL","rowVersion":"AAAA"}""");
        var board = JsonDocument.Parse(await (await api.Client.GetAsync("/api/rooms")).Content.ReadAsStringAsync());

        Assert.Equal(HttpStatusCode.Accepted, first.StatusCode);
        using var queued = JsonDocument.Parse(await first.Content.ReadAsStringAsync());
        Assert.Equal("PENDING_SYNC", queued.RootElement.GetProperty("status").GetString());
        Assert.Equal(10, queued.RootElement.GetProperty("roomId").GetInt64());
        Assert.Equal("AAAA", queued.RootElement.GetProperty("rowVersion").GetString());
        await AssertError(second, HttpStatusCode.Conflict, "SYNC_PENDING");
        var waiting = board.RootElement.GetProperty("rooms")[0];
        Assert.Equal("PENDING_SYNC", waiting.GetProperty("sync").GetProperty("status").GetString());
        Assert.Equal(0, waiting.GetProperty("availableActions").GetArrayLength());
    }

    /// <summary>@ears .sdd/features/booking-simulator/SPEC.md#REQ-219</summary>
    [Fact]
    public async Task The_sync_delay_applies_both_ways_when_configured()
    {
        await using var api = await RunningApi.StartAsync(SyncKey, delaySeconds: 1);
        await api.Sync(HttpMethod.Put, "/api/sync/rooms", TwoRooms);

        // Danh sách HotelOps đẩy lần sau chỉ hiện sau độ trễ.
        await api.Sync(HttpMethod.Put, "/api/sync/rooms", TwoRooms.Replace("\"operationalStatus\":\"READY\"", "\"operationalStatus\":\"OCCUPIED\""));
        var before = await StatusOfFirstRoom(api);
        await Task.Delay(TimeSpan.FromSeconds(1.3));
        var after = await StatusOfFirstRoom(api);

        // Yêu cầu của Booking hiện ngay trên Booking nhưng HotelOps chỉ thấy sau độ trễ.
        var queued = await api.PostActionAsync("""{"action":"CANCEL","rowVersion":"BBBB"}""", roomId: 11);
        var seenAtOnce = RequestsOf(await (await api.Sync(HttpMethod.Get, "/api/sync/requests")).Content.ReadAsStringAsync());
        await Task.Delay(TimeSpan.FromSeconds(1.3));
        var seenLater = RequestsOf(await (await api.Sync(HttpMethod.Get, "/api/sync/requests")).Content.ReadAsStringAsync());

        Assert.Equal("READY", before);
        Assert.Equal("OCCUPIED", after);
        Assert.Equal(HttpStatusCode.Accepted, queued.StatusCode);
        Assert.Equal("[]", seenAtOnce);
        Assert.NotEqual("[]", seenLater);
    }

    private static async Task<string?> StatusOfFirstRoom(RunningApi api)
    {
        using var board = JsonDocument.Parse(await (await api.Client.GetAsync("/api/rooms")).Content.ReadAsStringAsync());
        return board.RootElement.GetProperty("rooms")[0].GetProperty("room").GetProperty("status").GetString();
    }

    /// <summary>
    /// @ears .sdd/features/booking-simulator/SPEC.md#REQ-212
    /// @ears .sdd/features/booking-simulator/SPEC.md#REQ-213
    /// </summary>
    [Fact]
    public async Task Hotelops_pulls_pending_requests_and_reports_the_result()
    {
        await using var api = await RunningApi.StartAsync(SyncKey);
        var id = await api.QueueAsync();

        var pulled = await api.Sync(HttpMethod.Get, "/api/sync/requests");
        var report = await api.Sync(HttpMethod.Put, $"/api/sync/requests/{id}/result", """{"outcome":"APPLIED"}""");
        var repeated = await api.Sync(HttpMethod.Put, $"/api/sync/requests/{id}/result", """{"outcome":"APPLIED"}""");
        var changed = await api.Sync(
            HttpMethod.Put, $"/api/sync/requests/{id}/result", """{"outcome":"REJECTED","errorCode":"X"}""");
        var after = await api.Sync(HttpMethod.Get, "/api/sync/requests");
        var applied = await api.Sync(HttpMethod.Get, "/api/sync/requests?status=APPLIED");

        Assert.Equal(HttpStatusCode.OK, pulled.StatusCode);
        using var pending = JsonDocument.Parse(await pulled.Content.ReadAsStringAsync());
        var request = Assert.Single(pending.RootElement.GetProperty("requests").EnumerateArray());
        Assert.Equal(id, request.GetProperty("requestId").GetString());
        Assert.Equal(HttpStatusCode.NoContent, report.StatusCode);
        Assert.Equal(HttpStatusCode.NoContent, repeated.StatusCode);
        await AssertError(changed, HttpStatusCode.Conflict, "SYNC_RESULT_CONFLICT");
        Assert.Equal("[]", RequestsOf(await after.Content.ReadAsStringAsync()));
        Assert.Contains(id, await applied.Content.ReadAsStringAsync(), StringComparison.Ordinal);
    }

    /// <summary>@ears .sdd/features/booking-simulator/SPEC.md#REQ-213</summary>
    [Theory]
    [InlineData("""{}""")]
    [InlineData("""{"outcome":"PENDING_SYNC"}""")]
    [InlineData("""{"outcome":"DONE"}""")]
    [InlineData("""{"outcome":""")]
    [InlineData("")]
    public async Task A_bad_result_report_is_refused_and_the_request_stays_pending(string body)
    {
        await using var api = await RunningApi.StartAsync(SyncKey);
        var id = await api.QueueAsync();

        var response = await api.Sync(HttpMethod.Put, $"/api/sync/requests/{id}/result", body);
        var missing = await api.Sync(
            HttpMethod.Put, $"/api/sync/requests/{Guid.NewGuid()}/result", """{"outcome":"APPLIED"}""");

        await AssertError(response, HttpStatusCode.BadRequest, "VALIDATION_ERROR");
        await AssertError(missing, HttpStatusCode.NotFound, "SYNC_REQUEST_NOT_FOUND");
        var stillPending = await (await api.Sync(HttpMethod.Get, "/api/sync/requests")).Content.ReadAsStringAsync();
        Assert.Contains(id, stillPending, StringComparison.Ordinal);
    }

    /// <summary>@ears .sdd/features/booking-simulator/SPEC.md#REQ-215</summary>
    [Theory]
    [InlineData(null)]
    [InlineData("wrong-key")]
    [InlineData("test-sync-key-0123456789-extra")]
    public async Task The_sync_api_refuses_a_missing_or_wrong_key(string? key)
    {
        await using var api = await RunningApi.StartAsync(SyncKey);
        await api.QueueAsync();

        var pushRooms = await api.Sync(HttpMethod.Put, "/api/sync/rooms", TwoRooms, key ?? "");
        var read = await api.Sync(HttpMethod.Get, "/api/sync/requests", key: key ?? "");
        var write = await api.Sync(
            HttpMethod.Put, $"/api/sync/requests/{Guid.NewGuid()}/result", """{"outcome":"APPLIED"}""", key ?? "");

        var payload = await AssertError(read, HttpStatusCode.Unauthorized, "SYNC_KEY_REJECTED");
        await AssertError(write, HttpStatusCode.Unauthorized, "SYNC_KEY_REJECTED");
        await AssertError(pushRooms, HttpStatusCode.Unauthorized, "SYNC_KEY_REJECTED");
        Assert.DoesNotContain(SyncKey, payload, StringComparison.Ordinal);
        await AssertError(await api.Client.GetAsync("/api/rooms"), HttpStatusCode.ServiceUnavailable, "ROOMS_NOT_SYNCED");
    }

    /// <summary>@ears .sdd/features/booking-simulator/SPEC.md#REQ-215</summary>
    [Fact]
    public async Task Without_a_configured_sync_key_the_sync_api_is_closed_to_everyone()
    {
        await using var api = await RunningApi.StartAsync(syncKey: null);

        var withEmptyKey = await api.Sync(HttpMethod.Get, "/api/sync/requests", key: "");
        var withAnyKey = await api.Sync(HttpMethod.Put, "/api/sync/rooms", TwoRooms, "anything");

        await AssertError(withEmptyKey, HttpStatusCode.ServiceUnavailable, "SYNC_NOT_CONFIGURED");
        await AssertError(withAnyKey, HttpStatusCode.ServiceUnavailable, "SYNC_NOT_CONFIGURED");
    }

    /// <summary>@ears .sdd/features/booking-simulator/SPEC.md#REQ-210</summary>
    [Theory]
    [InlineData("""{"rowVersion":"AAAA"}""")]
    [InlineData("""{"action":"RESERVE"}""")]
    [InlineData("""{"action":"RESERVE","rowVersion":"  "}""")]
    [InlineData("""{"action":"MOVE","rowVersion":"AAAA"}""")]
    [InlineData("""{"action":1,"rowVersion":"AAAA"}""")]
    [InlineData("""{"action":""")]
    [InlineData("")]
    [InlineData("null")]
    public async Task Invalid_input_is_rejected_and_nothing_is_queued(string body)
    {
        await using var api = await RunningApi.StartAsync(SyncKey);

        var response = await api.PostActionAsync(body);

        var payload = await AssertError(response, HttpStatusCode.BadRequest, "VALIDATION_ERROR");
        Assert.DoesNotContain("BookingSimulator", payload, StringComparison.Ordinal);
        Assert.DoesNotContain("System.", payload, StringComparison.Ordinal);
        Assert.DoesNotContain("required", payload, StringComparison.OrdinalIgnoreCase);
        Assert.Equal("[]", RequestsOf(await (await api.Sync(HttpMethod.Get, "/api/sync/requests")).Content.ReadAsStringAsync()));
    }

    private static string RequestsOf(string json)
    {
        using var document = JsonDocument.Parse(json);
        return document.RootElement.GetProperty("requests").GetRawText();
    }

    private static async Task<string> AssertError(
        HttpResponseMessage response, HttpStatusCode status, string code, string? messagePart = null)
    {
        var payload = await response.Content.ReadAsStringAsync();
        Assert.Equal(status, response.StatusCode);
        using var document = JsonDocument.Parse(payload);
        var root = document.RootElement;
        Assert.Equal(code, root.GetProperty("error_code").GetString());
        Assert.False(string.IsNullOrWhiteSpace(root.GetProperty("request_id").GetString()));
        Assert.True(root.TryGetProperty("timestamp", out _));
        var message = root.GetProperty("message").GetString();
        Assert.False(string.IsNullOrWhiteSpace(message));
        if (messagePart is not null)
        {
            Assert.Contains(messagePart, message, StringComparison.Ordinal);
        }

        return payload;
    }

    /// <summary>Máy chủ loopback chỉ đếm số kết nối đến.</summary>
    private sealed class LoopbackServer : IDisposable
    {
        private readonly TcpListener listener = new(IPAddress.Loopback, 0);
        private int connections;

        public LoopbackServer()
        {
            listener.Start();
            _ = AcceptAsync();
        }

        public int Port => ((IPEndPoint)listener.LocalEndpoint).Port;

        public int Connections => Volatile.Read(ref connections);

        public void Dispose() => listener.Stop();

        private async Task AcceptAsync()
        {
            try
            {
                while (true)
                {
                    using var client = await listener.AcceptTcpClientAsync();
                    Interlocked.Increment(ref connections);
                }
            }
            catch (Exception exception) when (exception is SocketException or ObjectDisposedException)
            {
                // Listener đã dừng.
            }
        }
    }

    private sealed class RunningApi(Process process, HttpClient client) : IAsyncDisposable
    {
        public HttpClient Client => client;

        public Task<HttpResponseMessage> PostActionAsync(string body, long roomId = 10) =>
            client.PostAsync($"/api/rooms/{roomId}/actions", new StringContent(body, Encoding.UTF8, "application/json"));

        /// <summary>Đặt phòng 10 và trả mã yêu cầu chờ đồng bộ.</summary>
        public async Task<string> QueueAsync()
        {
            var response = await PostActionAsync("""{"action":"RESERVE","rowVersion":"AAAA"}""");
            using var document = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
            return document.RootElement.GetProperty("requestId").GetString()!;
        }

        /// <summary>Gọi API đồng bộ như HotelOps; <paramref name="key"/> rỗng thì không gửi header khóa.</summary>
        public Task<HttpResponseMessage> Sync(HttpMethod method, string path, string? body = null, string key = SyncKey)
        {
            var request = new HttpRequestMessage(method, path);
            if (key.Length > 0)
            {
                request.Headers.Add("X-Booking-Sync-Key", key);
            }

            if (body is not null)
            {
                request.Content = new StringContent(body, Encoding.UTF8, "application/json");
            }

            return client.SendAsync(request);
        }

        public static async Task<RunningApi> StartAsync(
            string? syncKey, int? staleAfterSeconds = null, string? legacyHotelOpsUrl = null, int delaySeconds = 0)
        {
            var start = new ProcessStartInfo("dotnet")
            {
                WorkingDirectory = AppContext.BaseDirectory,
                RedirectStandardOutput = true,
                UseShellExecute = false,
            };
            start.ArgumentList.Add(Path.Combine(AppContext.BaseDirectory, "BookingSimulator.Api.dll"));
            start.ArgumentList.Add("--urls=http://127.0.0.1:0");
            start.Environment["ASPNETCORE_ENVIRONMENT"] = "Production";
            start.Environment["DOTNET_ENVIRONMENT"] = "Production";
            if (legacyHotelOpsUrl is not null)
            {
                // Cấu hình của bản cũ còn trên máy: Simulator phải bỏ qua, không được kết nối tới đó.
                start.Environment["Integration__HotelOps__BaseUrl"] = legacyHotelOpsUrl;
                start.Environment["Integration__HotelOps__ApiKey"] = "test-placeholder-not-a-real-key-0123456789";
            }

            if (syncKey is not null)
            {
                start.Environment["Integration__BookingSync__ApiKey"] = syncKey;
            }

            // Các test khác không muốn chờ độ trễ đồng bộ; test về độ trễ tự đặt giá trị riêng.
            start.Environment["Integration__BookingSync__DelaySeconds"] = delaySeconds.ToString();

            if (staleAfterSeconds is not null)
            {
                start.Environment["Integration__BookingSync__StaleAfterSeconds"] = staleAfterSeconds.ToString();
            }

            var process = Process.Start(start)!;
            var listening = new TaskCompletionSource<string>(TaskCreationOptions.RunContinuationsAsynchronously);
            process.OutputDataReceived += (_, line) =>
            {
                const string marker = "Now listening on: ";
                var at = line.Data?.IndexOf(marker, StringComparison.Ordinal) ?? -1;
                if (at >= 0)
                {
                    listening.TrySetResult(line.Data![(at + marker.Length)..].Trim());
                }
            };
            process.BeginOutputReadLine();

            try
            {
                var address = await listening.Task.WaitAsync(TimeSpan.FromSeconds(30));
                return new RunningApi(process, new HttpClient { BaseAddress = new Uri(address) });
            }
            catch
            {
                process.Kill(entireProcessTree: true);
                process.Dispose();
                throw;
            }
        }

        public async ValueTask DisposeAsync()
        {
            client.Dispose();
            process.Kill(entireProcessTree: true);
            await process.WaitForExitAsync();
            process.Dispose();
        }
    }
}
