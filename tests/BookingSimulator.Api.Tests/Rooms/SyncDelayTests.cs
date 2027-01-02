using BookingSimulator.Api.Domain.Entities;
using BookingSimulator.Api.Domain.Enums;
using BookingSimulator.Api.Infra.Sync;
using BookingSimulator.Api.Tests.TestSupport;
using BookingSimulator.Api.UseCase.Ports;
using BookingSimulator.Api.UseCase.Rooms;
using BookingSimulator.Api.UseCase.Sync;

namespace BookingSimulator.Api.Tests.Rooms;

/// <summary>Độ trễ đồng bộ mô phỏng giữa Booking và HotelOps, theo cả hai chiều.</summary>
public sealed class SyncDelayTests
{
    private static readonly TimeSpan Delay = TimeSpan.FromSeconds(3);
    private static readonly TimeSpan Second = TimeSpan.FromSeconds(1);

    private readonly ManualClock clock = new();
    private readonly RoomSyncPolicy policy = new(TimeSpan.FromSeconds(60), Delay);
    private readonly InMemoryRoomSnapshotStore snapshots;
    private readonly InMemorySyncRequestStore requests;
    private readonly RoomBoardQuery board;
    private readonly SyncRequestService hotelOps;
    private readonly RoomActionHandler booking;

    public SyncDelayTests()
    {
        snapshots = new InMemoryRoomSnapshotStore(clock, policy);
        requests = new InMemorySyncRequestStore(clock);
        board = new RoomBoardQuery(snapshots, requests, clock, policy);
        hotelOps = new SyncRequestService(requests, clock, policy);
        booking = new RoomActionHandler(requests);
    }

    private static HotelOpsRoom Room(long id, RoomStatus status, string? secondary = null) =>
        new(new HotelOpsRoomState(id, 1, "CN1", "CN1", $"10{id}", 1, "Tầng 1", "STD", "Standard", 2,
            status, false, null, secondary), $"v{id}");

    private RoomBoardItem Item(long id) => board.Get().Rooms.Single(item => item.Room.HotelOpsRoomId == id);

    /// <summary>@ears .sdd/features/booking-simulator/SPEC.md#REQ-219</summary>
    [Fact]
    public void The_first_push_is_shown_at_once_so_the_board_is_never_empty()
    {
        snapshots.Replace([Room(1, RoomStatus.READY)]);

        Assert.Equal(RoomStatus.READY, Item(1).Room.Status);
    }

    /// <summary>@ears .sdd/features/booking-simulator/SPEC.md#REQ-219</summary>
    [Fact]
    public void A_later_push_is_shown_only_after_the_sync_delay()
    {
        snapshots.Replace([Room(1, RoomStatus.READY)]);
        clock.Advance(10 * Second);
        snapshots.Replace([Room(1, RoomStatus.OCCUPIED)]);
        var pushedAt = clock.GetUtcNow();

        var justPushed = board.Get();
        clock.Advance(Delay - TimeSpan.FromMilliseconds(1));
        var almost = board.Get();
        clock.Advance(TimeSpan.FromMilliseconds(1));
        var due = board.Get();

        Assert.Equal(RoomStatus.READY, justPushed.Rooms[0].Room.Status);
        Assert.Equal(RoomStatus.READY, almost.Rooms[0].Room.Status);
        Assert.Equal(RoomStatus.OCCUPIED, due.Rooms[0].Room.Status);
        Assert.Equal(pushedAt, due.ReadAt);
    }

    /// <summary>@ears .sdd/features/booking-simulator/SPEC.md#REQ-219</summary>
    [Fact]
    public void When_several_pushes_arrive_the_newest_one_that_is_old_enough_is_shown()
    {
        snapshots.Replace([Room(1, RoomStatus.READY)]);
        clock.Advance(10 * Second);
        snapshots.Replace([Room(1, RoomStatus.NEEDS_CLEANING)]);
        clock.Advance(2 * Second);
        snapshots.Replace([Room(1, RoomStatus.OCCUPIED)]);

        // Lần NEEDS_CLEANING đã 2 giây, lần OCCUPIED mới 0 giây: chưa lần nào đủ 3 giây nên giữ lần cũ nhất.
        Assert.Equal(RoomStatus.READY, Item(1).Room.Status);

        clock.Advance(Second);
        Assert.Equal(RoomStatus.NEEDS_CLEANING, Item(1).Room.Status);

        clock.Advance(2 * Second);
        Assert.Equal(RoomStatus.OCCUPIED, Item(1).Room.Status);
    }

    /// <summary>@ears .sdd/features/booking-simulator/SPEC.md#REQ-209</summary>
    [Fact]
    public void A_push_that_is_not_shown_yet_still_proves_hotelops_is_alive()
    {
        snapshots.Replace([Room(1, RoomStatus.READY)]);
        clock.Advance(policy.StaleAfter + Second);
        Assert.True(board.Get().Stale);

        snapshots.Replace([Room(1, RoomStatus.READY)]);

        var afterPush = board.Get();
        Assert.False(afterPush.Stale);
    }

