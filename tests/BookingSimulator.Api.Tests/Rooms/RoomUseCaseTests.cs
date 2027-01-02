using BookingSimulator.Api.Domain;
using BookingSimulator.Api.Domain.Entities;
using BookingSimulator.Api.Domain.Enums;
using BookingSimulator.Api.Infra.Sync;
using BookingSimulator.Api.Shared.Errors;
using BookingSimulator.Api.Tests.TestSupport;
using BookingSimulator.Api.UseCase.Ports;
using BookingSimulator.Api.UseCase.Rooms;
using BookingSimulator.Api.UseCase.Sync;

namespace BookingSimulator.Api.Tests.Rooms;

public sealed class RoomUseCaseTests
{
    private readonly ManualClock clock = new();
    private readonly InMemoryRoomSnapshotStore snapshots;
    private readonly InMemorySyncRequestStore requests;
    private readonly RoomSyncPolicy policy = new(TimeSpan.FromDays(1), TimeSpan.Zero);

    public RoomUseCaseTests()
    {
        snapshots = new InMemoryRoomSnapshotStore(clock, policy);
        requests = new InMemorySyncRequestStore(clock);
    }

    private static HotelOpsRoom Room(
        long id, string code, RoomStatus status, bool blocked = false, string branch = "CN1", int floor = 1) =>
        new(new HotelOpsRoomState(id, 1, branch, branch, code, floor, $"Tầng {floor}", "STD", "Standard", 2,
            status, blocked, null), $"v{id}");

    private RoomBoardQuery Board(TimeSpan? staleAfter = null) =>
        new(snapshots, requests, clock, policy with { StaleAfter = staleAfter ?? policy.StaleAfter });

    /// <summary>@ears .sdd/features/booking-simulator/SPEC.md#REQ-203</summary>
    [Fact]
    public void Board_is_ordered_and_carries_row_version()
    {
        snapshots.Replace(
        [
            Room(3, "201", RoomStatus.NEEDS_CLEANING, floor: 2),
            Room(2, "102", RoomStatus.OCCUPIED),
            Room(1, "101", RoomStatus.READY),
        ]);

        var board = Board().Get();

        Assert.Equal(["101", "102", "201"], board.Rooms.Select(item => item.Room.RoomCode));
        Assert.Equal("v1", board.Rooms[0].RowVersion);
        Assert.Equal(clock.GetUtcNow(), board.ReadAt);
        Assert.False(board.Stale);
        Assert.All(board.Rooms, item => Assert.Null(item.Sync));
    }

    /// <summary>@ears .sdd/features/booking-simulator/SPEC.md#REQ-203</summary>
    [Fact]
    public void A_new_push_replaces_the_whole_previous_list()
    {
        snapshots.Replace([Room(1, "101", RoomStatus.READY), Room(2, "102", RoomStatus.READY)]);
        clock.Advance(TimeSpan.FromSeconds(5));
        snapshots.Replace([Room(2, "102", RoomStatus.OCCUPIED)]);

        var board = Board().Get();

        var only = Assert.Single(board.Rooms);
        Assert.Equal((RoomStatus.OCCUPIED, "102"), (only.Room.Status, only.Room.RoomCode));
        Assert.Equal(clock.GetUtcNow(), board.ReadAt);
    }

    /// <summary>@ears .sdd/features/booking-simulator/SPEC.md#REQ-205</summary>
    [Theory]
    [InlineData(RoomStatus.READY, false, new[] { RoomAction.RESERVE })]
    [InlineData(RoomStatus.READY, true, new RoomAction[0])]
    [InlineData(RoomStatus.RESERVED, false, new[] { RoomAction.CANCEL })]
    [InlineData(RoomStatus.OCCUPIED, false, new RoomAction[0])]
    [InlineData(RoomStatus.NEEDS_CLEANING, false, new RoomAction[0])]
    [InlineData(RoomStatus.MAINTENANCE, false, new RoomAction[0])]
    [InlineData(RoomStatus.OUT_OF_SERVICE, false, new RoomAction[0])]
    public void Actions_follow_room_status(RoomStatus status, bool blocked, RoomAction[] expected) =>
        Assert.Equal(expected, RoomBoardQuery.ActionsFor(Room(1, "101", status, blocked).State));

    /// <summary>@ears .sdd/features/booking-simulator/SPEC.md#REQ-209</summary>
    [Fact]
    public void Board_is_refused_until_hotelops_has_pushed_the_rooms()
    {
        var error = Assert.Throws<DomainRuleException>(() => Board().Get());

        Assert.Equal(ErrorCodes.RoomsNotSynced, error.ErrorCode);
    }

