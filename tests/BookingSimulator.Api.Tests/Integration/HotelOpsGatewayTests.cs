using System.Net;
using System.Text;
using BookingSimulator.Api.Domain.Enums;
using BookingSimulator.Api.Infra.Integration;
using BookingSimulator.Api.UseCase.Ports;
using Microsoft.Extensions.Options;

namespace BookingSimulator.Api.Tests.Integration;

/// <summary>
/// Kiểm tra adapter với đúng hình dạng JSON của HotelOps <c>/api/v2/pms</c> (HTTP giả, không phải bằng
/// chứng tích hợp thật).
/// </summary>
public sealed class HotelOpsGatewayTests
{
    private const string BaseUrl = "http://hotelops.test";
    private const string Key = "unit-test-placeholder-not-a-real-key";

    /// <summary>@ears .sdd/features/booking-simulator/SPEC.md#REQ-208</summary>
    [Fact]
    public async Task Reads_and_commands_use_only_the_system_key()
    {
        var handler = new StubHotelOps();
        var gateway = NewGateway(handler, Key);

        var snapshot = await gateway.ReadSnapshotAsync(BaseUrl);
        var result = await gateway.SendAsync(BaseUrl, Reserve());

        var room = Assert.Single(snapshot.Rooms);
        Assert.Equal("DVBV", room.State.BranchCode);
        Assert.Equal(HotelOpsOutcome.SUCCESS, result.Outcome);
        Assert.Equal(
            ["/api/v2/pms/branches", "/api/v2/pms/rooms", "/api/v2/pms/rooms/10/actions/reserve"],
            handler.Paths);
        Assert.All(handler.Keys, key => Assert.Equal(Key, key));
        Assert.False(handler.SentAuthorizationHeader);
    }

    /// <summary>@ears .sdd/features/booking-simulator/SPEC.md#REQ-204</summary>
    [Theory]
    [InlineData("READY", "READY", RoomStatus.READY, null)]
    [InlineData("DIRTY", "PENDING_CLEANING", RoomStatus.NEEDS_CLEANING, null)]
    [InlineData("DIRTY", "CLEANING_IN_PROGRESS", RoomStatus.NEEDS_CLEANING, null)]
    [InlineData("DIRTY", "PENDING_INSPECTION", RoomStatus.NEEDS_CLEANING, null)]
    [InlineData("DIRTY", "REWORK_REQUIRED", RoomStatus.NEEDS_CLEANING, null)]
    [InlineData("OUT_OF_SERVICE", "BLOCKED", RoomStatus.MAINTENANCE, null)]
    [InlineData("READY", "INACTIVE", RoomStatus.OUT_OF_SERVICE, null)]
    [InlineData("RESERVED", "READY", RoomStatus.RESERVED, null)]
    [InlineData("OCCUPIED", "BLOCKED", RoomStatus.OCCUPIED, "BLOCKED")]
    [InlineData("RESERVED", "PENDING_CLEANING", RoomStatus.RESERVED, "PENDING_CLEANING")]
    [InlineData("OCCUPIED", "CLEANING_IN_PROGRESS", RoomStatus.OCCUPIED, "CLEANING_IN_PROGRESS")]
    public void Room_status_matches_the_hotelops_reception_board(
        string operationalStatus, string readiness, RoomStatus status, string? secondary)
    {
        Assert.Equal(status, HotelOpsGateway.MapStatus(operationalStatus, readiness));
        Assert.Equal(secondary, HotelOpsGateway.SecondaryReadiness(operationalStatus, readiness));
    }

    [Fact]
    public async Task Rejected_key_means_the_command_did_not_run()
    {
        var gateway = NewGateway(new StubHotelOps { Status = HttpStatusCode.Unauthorized }, Key);

        var result = await gateway.SendAsync(BaseUrl, Reserve());

        Assert.Equal(HotelOpsOutcome.NOT_SENT, result.Outcome);
        Assert.Equal("PMS_KEY_REJECTED", result.ErrorCode);
        var error = await Assert.ThrowsAsync<HotelOpsUnavailableException>(() => gateway.ReadSnapshotAsync(BaseUrl));
        Assert.Contains("API Key", error.Message, StringComparison.Ordinal);
        Assert.DoesNotContain(Key, error.Message, StringComparison.Ordinal);
    }

    [Fact]
    public async Task Without_a_key_nothing_is_sent()
    {
        var handler = new StubHotelOps();
        var gateway = NewGateway(handler, null);

        var result = await gateway.SendAsync(BaseUrl, Reserve());

        Assert.False(gateway.IsConfigured);
        Assert.Equal(HotelOpsOutcome.NOT_SENT, result.Outcome);
        await Assert.ThrowsAsync<HotelOpsUnavailableException>(() => gateway.ReadSnapshotAsync(BaseUrl));
        Assert.Empty(handler.Paths);
    }

    private static HotelOpsCommand Reserve() => new("reserve", 10, Guid.NewGuid(), "AAAA");

    private static HotelOpsGateway NewGateway(HttpMessageHandler handler, string? key) => new(
        new SingleClientFactory(handler),
        new FixedOptions(new HotelOpsOptions { ApiKey = key }));

    private sealed class StubHotelOps : HttpMessageHandler
    {
        public HttpStatusCode Status { get; init; } = HttpStatusCode.OK;

        public List<string> Paths { get; } = [];

        public List<string> Keys { get; } = [];

        public bool SentAuthorizationHeader { get; private set; }

        protected override Task<HttpResponseMessage> SendAsync(
            HttpRequestMessage request,
            CancellationToken cancellationToken)
        {
            var path = request.RequestUri!.AbsolutePath;
            Paths.Add(path);
            Keys.AddRange(request.Headers.GetValues(HotelOpsGateway.ApiKeyHeader));
            SentAuthorizationHeader |= request.Headers.Authorization is not null;

            var body = path switch
            {
                "/api/v2/pms/branches" => """[{"branchId":413,"code":"DVBV","name":"Chi nhánh Bùi Viện"}]""",
                "/api/v2/pms/rooms" => """[{"roomId":10,"branchId":413,"code":"101","operationalStatus":"READY","turnoverNo":1,"rowVersion":"AAAA","readiness":"READY","isBlocked":false,"floor":"Tầng 1","floorNumber":1,"roomTypeCode":"STD","roomTypeName":"Standard","capacity":2,"cleaningStatus":null}]""",
                _ => "{}",
            };

            return Task.FromResult(new HttpResponseMessage(Status)
            {
                Content = new StringContent(body, Encoding.UTF8, "application/json"),
            });
        }
    }

    private sealed class SingleClientFactory(HttpMessageHandler handler) : IHttpClientFactory
    {
        public HttpClient CreateClient(string name) => new(handler, disposeHandler: false);
    }

    private sealed class FixedOptions(HotelOpsOptions value) : IOptionsMonitor<HotelOpsOptions>
    {
        public HotelOpsOptions CurrentValue => value;

        public HotelOpsOptions Get(string? name) => value;

        public IDisposable? OnChange(Action<HotelOpsOptions, string?> listener) => null;
    }
}
