using BookingSimulator.Api.Domain.Enums;
using BookingSimulator.Api.Shared.Errors;
using BookingSimulator.Api.Tests.Fakes;

namespace BookingSimulator.Api.Tests.Integration;

public class InboundRoomStatusTests
{
    [Fact]
    public async Task Valid_status_is_applied_with_hotelops_source_and_recorded()
    {
        var world = new TestWorld();
        world.AddRoom("101", RoomStatus.DIRTY);

        var result = await world.Inbound.ExecuteAsync(
            TestWorld.InboundStatus("evt-1", "101", RoomStatus.CLEANING, 1, cleaningCompleted: false,
                inspection: InspectionResult.NOT_APPLICABLE));

        var room = world.RoomOf("101");
        Assert.True(result.Applied);
        Assert.False(result.Duplicate);
        Assert.Equal(RoomStatus.CLEANING, room.Status);
        Assert.Equal(StatusSource.HOTELOPS, room.LastStatusSource);
        Assert.Single(world.Receipts.Receipts);
        var evt = Assert.Single(world.Events.Events);
        Assert.Equal(EventDirection.INBOUND, evt.Direction);
        Assert.Equal(DeliveryStatus.RECEIVED, evt.Status);
    }

    [Fact]
    public async Task Ready_with_all_conditions_met_makes_room_sellable_and_takes_higher_turnover()
    {
        var world = new TestWorld();
        world.AddRoom("101", RoomStatus.INSPECTION);

        await world.Inbound.ExecuteAsync(TestWorld.InboundStatus("evt-1", "101", RoomStatus.READY, 4));

        Assert.Equal(RoomStatus.READY, world.RoomOf("101").Status);
        Assert.Equal(4, world.RoomOf("101").TurnoverNo);
    }

    [Fact]
    public async Task Duplicate_event_id_is_not_applied_twice()
    {
        var world = new TestWorld();
        world.AddRoom("101", RoomStatus.DIRTY);
        await world.Inbound.ExecuteAsync(TestWorld.InboundStatus("evt-1", "101", RoomStatus.CLEANING, 1,
            cleaningCompleted: false, inspection: InspectionResult.NOT_APPLICABLE));
        await world.Inbound.ExecuteAsync(TestWorld.InboundStatus("evt-2", "101", RoomStatus.INSPECTION, 1,
            inspection: InspectionResult.NOT_APPLICABLE));

        var again = await world.Inbound.ExecuteAsync(TestWorld.InboundStatus("evt-1", "101", RoomStatus.CLEANING, 1,
            cleaningCompleted: false, inspection: InspectionResult.NOT_APPLICABLE));

        Assert.True(again.Duplicate);
        Assert.False(again.Applied);
        Assert.Equal(RoomStatus.INSPECTION, world.RoomOf("101").Status);
        Assert.Equal(2, world.Receipts.Receipts.Count);
        Assert.Equal(2, world.Events.Events.Count);
    }

    [Fact]
    public async Task Stale_turnover_is_rejected_recorded_and_room_unchanged()
    {
        var world = new TestWorld();
        world.AddRoom("101");
        var code = await world.InHouseAsync("101");
        await world.CheckOut.ExecuteAsync(code); // DIRTY, turnover 2

        var error = await TestWorld.ErrorCodeOf(() => world.Inbound.ExecuteAsync(
            TestWorld.InboundStatus("old-1", "101", RoomStatus.READY, 1)));

        Assert.Equal(ErrorCodes.StaleTurnover, error);
        Assert.Equal(RoomStatus.DIRTY, world.RoomOf("101").Status);
        Assert.Equal(2, world.RoomOf("101").TurnoverNo);
        Assert.Empty(world.Receipts.Receipts);
        var rejected = world.Events.Events.Single(evt => evt.Direction == EventDirection.INBOUND);
        Assert.Equal(DeliveryStatus.REJECTED, rejected.Status);
        Assert.StartsWith(ErrorCodes.StaleTurnover, rejected.LastError);
    }