    /// <summary>@ears .sdd/features/booking-simulator/SPEC.md#REQ-219</summary>
    [Theory]
    [InlineData(RoomStatus.READY, RoomAction.RESERVE, RoomStatus.RESERVED)]
    [InlineData(RoomStatus.RESERVED, RoomAction.CANCEL, RoomStatus.READY)]
    public void The_operators_own_action_shows_on_the_board_immediately_and_locks_the_room(
        RoomStatus before, RoomAction action, RoomStatus preview)
    {
        snapshots.Replace([Room(1, before), Room(2, before)]);

        var request = booking.Execute(1, action, "v1");

        var changed = Item(1);
        Assert.Equal(preview, changed.Room.Status);
        Assert.Empty(changed.AvailableActions);
        Assert.Equal(request, changed.Sync);
        Assert.Equal(before, Item(2).Room.Status);
        Assert.NotEmpty(Item(2).AvailableActions);
    }

    /// <summary>@ears .sdd/features/booking-simulator/SPEC.md#REQ-219</summary>
    [Fact]
    public void Cancelling_a_reservation_on_a_dirty_room_previews_the_cleaning_state()
    {
        snapshots.Replace([Room(1, RoomStatus.RESERVED, "PENDING_CLEANING")]);

        booking.Execute(1, RoomAction.CANCEL, "v1");

        var changed = Item(1);
        Assert.Equal(RoomStatus.NEEDS_CLEANING, changed.Room.Status);
        Assert.Null(changed.Room.SecondaryReadiness);
    }

    /// <summary>@ears .sdd/features/booking-simulator/SPEC.md#REQ-219</summary>
    [Fact]
    public void An_applied_change_stays_visible_until_the_newer_hotelops_push_is_shown()
    {
        snapshots.Replace([Room(1, RoomStatus.READY)]);
        clock.Advance(10 * Second);
        var request = booking.Execute(1, RoomAction.RESERVE, "v1");

        // HotelOps lấy yêu cầu sau 3 giây, áp dụng, báo kết quả rồi đẩy danh sách phòng mới.
        clock.Advance(Delay);
        Assert.Equal([request.RequestId], hotelOps.List(null).Requests.Select(item => item.RequestId));
        hotelOps.Report(request.RequestId, SyncStatus.APPLIED, null, null);
        Assert.Equal(RoomStatus.RESERVED, Item(1).Room.Status);

        clock.Advance(Second);
        snapshots.Replace([Room(1, RoomStatus.RESERVED)]);

        // Danh sách mới chưa đến lúc hiện, bảng vẫn giữ kết quả dự kiến thay vì quay về trạng thái cũ.
        var settling = Item(1);
        Assert.Equal(RoomStatus.RESERVED, settling.Room.Status);
        Assert.Empty(settling.AvailableActions);

        clock.Advance(Delay);
        var settled = Item(1);
        Assert.Equal(RoomStatus.RESERVED, settled.Room.Status);
        Assert.Null(settled.Sync);
        Assert.Equal([RoomAction.CANCEL], settled.AvailableActions);
    }

    /// <summary>@ears .sdd/features/booking-simulator/SPEC.md#REQ-219</summary>
    [Fact]
    public void A_preview_that_never_receives_its_push_expires()
    {
        snapshots.Replace([Room(1, RoomStatus.READY)]);
        clock.Advance(10 * Second);
        var request = booking.Execute(1, RoomAction.RESERVE, "v1");
        hotelOps.Report(request.RequestId, SyncStatus.APPLIED, null, null);
        Assert.Equal(RoomStatus.RESERVED, Item(1).Room.Status);

        clock.Advance(Delay + RoomBoardQuery.SettleGrace);

        Assert.Equal(RoomStatus.READY, Item(1).Room.Status);
    }

    /// <summary>@ears .sdd/features/booking-simulator/SPEC.md#REQ-214</summary>
    [Fact]
    public void A_rejected_request_reverts_the_preview_and_shows_the_reason()
    {
        snapshots.Replace([Room(1, RoomStatus.READY)]);
        var request = booking.Execute(1, RoomAction.RESERVE, "v1");
        Assert.Equal(RoomStatus.RESERVED, Item(1).Room.Status);

        hotelOps.Report(request.RequestId, SyncStatus.REJECTED, "STALE_ROW_VERSION", "Phòng vừa thay đổi");

        var reverted = Item(1);
        Assert.Equal(RoomStatus.READY, reverted.Room.Status);
        Assert.Equal("STALE_ROW_VERSION", reverted.Sync?.ErrorCode);
        Assert.Equal([RoomAction.RESERVE], reverted.AvailableActions);
    }

    /// <summary>@ears .sdd/features/booking-simulator/SPEC.md#REQ-219</summary>
    [Fact]
    public void A_zero_delay_shows_pushes_at_once()
    {
        var instant = new RoomSyncPolicy(policy.StaleAfter, TimeSpan.Zero);
        var store = new InMemoryRoomSnapshotStore(clock, instant);
        store.Replace([Room(1, RoomStatus.READY)]);
        store.Replace([Room(1, RoomStatus.OCCUPIED)]);

        Assert.Equal(RoomStatus.OCCUPIED, store.View()!.Shown.Rooms[0].State.Status);
    }
}