    /// <summary>@ears .sdd/features/booking-simulator/SPEC.md#REQ-209</summary>
    [Fact]
    public void An_old_push_is_marked_stale_and_offers_no_action()
    {
        snapshots.Replace([Room(1, "101", RoomStatus.READY), Room(2, "102", RoomStatus.RESERVED)]);
        var limit = TimeSpan.FromSeconds(60);

        clock.Advance(limit);
        var onTheLimit = Board(limit).Get();
        clock.Advance(TimeSpan.FromSeconds(1));
        var tooOld = Board(limit).Get();

        Assert.False(onTheLimit.Stale);
        Assert.All(onTheLimit.Rooms, item => Assert.NotEmpty(item.AvailableActions));
        Assert.True(tooOld.Stale);
        Assert.Equal(2, tooOld.Rooms.Count);
        Assert.All(tooOld.Rooms, item => Assert.Empty(item.AvailableActions));
    }

    /// <summary>@ears .sdd/features/booking-simulator/SPEC.md#REQ-209</summary>
    [Fact]
    public void A_fresh_push_clears_the_stale_state()
    {
        snapshots.Replace([Room(1, "101", RoomStatus.READY)]);
        clock.Advance(TimeSpan.FromMinutes(5));
        Assert.True(Board(TimeSpan.FromMinutes(1)).Get().Stale);

        snapshots.Replace([Room(1, "101", RoomStatus.READY)]);

        var board = Board(TimeSpan.FromMinutes(1)).Get();
        Assert.False(board.Stale);
        Assert.Equal([RoomAction.RESERVE], board.Rooms[0].AvailableActions);
    }

    /// <summary>@ears .sdd/features/booking-simulator/SPEC.md#REQ-211</summary>
    [Theory]
    [InlineData(RoomAction.RESERVE)]
    [InlineData(RoomAction.CANCEL)]
    public void Action_becomes_a_pending_request_carrying_the_row_version(RoomAction action)
    {
        var request = new RoomActionHandler(requests).Execute(7, action, "v7");

        Assert.Equal(SyncStatus.PENDING_SYNC, request.Status);
        Assert.Equal((7L, action, "v7"), (request.RoomId, request.Action, request.RowVersion));
        Assert.NotEqual(Guid.Empty, request.RequestId);
        Assert.Equal(request, Assert.Single(requests.List(SyncStatus.PENDING_SYNC)));
    }

    /// <summary>@ears .sdd/features/booking-simulator/SPEC.md#REQ-211</summary>
    [Fact]
    public void A_room_waiting_for_hotelops_accepts_no_second_request()
    {
        var handler = new RoomActionHandler(requests);
        handler.Execute(7, RoomAction.RESERVE, "v7");

        var error = Assert.Throws<DomainRuleException>(() => handler.Execute(7, RoomAction.CANCEL, "v7"));

        Assert.Equal(ErrorCodes.SyncPending, error.ErrorCode);
        Assert.Single(requests.List(null));
        handler.Execute(8, RoomAction.RESERVE, "v8");
        Assert.Equal(2, requests.List(null).Count);
    }

    /// <summary>@ears .sdd/features/booking-simulator/SPEC.md#REQ-214</summary>
    [Fact]
    public void Pending_room_shows_the_request_and_offers_no_action_while_others_are_unaffected()
    {
        snapshots.Replace([Room(1, "101", RoomStatus.READY), Room(2, "102", RoomStatus.READY)]);
        var created = new RoomActionHandler(requests).Execute(1, RoomAction.RESERVE, "v1");

        var board = Board().Get();

        var waiting = board.Rooms.Single(item => item.Room.RoomCode == "101");
        Assert.Equal(created, waiting.Sync);
        Assert.Empty(waiting.AvailableActions);
        var other = board.Rooms.Single(item => item.Room.RoomCode == "102");
        Assert.Null(other.Sync);
        Assert.Equal([RoomAction.RESERVE], other.AvailableActions);
    }

    /// <summary>@ears .sdd/features/booking-simulator/SPEC.md#REQ-214</summary>
    [Fact]
    public void Applied_request_disappears_and_a_rejection_is_shown_only_for_a_while()
    {
        var service = new SyncRequestService(requests, clock, policy);
        var handler = new RoomActionHandler(requests);
        snapshots.Replace([Room(1, "101", RoomStatus.READY), Room(2, "102", RoomStatus.READY)]);
        var applied = handler.Execute(1, RoomAction.RESERVE, "v1");
        var rejected = handler.Execute(2, RoomAction.RESERVE, "v2");
        service.Report(applied.RequestId, SyncStatus.APPLIED, null, null);
        service.Report(rejected.RequestId, SyncStatus.REJECTED, "STALE_ROW_VERSION", "Phòng vừa thay đổi");

        var soon = Board().Get();
        clock.Advance(RoomBoardQuery.RejectionVisibleFor + TimeSpan.FromSeconds(1));
        var later = Board().Get();

        Assert.Null(soon.Rooms[0].Sync);
        Assert.Equal(SyncStatus.REJECTED, soon.Rooms[1].Sync?.Status);
        Assert.Equal("STALE_ROW_VERSION", soon.Rooms[1].Sync?.ErrorCode);
        Assert.Equal([RoomAction.RESERVE], soon.Rooms[1].AvailableActions);
        Assert.All(later.Rooms, item => Assert.Null(item.Sync));
    }
}