    [Theory]
    [InlineData(false, InspectionResult.PASSED, false, false)]
    [InlineData(true, InspectionResult.FAILED, false, false)]
    [InlineData(true, InspectionResult.NOT_APPLICABLE, false, false)]
    [InlineData(true, InspectionResult.PASSED, true, false)]
    [InlineData(true, InspectionResult.PASSED, false, true)]
    public async Task Ready_is_rejected_unless_every_ready_condition_holds(
        bool cleaningCompleted, InspectionResult inspection, bool blocked, bool hasOpenIssue)
    {
        var world = new TestWorld();
        world.AddRoom("101", RoomStatus.INSPECTION);

        var error = await TestWorld.ErrorCodeOf(() => world.Inbound.ExecuteAsync(TestWorld.InboundStatus(
            "evt-1", "101", RoomStatus.READY, 1, cleaningCompleted, inspection, blocked, hasOpenIssue)));

        Assert.Equal(ErrorCodes.ReadyConditionNotMet, error);
        Assert.Equal(RoomStatus.INSPECTION, world.RoomOf("101").Status);
        Assert.Equal(DeliveryStatus.REJECTED, world.Events.Events.Single().Status);
    }

    [Fact]
    public async Task Rejected_event_id_can_be_resent_and_applied_later()
    {
        var world = new TestWorld();
        world.AddRoom("101", RoomStatus.INSPECTION);
        await TestWorld.ErrorCodeOf(() => world.Inbound.ExecuteAsync(TestWorld.InboundStatus(
            "evt-1", "101", RoomStatus.READY, 1, inspection: InspectionResult.FAILED)));

        var result = await world.Inbound.ExecuteAsync(TestWorld.InboundStatus("evt-1", "101", RoomStatus.READY, 1));

        Assert.True(result.Applied);
        var evt = world.Events.Events.Single();
        Assert.Equal(DeliveryStatus.RECEIVED, evt.Status);
        Assert.Equal(2, evt.Attempts);
        Assert.Null(evt.LastError);
    }

    [Fact]
    public async Task Unknown_room_or_branch_is_rejected()
    {
        var world = new TestWorld();
        world.AddRoom("101", RoomStatus.DIRTY);

        Assert.Equal(ErrorCodes.RoomNotFound, await TestWorld.ErrorCodeOf(() => world.Inbound.ExecuteAsync(
            TestWorld.InboundStatus("evt-1", "999", RoomStatus.DIRTY, 1))));
        Assert.Equal(ErrorCodes.RoomNotFound, await TestWorld.ErrorCodeOf(() => world.Inbound.ExecuteAsync(
            TestWorld.InboundStatus("evt-2", "101", RoomStatus.DIRTY, 1) with { BranchCode = "HN" })));
    }

    [Theory]
    [InlineData(RoomStatus.OCCUPIED)]
    [InlineData(RoomStatus.RESERVED)]
    public async Task Booking_owned_statuses_are_not_accepted_from_hotelops(RoomStatus status)
    {
        var world = new TestWorld();
        world.AddRoom("101", RoomStatus.DIRTY);

        var error = await TestWorld.ErrorCodeOf(() => world.Inbound.ExecuteAsync(
            TestWorld.InboundStatus("evt-1", "101", status, 1)));

        Assert.Equal(ErrorCodes.ValidationError, error);
        Assert.Empty(world.Events.Events);
    }

    [Fact]
    public async Task Ready_from_hotelops_lets_the_next_guest_check_in()
    {
        var world = new TestWorld();
        world.AddRoom("101");
        var first = await world.InHouseAsync("101");
        await world.CheckOut.ExecuteAsync(first); // DIRTY, turnover 2

        await world.Inbound.ExecuteAsync(TestWorld.InboundStatus("evt-1", "101", RoomStatus.READY, 2));
        var second = await world.InHouseAsync("101");

        Assert.Equal(RoomStatus.OCCUPIED, world.RoomOf("101").Status);
        Assert.Equal(BookingStatus.IN_HOUSE, world.BookingOf(second).Status);
    }

