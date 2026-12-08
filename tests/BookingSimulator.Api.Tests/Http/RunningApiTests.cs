using System.Diagnostics;
using System.Net;
using System.Net.Security;
using System.Net.Sockets;
using System.Security.Cryptography;
using System.Security.Cryptography.X509Certificates;
using System.Text;
using System.Text.Json;

namespace BookingSimulator.Api.Tests.Http;

/// <summary>
/// Chạy API thật (đúng <c>Program.cs</c>) trong một tiến trình riêng, trỏ tới HotelOps giả trên loopback.
/// Môi trường Production nên không đọc User Secrets: không bao giờ chạm HotelOps hay khóa thật.
/// </summary>
public sealed class RunningApiTests
{
    private const string Ok = "HTTP/1.1 200 OK\r\nContent-Type: application/json\r\nContent-Length: 2\r\nConnection: close\r\n\r\n[]";

    /// <summary>@ears .sdd/features/booking-simulator/SPEC.md#REQ-208</summary>
    [Fact]
    public async Task An_untrusted_certificate_is_refused_and_the_key_is_never_sent()
    {
        using var certificate = SelfSigned();
        using var hotelOps = new LoopbackHotelOps(Ok, certificate);
        await using var api = await RunningApi.StartAsync($"https://localhost:{hotelOps.Port}");

        var read = await api.Client.GetAsync("/api/rooms");
        var write = await api.PostActionAsync("""{"action":"RESERVE","rowVersion":"AAAA"}""");

        await AssertError(read, HttpStatusCode.BadGateway, "HOTELOPS_UNREACHABLE", "chứng chỉ");
        await AssertError(write, HttpStatusCode.BadGateway, "HOTELOPS_UNREACHABLE");
        Assert.True(hotelOps.Connections > 0);
        Assert.Empty(hotelOps.Requests);
    }

    /// <summary>@ears .sdd/features/booking-simulator/SPEC.md#REQ-208</summary>
    [Fact]
    public async Task Redirects_are_not_followed_so_the_key_stays_with_the_configured_address()
    {
        using var elsewhere = new LoopbackHotelOps(Ok);
        using var hotelOps = new LoopbackHotelOps(
            $"HTTP/1.1 307 Temporary Redirect\r\nLocation: http://127.0.0.1:{elsewhere.Port}/stolen\r\n"
            + "Content-Length: 0\r\nConnection: close\r\n\r\n");
        await using var api = await RunningApi.StartAsync($"http://127.0.0.1:{hotelOps.Port}");

        var read = await api.Client.GetAsync("/api/rooms");
        var write = await api.PostActionAsync("""{"action":"RESERVE","rowVersion":"AAAA"}""");

        await AssertError(read, HttpStatusCode.BadGateway, "HOTELOPS_UNREACHABLE");
        await AssertError(write, HttpStatusCode.Conflict, "HOTELOPS_REJECTED");
        Assert.Equal(2, hotelOps.Requests.Count);
        Assert.Equal(0, elsewhere.Connections);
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
    public async Task Invalid_input_is_rejected_before_anything_reaches_hotelops(string body)
    {
        using var hotelOps = new LoopbackHotelOps(Ok);
        await using var api = await RunningApi.StartAsync($"http://127.0.0.1:{hotelOps.Port}");

        var response = await api.PostActionAsync(body);

        var payload = await AssertError(response, HttpStatusCode.BadRequest, "VALIDATION_ERROR");
        Assert.DoesNotContain("BookingSimulator", payload, StringComparison.Ordinal);
        Assert.DoesNotContain("System.", payload, StringComparison.Ordinal);
        Assert.DoesNotContain("required", payload, StringComparison.OrdinalIgnoreCase);
        Assert.Equal(0, hotelOps.Connections);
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

    private static X509Certificate2 SelfSigned()
    {
        using var key = RSA.Create(2048);
        var request = new CertificateRequest("CN=localhost", key, HashAlgorithmName.SHA256, RSASignaturePadding.Pkcs1);
        using var certificate = request.CreateSelfSigned(DateTimeOffset.UtcNow.AddMinutes(-5), DateTimeOffset.UtcNow.AddHours(1));

        // SChannel không dùng được khóa tạm trong bộ nhớ nên phải nạp lại từ PFX.
        return X509CertificateLoader.LoadPkcs12(certificate.Export(X509ContentType.Pfx), null);
    }

    /// <summary>Máy chủ loopback trả đúng một phản hồi cố định và ghi lại những gì nhận được.</summary>
    private sealed class LoopbackHotelOps : IDisposable
    {
        private readonly TcpListener listener = new(IPAddress.Loopback, 0);
        private readonly string response;
        private readonly X509Certificate2? certificate;
        private int connections;

        public LoopbackHotelOps(string response, X509Certificate2? certificate = null)
        {
            this.response = response;
            this.certificate = certificate;
            listener.Start();
            _ = AcceptAsync();
        }

        public int Port => ((IPEndPoint)listener.LocalEndpoint).Port;

        public int Connections => Volatile.Read(ref connections);

        public System.Collections.Concurrent.ConcurrentQueue<string> Requests { get; } = new();

        public void Dispose() => listener.Stop();

        private async Task AcceptAsync()
        {
            try
            {
                while (true)
                {
                    var client = await listener.AcceptTcpClientAsync();
                    Interlocked.Increment(ref connections);
                    _ = ServeAsync(client);
                }
            }
            catch (Exception exception) when (exception is SocketException or ObjectDisposedException)
            {
                // Listener đã dừng.
            }
        }

        private async Task ServeAsync(TcpClient client)
        {
            using var owned = client;
            try
            {
                Stream stream = client.GetStream();
                if (certificate is not null)
                {
                    var tls = new SslStream(stream);
                    await tls.AuthenticateAsServerAsync(certificate);
                    stream = tls;
                }

                var buffer = new byte[8192];
                var read = await stream.ReadAsync(buffer);
                if (read == 0)
                {
                    return;
                }

                Requests.Enqueue(Encoding.ASCII.GetString(buffer, 0, read));
                await stream.WriteAsync(Encoding.ASCII.GetBytes(response));
                await stream.FlushAsync();
            }
            catch (Exception exception) when (exception is IOException or System.Security.Authentication.AuthenticationException)
            {
                // Phía gọi từ chối chứng chỉ và ngắt kết nối.
            }
        }
    }

    private sealed class RunningApi(Process process, HttpClient client) : IAsyncDisposable
    {
        public HttpClient Client => client;

        public Task<HttpResponseMessage> PostActionAsync(string body) =>
            client.PostAsync("/api/rooms/10/actions", new StringContent(body, Encoding.UTF8, "application/json"));

        public static async Task<RunningApi> StartAsync(string hotelOpsUrl)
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
            start.Environment["Integration__HotelOps__BaseUrl"] = hotelOpsUrl;
            start.Environment["Integration__HotelOps__ApiKey"] = "test-placeholder-not-a-real-key-0123456789";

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
