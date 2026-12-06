using BookingSimulator.Api.Domain;
using BookingSimulator.Api.Domain.Enums;
using BookingSimulator.Api.Shared.Errors;
using BookingSimulator.Api.Tests.Fakes;
using BookingSimulator.Api.UseCase.Bookings;

namespace BookingSimulator.Api.Tests.Bookings;

/// <summary>Phòng <c>MAINTENANCE</c> chặn reservation/check-in/walk-in (REQ-114, HD-03.1) và Cancellation I-12 (REQ-042, REQ-092).</summary>
public class MaintenanceGuardTests
{
    [Fact]
    public async Task Reservation_into_maintenance_room_is_room_blocked_with_maintenance_message()
    {
        var world = new TestWorld();
        world.AddRoom("101", RoomStatus.MAINTENANCE);

        var ex = await Assert.ThrowsAsync<DomainRuleException>(() => world.ReserveAsync("101", checkInOffset: 1));

        Assert.Equal(ErrorCodes.RoomBlocked, ex.ErrorCode);
        Assert.Contains("bảo trì", ex.Message);
        Assert.Empty(world.Bookings.Bookings);
        Assert.Empty(world.Events.Events);
    }

    [Fact]
    public async Task Walk_in_into_maintenance_room_is_room_not_ready_with_maintenance_message()
    {
        var world = new TestWorld();
        world.AddRoom("101", RoomStatus.MAINTENANCE);

        var ex = await Assert.ThrowsAsync<DomainRuleException>(() => world.WalkIn.ExecuteAsync(
            new WalkInCommand("101", null, "Khach", null, world.Today.AddDays(1), null, TestWorld.GuestExtras())));

        Assert.Equal(ErrorCodes.RoomNotReady, ex.ErrorCode);
        Assert.Contains("bảo trì", ex.Message);
        Assert.Empty(world.Bookings.Bookings);
    }

    [Fact]
    public async Task Check_in_into_maintenance_room_is_room_not_ready_and_keeps_reservation()
    {
        var world = new TestWorld();
        world.AddRoom("101");
        var holder = await world.ReserveAsync("101");
        world.RoomOf("101").ApplySimulatedStatus(RoomStatus.MAINTENANCE, TestWorld.Now);

        var ex = await Assert.ThrowsAsync<DomainRuleException>(() => world.CheckIn.ExecuteAsync(holder.BookingCode));

        Assert.Equal(ErrorCodes.RoomNotReady, ex.ErrorCode);
        Assert.Contains("bảo trì", ex.Message);
        Assert.Equal(BookingStatus.RESERVED, world.BookingOf(holder.BookingCode).Status);
        Assert.Equal(RoomStatus.MAINTENANCE, world.RoomOf("101").Status);
        Assert.Null(world.RoomOf("101").CurrentBookingId);
    }

    [Theory]
    [InlineData(RoomStatus.MAINTENANCE)]
    [InlineData(RoomStatus.DIRTY)]
    public async Task Cancelling_reservation_does_not_override_unready_room(RoomStatus status)
    {
        var world = new TestWorld();
        world.AddRoom("101");
        var holder = await world.ReserveAsync("101");
        world.RoomOf("101").ApplySimulatedStatus(status, TestWorld.Now);

        await world.Cancel.ExecuteAsync(holder.BookingCode);

        Assert.Equal(BookingStatus.CANCELLED, world.BookingOf(holder.BookingCode).Status);
        Assert.Equal(status, world.RoomOf("101").Status);
        Assert.Null(world.RoomOf("101").CurrentBookingId);
    }

    [Fact]
    public async Task Cancelling_non_holder_keeps_room_held_for_other_booking()
    {
        var world = new TestWorld();
        world.AddRoom("101");
        var holder = await world.ReserveAsync("101");
        var future = await world.ReserveAsync("101", checkInOffset: 5);

        await world.Cancel.ExecuteAsync(future.BookingCode);

        var room = world.RoomOf("101");
        Assert.Equal(RoomStatus.RESERVED, room.Status);
        Assert.True(room.IsHeldBy(world.BookingOf(holder.BookingCode).BookingId));
    }
}