    [Theory]
    [InlineData(RoomStatus.DIRTY, false)]
    [InlineData(RoomStatus.OUT_OF_SERVICE, true)]
    public async Task Occupied_room_is_never_overwritten_and_blocked_warning_is_recorded(RoomStatus status, bool blocked)
    {
        var world = new TestWorld();
        world.AddRoom("101");
        var code = await world.InHouseAsync("101");
        var bookingId = world.BookingOf(code).BookingId;

        var error = await TestWorld.ErrorCodeOf(() => world.Inbound.ExecuteAsync(
            TestWorld.InboundStatus("evt-1", "101", status, 1, blocked: blocked)));

        var room = world.RoomOf("101");
        Assert.Equal(ErrorCodes.RoomStateConflict, error);
        Assert.Equal(RoomStatus.OCCUPIED, room.Status);
        Assert.Equal(bookingId, room.CurrentBookingId);
        Assert.Equal(1, room.TurnoverNo);
        Assert.False(room.IsBlocked);
        var evt = world.Events.Events.Single(e => e.Direction == EventDirection.INBOUND);
        Assert.Equal(DeliveryStatus.REJECTED, evt.Status);
        Assert.Contains($"blocked = {blocked.ToString().ToLowerInvariant()}", evt.LastError);
    }

    [Fact]
    public async Task Ready_for_held_room_keeps_the_hold()
    {
        var world = new TestWorld();
        world.AddRoom("101");
        var holder = await world.ReserveAsync("101");

        await world.Inbound.ExecuteAsync(TestWorld.InboundStatus("evt-1", "101", RoomStatus.READY, 1));

        Assert.Equal(RoomStatus.RESERVED, world.RoomOf("101").Status);
        Assert.Equal(holder.BookingId, world.RoomOf("101").CurrentBookingId);
        Assert.Equal(BookingStatus.IN_HOUSE, (await world.CheckIn.ExecuteAsync(holder.BookingCode)).Status);
    }

    [Theory]
    [InlineData(RoomStatus.DIRTY, false)]
    [InlineData(RoomStatus.OUT_OF_SERVICE, true)]
    public async Task Unready_or_blocked_status_for_held_room_applies_and_releases_hold(RoomStatus status, bool blocked)
    {
        var world = new TestWorld();
        world.AddRoom("101");
        var holder = await world.ReserveAsync("101");

        await world.Inbound.ExecuteAsync(TestWorld.InboundStatus(
            "evt-1", "101", status, 1, cleaningCompleted: false, inspection: InspectionResult.NOT_APPLICABLE, blocked: blocked));

        var room = world.RoomOf("101");
        Assert.Equal(status, room.Status);
        Assert.Equal(blocked, room.IsBlocked);
        Assert.Null(room.CurrentBookingId);
        Assert.Equal(BookingStatus.RESERVED, world.BookingOf(holder.BookingCode).Status);
        Assert.Equal(blocked ? ErrorCodes.RoomBlocked : ErrorCodes.RoomNotReady,
            await TestWorld.ErrorCodeOf(() => world.CheckIn.ExecuteAsync(holder.BookingCode)));
    }

    [Fact]
    public async Task Blocked_flag_is_synced_and_cleared_from_hotelops()
    {
        var world = new TestWorld();
        world.AddRoom("101", RoomStatus.DIRTY);

        await world.Inbound.ExecuteAsync(TestWorld.InboundStatus(
            "evt-1", "101", RoomStatus.OUT_OF_SERVICE, 1, cleaningCompleted: false, inspection: InspectionResult.NOT_APPLICABLE, blocked: true));
        Assert.True(world.RoomOf("101").IsBlocked);

        await world.Inbound.ExecuteAsync(TestWorld.InboundStatus("evt-2", "101", RoomStatus.READY, 1) with
        {
            OccurredAt = TestWorld.Now.AddMinutes(1),
        });
        Assert.False(world.RoomOf("101").IsBlocked);
        Assert.Equal(RoomStatus.READY, world.RoomOf("101").Status);
    }

