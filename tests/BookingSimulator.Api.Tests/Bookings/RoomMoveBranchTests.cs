using System.Text.Json;
using BookingSimulator.Api.Domain;
using BookingSimulator.Api.Domain.Enums;
using BookingSimulator.Api.Shared.Errors;
using BookingSimulator.Api.Tests.Fakes;

namespace BookingSimulator.Api.Tests.Bookings;

/// <summary>Bốn nhánh chuyển phòng theo <c>sourceRoomCondition</c> (REQ-035, REQ-100..REQ-105).</summary>
public class RoomMoveBranchTests
{
    [Theory]
    [InlineData(SourceRoomCondition.INSPECTION_REQUIRED, IntegrationMode.STANDALONE, false, RoomStatus.INSPECTION)]
    [InlineData(SourceRoomCondition.USED, IntegrationMode.STANDALONE, false, RoomStatus.DIRTY)]
    [InlineData(SourceRoomCondition.MAINTENANCE_REQUIRED, IntegrationMode.INTEGRATED, false, RoomStatus.MAINTENANCE)]
    [InlineData(SourceRoomCondition.UNUSED_CONFIRMED, IntegrationMode.STANDALONE, false, RoomStatus.READY)]
    [InlineData(SourceRoomCondition.UNUSED_CONFIRMED, IntegrationMode.STANDALONE, true, RoomStatus.INSPECTION)]
    [InlineData(SourceRoomCondition.UNUSED_CONFIRMED, IntegrationMode.INTEGRATED, false, RoomStatus.INSPECTION)]
    public async Task Move_sets_source_status_by_condition_and_mode(
        SourceRoomCondition condition, IntegrationMode mode, bool sourceBlocked, RoomStatus expected)
    {
        var world = new TestWorld();
        world.UseMode(mode);
        world.AddRoom("101");
        world.AddRoom("102");
        var code = await world.InHouseAsync("101");
        if (sourceBlocked)
        {
            world.RoomOf("101").ApplyHotelOpsStatus(RoomStatus.OCCUPIED, 1, true, TestWorld.Now);
        }

        var reason = condition == SourceRoomCondition.MAINTENANCE_REQUIRED ? "  Vòi sen rò nước  " : null;
        await world.Move.ExecuteAsync(code, "102", condition, unusedConfirmed: true, reason: reason);

        var source = world.RoomOf("101");
        var target = world.RoomOf("102");
        Assert.Equal(expected, source.Status);
        Assert.Equal(2, source.TurnoverNo);
        Assert.Null(source.CurrentBookingId);
        Assert.Equal(sourceBlocked, source.IsBlocked);
        Assert.Equal(RoomStatus.OCCUPIED, target.Status);
        Assert.Equal(1, target.TurnoverNo);

        var move = Assert.Single(world.Moves.Moves);
        Assert.Equal(condition, move.SourceRoomCondition);
        Assert.Equal(expected, move.SourceStatusAfter);
        Assert.Equal(reason?.Trim(), move.Reason);

        var evt = Assert.Single(world.Events.Events, e => e.EventType == BookingEventType.ROOM_MOVE);
        using var payload = JsonDocument.Parse(evt.Payload);
        var root = payload.RootElement;
        Assert.Equal("1.1", root.GetProperty("schemaVersion").GetString());
        Assert.Equal("101", root.GetProperty("roomCode").GetString());
        Assert.Equal(expected.ToString(), root.GetProperty("roomStatus").GetString());
        Assert.Equal(condition.ToString(), root.GetProperty("sourceRoomCondition").GetString());
        Assert.Equal(reason?.Trim(), root.GetProperty("reason").GetString());
        Assert.Equal(2, root.GetProperty("turnoverNo").GetInt32());
    }

    [Fact]
    public async Task Integrated_unused_confirmed_never_sends_ready()
    {
        var world = new TestWorld();
        world.UseMode(IntegrationMode.INTEGRATED);
        world.AddRoom("101");
        world.AddRoom("102");
        var code = await world.InHouseAsync("101");

        await world.Move.ExecuteAsync(code, "102", SourceRoomCondition.UNUSED_CONFIRMED, unusedConfirmed: true);

        Assert.DoesNotContain(world.Events.Events, e => e.Payload.Contains("\"roomStatus\":\"READY\""));
    }

    public static TheoryData<SourceRoomCondition?, bool, string?> InvalidRequests => new()
    {
        { null, false, null },
        { (SourceRoomCondition)99, false, null },
        { SourceRoomCondition.UNUSED_CONFIRMED, false, null },
        { SourceRoomCondition.MAINTENANCE_REQUIRED, false, null },
        { SourceRoomCondition.MAINTENANCE_REQUIRED, false, "   " },
        { SourceRoomCondition.MAINTENANCE_REQUIRED, false, new string('x', 501) },
        { SourceRoomCondition.USED, false, new string('x', 501) },
    };

    [Theory]
    [MemberData(nameof(InvalidRequests))]
    public async Task Invalid_move_request_is_rejected_without_changes(
        SourceRoomCondition? condition, bool unusedConfirmed, string? reason)
    {
        var world = new TestWorld();
        world.AddRoom("101");
        world.AddRoom("102");
        var code = await world.InHouseAsync("101");

        Assert.Equal(ErrorCodes.ValidationError, await TestWorld.ErrorCodeOf(() =>
            world.Move.ExecuteAsync(code, "102", condition, unusedConfirmed, reason)));
        Assert.Equal(RoomStatus.OCCUPIED, world.RoomOf("101").Status);
        Assert.Equal(1, world.RoomOf("101").TurnoverNo);
        Assert.Equal(RoomStatus.READY, world.RoomOf("102").Status);
        Assert.Empty(world.Moves.Moves);
        Assert.DoesNotContain(world.Events.Events, e => e.EventType == BookingEventType.ROOM_MOVE);
    }

    [Fact]
    public async Task Maintenance_target_is_rejected_with_maintenance_message()
    {
        var world = new TestWorld();
        world.AddRoom("101");
        world.AddRoom("102", RoomStatus.MAINTENANCE);
        var code = await world.InHouseAsync("101");

        var ex = await Assert.ThrowsAsync<DomainRuleException>(() =>
            world.Move.ExecuteAsync(code, "102", SourceRoomCondition.INSPECTION_REQUIRED));

        Assert.Equal(ErrorCodes.RoomNotReady, ex.ErrorCode);
        Assert.Contains("bảo trì", ex.Message);
        Assert.Equal(RoomStatus.MAINTENANCE, world.RoomOf("102").Status);
        Assert.Empty(world.Moves.Moves);
    }
}
