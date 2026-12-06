using System.ComponentModel.DataAnnotations;
using BookingSimulator.Api.Domain.Enums;
using BookingSimulator.Api.Interface.Contracts;
using BookingSimulator.Api.Shared.Errors;
using BookingSimulator.Api.Tests.Fakes;

namespace BookingSimulator.Api.Tests.Simulation;

/// <summary>Bảng mô phỏng §5.5, <c>maintenanceResolved</c> (REQ-108..REQ-111, REQ-115) và inbound <c>MAINTENANCE</c> (REQ-107).</summary>
public class MaintenanceSimulationTests
{
    [Theory]
    [InlineData(RoomStatus.DIRTY, RoomStatus.MAINTENANCE)]
    [InlineData(RoomStatus.CLEANING, RoomStatus.MAINTENANCE)]
    [InlineData(RoomStatus.INSPECTION, RoomStatus.DIRTY)]
    [InlineData(RoomStatus.INSPECTION, RoomStatus.MAINTENANCE)]
    [InlineData(RoomStatus.READY, RoomStatus.MAINTENANCE)]
    [InlineData(RoomStatus.MAINTENANCE, RoomStatus.DIRTY)]
    [InlineData(RoomStatus.MAINTENANCE, RoomStatus.CLEANING)]
    [InlineData(RoomStatus.MAINTENANCE, RoomStatus.INSPECTION)]
    [InlineData(RoomStatus.MAINTENANCE, RoomStatus.OUT_OF_SERVICE)]
    public async Task Allowed_transition_is_applied_as_simulated_and_keeps_block_and_turnover(
        RoomStatus current, RoomStatus requested)
    {
        var world = new TestWorld();
        world.UseMode(IntegrationMode.STANDALONE);
        var turnoverBefore = world.AddRoom("101", current, blocked: true).TurnoverNo;

        await world.Simulate.ExecuteAsync("101", requested);

        var room = world.RoomOf("101");
        Assert.Equal(requested, room.Status);
        Assert.True(room.IsBlocked);
        Assert.Equal(turnoverBefore, room.TurnoverNo);
        Assert.Equal(StatusSource.SIMULATED, room.LastStatusSource);
    }

    [Theory]
    [InlineData(RoomStatus.READY, RoomStatus.DIRTY)]
    [InlineData(RoomStatus.MAINTENANCE, RoomStatus.MAINTENANCE)]
    [InlineData(RoomStatus.OUT_OF_SERVICE, RoomStatus.MAINTENANCE)]
    [InlineData(RoomStatus.OUT_OF_SERVICE, RoomStatus.READY)]
    [InlineData(RoomStatus.OCCUPIED, RoomStatus.MAINTENANCE)]
    [InlineData(RoomStatus.DIRTY, RoomStatus.OUT_OF_SERVICE)]
    public async Task Transition_outside_table_is_validation_error_and_room_unchanged(
        RoomStatus current, RoomStatus requested)
    {
        var world = new TestWorld();
        world.UseMode(IntegrationMode.STANDALONE);
        world.AddRoom("101", current);

        Assert.Equal(ErrorCodes.ValidationError,
            await TestWorld.ErrorCodeOf(() => world.Simulate.ExecuteAsync("101", requested)));
        Assert.Equal(current, world.RoomOf("101").Status);
        Assert.Empty(world.Events.Events);
    }

