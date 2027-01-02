using BookingSimulator.Api.Domain;
using BookingSimulator.Api.Infra.Sync;
using BookingSimulator.Api.Shared.Errors;
using BookingSimulator.Api.Tests.TestSupport;
using BookingSimulator.Api.UseCase.Rooms;
using BookingSimulator.Api.UseCase.Sync;

namespace BookingSimulator.Api.Tests.Sync;

/// <summary>Phần HotelOps gọi vào: lấy yêu cầu đang chờ và báo kết quả.</summary>
public sealed class SyncRequestTests
{
    private static readonly TimeSpan SyncDelay = TimeSpan.FromSeconds(3);
    private readonly ManualClock clock = new();
    private readonly InMemorySyncRequestStore store;
    private readonly SyncRequestService service;
    private readonly RoomActionHandler handler;

    public SyncRequestTests()
    {
        store = new InMemorySyncRequestStore(clock);
        // Không có độ trễ: các test dưới đây kiểm tra luồng yêu cầu, độ trễ có test riêng.
        service = new SyncRequestService(store, clock, new RoomSyncPolicy(TimeSpan.FromDays(1), TimeSpan.Zero));
        handler = new RoomActionHandler(store);
    }

    /// <summary>@ears .sdd/features/booking-simulator/SPEC.md#REQ-212</summary>
    [Fact]
    public void List_defaults_to_pending_requests_oldest_first()
    {
        var first = handler.Execute(1, RoomAction.RESERVE, "v1");
        var second = handler.Execute(2, RoomAction.CANCEL, "v2");
        var done = handler.Execute(3, RoomAction.RESERVE, "v3");
        service.Report(done.RequestId, SyncStatus.APPLIED, null, null);

        var pending = service.List(null);
        var applied = service.List(SyncStatus.APPLIED);

        Assert.Equal([first.RequestId, second.RequestId], pending.Requests.Select(request => request.RequestId));
        Assert.Equal([done.RequestId], applied.Requests.Select(request => request.RequestId));
    }

    /// <summary>@ears .sdd/features/booking-simulator/SPEC.md#REQ-219</summary>
    [Fact]
    public void A_pending_request_is_hidden_from_hotelops_until_the_sync_delay_has_passed()
    {
        var delayed = new SyncRequestService(store, clock, new RoomSyncPolicy(TimeSpan.FromDays(1), SyncDelay));
        var request = handler.Execute(1, RoomAction.RESERVE, "v1");

        var justCreated = delayed.List(null);
        clock.Advance(SyncDelay - TimeSpan.FromMilliseconds(1));
        var almost = delayed.List(null);
        clock.Advance(TimeSpan.FromMilliseconds(1));
        var due = delayed.List(null);

        Assert.Empty(justCreated.Requests);
        Assert.Empty(almost.Requests);
        Assert.Equal([request.RequestId], due.Requests.Select(item => item.RequestId));
        Assert.Single(store.List(SyncStatus.PENDING_SYNC));
    }

    /// <summary>@ears .sdd/features/booking-simulator/SPEC.md#REQ-219</summary>
    [Fact]
    public void Only_due_requests_are_listed_and_listing_resolved_ones_is_not_delayed()
    {
        var delayed = new SyncRequestService(store, clock, new RoomSyncPolicy(TimeSpan.FromDays(1), SyncDelay));
        var older = handler.Execute(1, RoomAction.RESERVE, "v1");
        clock.Advance(TimeSpan.FromSeconds(2));
        var newer = handler.Execute(2, RoomAction.RESERVE, "v2");
        clock.Advance(TimeSpan.FromSeconds(1));

        Assert.Equal([older.RequestId], delayed.List(null).Requests.Select(item => item.RequestId));

        delayed.Report(newer.RequestId, SyncStatus.APPLIED, null, null);
        Assert.Equal([newer.RequestId], delayed.List(SyncStatus.APPLIED).Requests.Select(item => item.RequestId));
    }

    /// <summary>@ears .sdd/features/booking-simulator/SPEC.md#REQ-213</summary>
    [Fact]
    public void Reported_result_is_recorded_and_frees_the_room()
    {
        var request = handler.Execute(1, RoomAction.RESERVE, "v1");

        service.Report(request.RequestId, SyncStatus.REJECTED, " ROOM_NOT_READY ", "  Phòng chưa sẵn sàng ");

        var stored = Assert.Single(store.List(SyncStatus.REJECTED));
        Assert.Equal("ROOM_NOT_READY", stored.ErrorCode);
        Assert.Equal("Phòng chưa sẵn sàng", stored.Message);
        Assert.NotNull(stored.ResolvedAt);
        Assert.Empty(service.List(null).Requests);
        handler.Execute(1, RoomAction.RESERVE, "v2");
    }