    [Fact]
    public async Task Older_event_of_same_turnover_is_stale_and_does_not_overwrite()
    {
        var world = new TestWorld();
        world.AddRoom("101", RoomStatus.INSPECTION);
        await world.Inbound.ExecuteAsync(TestWorld.InboundStatus("evt-new", "101", RoomStatus.READY, 1) with
        {
            OccurredAt = TestWorld.Now.AddMinutes(10),
        });

        var error = await TestWorld.ErrorCodeOf(() => world.Inbound.ExecuteAsync(TestWorld.InboundStatus(
            "evt-old", "101", RoomStatus.INSPECTION, 1, cleaningCompleted: true, inspection: InspectionResult.NOT_APPLICABLE)));

        Assert.Equal(ErrorCodes.StaleEvent, error);
        Assert.Equal(RoomStatus.READY, world.RoomOf("101").Status);
        Assert.Equal(DeliveryStatus.REJECTED, world.Events.Events.Single(e => e.EventId == "evt-old").Status);
    }

    [Fact]
    public async Task Different_events_with_equal_occurred_at_apply_in_arrival_order()
    {
        var world = new TestWorld();
        world.AddRoom("101", RoomStatus.DIRTY);

        await world.Inbound.ExecuteAsync(TestWorld.InboundStatus(
            "evt-a", "101", RoomStatus.CLEANING, 1, cleaningCompleted: false, inspection: InspectionResult.NOT_APPLICABLE));
        await world.Inbound.ExecuteAsync(TestWorld.InboundStatus(
            "evt-b", "101", RoomStatus.INSPECTION, 1, inspection: InspectionResult.NOT_APPLICABLE));

        Assert.Equal(RoomStatus.INSPECTION, world.RoomOf("101").Status);
    }

    [Fact]
    public async Task Rework_after_failed_inspection_is_accepted_when_newer()
    {
        var world = new TestWorld();
        world.AddRoom("101", RoomStatus.DIRTY);
        await world.Inbound.ExecuteAsync(TestWorld.InboundStatus(
            "evt-1", "101", RoomStatus.INSPECTION, 1, inspection: InspectionResult.NOT_APPLICABLE));

        await world.Inbound.ExecuteAsync(TestWorld.InboundStatus(
            "evt-2", "101", RoomStatus.CLEANING, 1, cleaningCompleted: false, inspection: InspectionResult.FAILED) with
        {
            OccurredAt = TestWorld.Now.AddMinutes(5),
        });
        await world.Inbound.ExecuteAsync(TestWorld.InboundStatus("evt-3", "101", RoomStatus.READY, 1) with
        {
            OccurredAt = TestWorld.Now.AddMinutes(9),
        });

        Assert.Equal(RoomStatus.READY, world.RoomOf("101").Status);
    }

    [Fact]
    public async Task Newer_turnover_is_not_compared_with_older_turnover_timestamps()
    {
        var world = new TestWorld();
        world.AddRoom("101", RoomStatus.DIRTY);
        await world.Inbound.ExecuteAsync(TestWorld.InboundStatus(
            "evt-1", "101", RoomStatus.CLEANING, 1, cleaningCompleted: false, inspection: InspectionResult.NOT_APPLICABLE) with
        {
            OccurredAt = TestWorld.Now.AddMinutes(30),
        });

        await world.Inbound.ExecuteAsync(TestWorld.InboundStatus(
            "evt-2", "101", RoomStatus.DIRTY, 2, cleaningCompleted: false, inspection: InspectionResult.NOT_APPLICABLE));

        Assert.Equal(RoomStatus.DIRTY, world.RoomOf("101").Status);
        Assert.Equal(2, world.RoomOf("101").TurnoverNo);
    }

    /// <summary>AC [IN]: cần HotelOps gửi trạng thái thật qua mạng; chưa có nên BLOCKED.</summary>
    [Fact(Skip = "BLOCKED: HotelOps chưa gửi trạng thái phòng thật tới Simulator.")]
    public void Real_hotelops_pushes_room_status_to_simulator()
    {
    }
}