    [Fact]
    public async Task Maintenance_to_ready_requires_maintenance_resolved_and_unblocked_room()
    {
        var world = new TestWorld();
        world.UseMode(IntegrationMode.STANDALONE);
        world.AddRoom("101", RoomStatus.MAINTENANCE);
        world.AddRoom("102", RoomStatus.MAINTENANCE, blocked: true);

        Assert.Equal(ErrorCodes.ReadyConditionNotMet,
            await TestWorld.ErrorCodeOf(() => world.Simulate.ExecuteAsync("101", RoomStatus.READY)));
        Assert.Equal(RoomStatus.MAINTENANCE, world.RoomOf("101").Status);
        Assert.Equal(ErrorCodes.ReadyConditionNotMet,
            await TestWorld.ErrorCodeOf(() => world.Simulate.ExecuteAsync("102", RoomStatus.READY, maintenanceResolved: true)));
        Assert.Equal(RoomStatus.MAINTENANCE, world.RoomOf("102").Status);

        await world.Simulate.ExecuteAsync("101", RoomStatus.READY, maintenanceResolved: true);
        Assert.Equal(RoomStatus.READY, world.RoomOf("101").Status);
    }

    [Fact]
    public async Task Reserved_room_to_maintenance_releases_hold_and_keeps_booking_reserved()
    {
        var world = new TestWorld();
        world.UseMode(IntegrationMode.STANDALONE);
        world.AddRoom("101");
        var holder = await world.ReserveAsync("101");

        await world.Simulate.ExecuteAsync("101", RoomStatus.MAINTENANCE);

        var room = world.RoomOf("101");
        Assert.Equal(RoomStatus.MAINTENANCE, room.Status);
        Assert.Null(room.CurrentBookingId);
        Assert.Equal(BookingStatus.RESERVED, world.BookingOf(holder.BookingCode).Status);
    }

    [Fact]
    public async Task Simulation_is_rejected_in_integrated_mode()
    {
        var world = new TestWorld();
        world.UseMode(IntegrationMode.INTEGRATED);
        world.AddRoom("101", RoomStatus.READY);

        Assert.NotEqual(string.Empty,
            await TestWorld.ErrorCodeOf(() => world.Simulate.ExecuteAsync("101", RoomStatus.MAINTENANCE)));
        Assert.Equal(RoomStatus.READY, world.RoomOf("101").Status);
    }

    [Fact]
    public async Task Inbound_maintenance_releases_hold_applies_block_and_keeps_booking()
    {
        var world = new TestWorld();
        world.AddRoom("101");
        var holder = await world.ReserveAsync("101");

        var result = await world.Inbound.ExecuteAsync(TestWorld.InboundStatus(
            "evt-m1", "101", RoomStatus.MAINTENANCE, 1, cleaningCompleted: false,
            inspection: InspectionResult.NOT_APPLICABLE, blocked: true, hasOpenIssue: true));

        Assert.True(result.Applied);
        var room = world.RoomOf("101");
        Assert.Equal(RoomStatus.MAINTENANCE, room.Status);
        Assert.True(room.IsBlocked);
        Assert.Null(room.CurrentBookingId);
        Assert.Equal(BookingStatus.RESERVED, world.BookingOf(holder.BookingCode).Status);
    }

    [Fact]
    public async Task Inbound_maintenance_for_occupied_room_is_state_conflict()
    {
        var world = new TestWorld();
        world.AddRoom("101");
        await world.InHouseAsync("101");

        Assert.Equal(ErrorCodes.RoomStateConflict, await TestWorld.ErrorCodeOf(() => world.Inbound.ExecuteAsync(
            TestWorld.InboundStatus("evt-m2", "101", RoomStatus.MAINTENANCE, 1,
                inspection: InspectionResult.NOT_APPLICABLE))));
        Assert.Equal(RoomStatus.OCCUPIED, world.RoomOf("101").Status);
    }

    [Theory]
    [InlineData("1.0", true)]
    [InlineData("1.1", true)]
    [InlineData("1.2", false)]
    [InlineData("2.0", false)]
    public void Inbound_schema_version_accepts_1_0_and_1_1(string version, bool valid)
    {
        var request = new InboundRoomStatusRequest { SchemaVersion = version };
        var results = new List<ValidationResult>();

        Validator.TryValidateProperty(
            request.SchemaVersion,
            new ValidationContext(request) { MemberName = nameof(InboundRoomStatusRequest.SchemaVersion) },
            results);

        Assert.Equal(valid, results.Count == 0);
    }
}