    /// <summary>@ears .sdd/features/booking-simulator/SPEC.md#REQ-213</summary>
    [Fact]
    public void An_applied_result_carries_no_rejection_reason()
    {
        var request = handler.Execute(1, RoomAction.RESERVE, "v1");

        service.Report(request.RequestId, SyncStatus.APPLIED, "IGNORED", "ignored");

        var stored = Assert.Single(store.List(SyncStatus.APPLIED));
        Assert.Null(stored.ErrorCode);
        Assert.Null(stored.Message);
    }

    /// <summary>@ears .sdd/features/booking-simulator/SPEC.md#REQ-213</summary>
    [Fact]
    public void Repeating_the_same_result_is_harmless_but_a_different_one_is_refused()
    {
        var request = handler.Execute(1, RoomAction.RESERVE, "v1");
        service.Report(request.RequestId, SyncStatus.APPLIED, null, null);
        var resolvedAt = store.List(SyncStatus.APPLIED)[0].ResolvedAt;

        service.Report(request.RequestId, SyncStatus.APPLIED, null, null);
        var error = Assert.Throws<DomainRuleException>(
            () => service.Report(request.RequestId, SyncStatus.REJECTED, "X", null));

        Assert.Equal(ErrorCodes.SyncResultConflict, error.ErrorCode);
        Assert.Equal(resolvedAt, store.List(SyncStatus.APPLIED)[0].ResolvedAt);
        Assert.Empty(store.List(SyncStatus.REJECTED));
    }

    /// <summary>@ears .sdd/features/booking-simulator/SPEC.md#REQ-213</summary>
    [Fact]
    public void Unknown_request_is_not_found()
    {
        var error = Assert.Throws<DomainRuleException>(
            () => service.Report(Guid.NewGuid(), SyncStatus.APPLIED, null, null));

        Assert.Equal(ErrorCodes.SyncRequestNotFound, error.ErrorCode);
    }

    /// <summary>@ears .sdd/features/booking-simulator/SPEC.md#REQ-213</summary>
    [Theory]
    [InlineData(null)]
    [InlineData(SyncStatus.PENDING_SYNC)]
    public void Outcome_must_be_applied_or_rejected(SyncStatus? outcome)
    {
        var request = handler.Execute(1, RoomAction.RESERVE, "v1");

        var error = Assert.Throws<DomainRuleException>(() => service.Report(request.RequestId, outcome, null, null));

        Assert.Equal(ErrorCodes.ValidationError, error.ErrorCode);
        Assert.Single(store.List(SyncStatus.PENDING_SYNC));
    }

    /// <summary>@ears .sdd/features/booking-simulator/SPEC.md#REQ-213</summary>
    [Fact]
    public void Oversized_error_text_is_refused()
    {
        var request = handler.Execute(1, RoomAction.RESERVE, "v1");

        var error = Assert.Throws<DomainRuleException>(() => service.Report(
            request.RequestId, SyncStatus.REJECTED, new string('x', SyncRequestService.MaxErrorCodeLength + 1), null));

        Assert.Equal(ErrorCodes.ValidationError, error.ErrorCode);
    }

    [Fact]
    public async Task Only_one_of_many_concurrent_requests_for_a_room_is_accepted()
    {
        var results = await Task.WhenAll(Enumerable.Range(0, 50).Select(_ => Task.Run(
            () => store.TrySubmit(5, RoomAction.RESERVE, "v5"))));

        Assert.Single(results, request => request is not null);
        Assert.Single(store.List(SyncStatus.PENDING_SYNC));
    }

    [Fact]
    public void Old_results_are_trimmed_but_pending_requests_never_are()
    {
        var pending = handler.Execute(0, RoomAction.RESERVE, "v0");
        for (var room = 1L; room <= InMemorySyncRequestStore.MaxResolvedKept + 20; room++)
        {
            var request = handler.Execute(room, RoomAction.RESERVE, "v");
            service.Report(request.RequestId, SyncStatus.APPLIED, null, null);
        }

        Assert.Equal(InMemorySyncRequestStore.MaxResolvedKept, store.List(SyncStatus.APPLIED).Count);
        Assert.Equal(pending, Assert.Single(store.List(SyncStatus.PENDING_SYNC)));
    }
}
