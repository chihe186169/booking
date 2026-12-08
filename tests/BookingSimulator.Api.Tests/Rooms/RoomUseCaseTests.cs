using BookingSimulator.Api.Domain;
using BookingSimulator.Api.Domain.Entities;
using BookingSimulator.Api.Domain.Enums;
using BookingSimulator.Api.Shared.Errors;
using BookingSimulator.Api.UseCase.Ports;
using BookingSimulator.Api.UseCase.Rooms;

namespace BookingSimulator.Api.Tests.Rooms;

public sealed class RoomUseCaseTests
{
    private static readonly HotelOpsEndpoint Endpoint = new("http://hotelops.test");

    private static HotelOpsRoom Room(
        long id, string code, RoomStatus status, bool blocked = false, string branch = "CN1", int floor = 1) =>
        new(new HotelOpsRoomState(id, 1, branch, branch, code, floor, $"Tầng {floor}", "STD", "Standard", 2,
            status, blocked, 0, null), $"v{id}");

    /// <summary>@ears .sdd/features/booking-simulator/SPEC.md#REQ-203</summary>
    [Fact]
    public async Task Board_is_ordered_and_carries_row_version()
    {
        var gateway = new FakeGateway
        {
            Rooms =
            [
                Room(3, "201", RoomStatus.NEEDS_CLEANING, floor: 2),
                Room(2, "102", RoomStatus.OCCUPIED),
                Room(1, "101", RoomStatus.READY),
            ],
        };

        var board = await new RoomBoardQuery(gateway, Endpoint).GetAsync();

        Assert.Equal(["101", "102", "201"], board.Rooms.Select(item => item.Room.RoomCode));
        Assert.Equal("v1", board.Rooms[0].RowVersion);
    }

    /// <summary>@ears .sdd/features/booking-simulator/SPEC.md#REQ-205</summary>
    [Theory]
    [InlineData(RoomStatus.READY, false, new[] { RoomAction.RESERVE })]
    [InlineData(RoomStatus.READY, true, new RoomAction[0])]
    [InlineData(RoomStatus.RESERVED, false, new[] { RoomAction.CHECK_IN, RoomAction.CANCEL })]
    [InlineData(RoomStatus.OCCUPIED, false, new[] { RoomAction.CHECK_OUT })]
    [InlineData(RoomStatus.NEEDS_CLEANING, false, new RoomAction[0])]
    [InlineData(RoomStatus.MAINTENANCE, false, new RoomAction[0])]
    [InlineData(RoomStatus.OUT_OF_SERVICE, false, new RoomAction[0])]
    public void Actions_follow_room_status(RoomStatus status, bool blocked, RoomAction[] expected) =>
        Assert.Equal(expected, RoomBoardQuery.ActionsFor(Room(1, "101", status, blocked).State));

    /// <summary>@ears .sdd/features/booking-simulator/SPEC.md#REQ-209</summary>
    [Fact]
    public async Task Unavailable_hotelops_is_reported_and_no_rooms_are_returned()
    {
        var gateway = new FakeGateway { Unavailable = true };

        var error = await Assert.ThrowsAsync<DomainRuleException>(
            () => new RoomBoardQuery(gateway, Endpoint).GetAsync());

        Assert.Equal(ErrorCodes.HotelOpsUnreachable, error.ErrorCode);
    }

    /// <summary>@ears .sdd/features/booking-simulator/SPEC.md#REQ-209</summary>
    [Fact]
    public async Task Missing_address_is_reported_without_calling_hotelops()
    {
        var gateway = new FakeGateway();

        var error = await Assert.ThrowsAsync<DomainRuleException>(
            () => new RoomActionHandler(gateway, new HotelOpsEndpoint(" "))
                .ExecuteAsync(1, RoomAction.RESERVE, "v1"));

        Assert.Equal(ErrorCodes.HotelOpsUnreachable, error.ErrorCode);
        Assert.Empty(gateway.Sent);
    }

    /// <summary>@ears .sdd/features/booking-simulator/SPEC.md#REQ-206</summary>
    [Theory]
    [InlineData(RoomAction.RESERVE, "reserve")]
    [InlineData(RoomAction.CHECK_IN, "check-in")]
    [InlineData(RoomAction.CHECK_OUT, "check-out")]
    [InlineData(RoomAction.CANCEL, "cancel-reservation")]
    public async Task Action_is_sent_once_with_the_row_version(RoomAction action, string expected)
    {
        var gateway = new FakeGateway();

        await new RoomActionHandler(gateway, Endpoint).ExecuteAsync(7, action, "v7");

        var command = Assert.Single(gateway.Sent);
        Assert.Equal((expected, 7L, "v7"), (command.Action, command.RoomId, command.RowVersion));
        Assert.NotEqual(Guid.Empty, command.OperationKey);
    }

    /// <summary>@ears .sdd/features/booking-simulator/SPEC.md#REQ-207</summary>
    [Theory]
    [InlineData(HotelOpsOutcome.REJECTED, ErrorCodes.HotelOpsRejected)]
    [InlineData(HotelOpsOutcome.NOT_SENT, ErrorCodes.HotelOpsUnreachable)]
    [InlineData(HotelOpsOutcome.UNKNOWN, ErrorCodes.HotelOpsResultUnknown)]
    public async Task Unconfirmed_action_fails_and_is_not_resent(HotelOpsOutcome outcome, string errorCode)
    {
        var gateway = new FakeGateway { Result = new HotelOpsCommandResult(outcome, "ROOM_NOT_READY") };

        var error = await Assert.ThrowsAsync<DomainRuleException>(
            () => new RoomActionHandler(gateway, Endpoint).ExecuteAsync(1, RoomAction.RESERVE, "v1"));

        Assert.Equal(errorCode, error.ErrorCode);
        Assert.Single(gateway.Sent);
    }

    private sealed class FakeGateway : IHotelOpsGateway
    {
        public bool Unavailable { get; init; }
        public IReadOnlyList<HotelOpsRoom> Rooms { get; init; } = [];
        public HotelOpsCommandResult Result { get; init; } = new(HotelOpsOutcome.SUCCESS, null);
        public List<HotelOpsCommand> Sent { get; } = [];
        public bool IsConfigured => true;

        public Task<HotelOpsSnapshot> ReadSnapshotAsync(string baseUrl, CancellationToken cancellationToken) =>
            Unavailable
                ? throw new HotelOpsUnavailableException("Không kết nối được HotelOps.")
                : Task.FromResult(new HotelOpsSnapshot([], Rooms));

        public Task<HotelOpsCommandResult> SendAsync(
            string baseUrl, HotelOpsCommand command, CancellationToken cancellationToken)
        {
            Sent.Add(command);
            return Task.FromResult(Result);
        }
    }
}
