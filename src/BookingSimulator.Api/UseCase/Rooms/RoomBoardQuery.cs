using BookingSimulator.Api.Domain;
using BookingSimulator.Api.Domain.Entities;
using BookingSimulator.Api.Shared.Errors;
using BookingSimulator.Api.UseCase.Ports;

namespace BookingSimulator.Api.UseCase.Rooms;

/// <summary>Bốn thao tác duy nhất của Simulator.</summary>
public enum RoomAction
{
    RESERVE,
    CHECK_IN,
    CHECK_OUT,
    CANCEL,
}

public sealed record RoomBoardItem(
    HotelOpsRoomState Room,
    string RowVersion,
    IReadOnlyList<RoomAction> AvailableActions);

public sealed record RoomBoard(DateTimeOffset ReadAt, IReadOnlyList<RoomBoardItem> Rooms);

/// <summary>Bảng phòng đọc trực tiếp từ HotelOps ở mỗi lần gọi; Simulator không lưu bản sao nào.</summary>
public sealed class RoomBoardQuery(IHotelOpsGateway gateway, HotelOpsEndpoint endpoint)
{
    /// <summary>
    /// @ears .sdd/features/booking-simulator/SPEC.md#REQ-203
    /// @ears .sdd/features/booking-simulator/SPEC.md#REQ-204
    /// @ears .sdd/features/booking-simulator/SPEC.md#REQ-209
    /// </summary>
    public async Task<RoomBoard> GetAsync(CancellationToken cancellationToken = default)
    {
        HotelOpsSnapshot snapshot;
        try
        {
            snapshot = await gateway.ReadSnapshotAsync(endpoint.RequireBaseUrl(), cancellationToken);
        }
        catch (HotelOpsUnavailableException exception)
        {
            throw new DomainRuleException(ErrorCodes.HotelOpsUnreachable, exception.Message);
        }

        return new RoomBoard(
            DateTimeOffset.UtcNow,
            [.. snapshot.Rooms
                .OrderBy(room => room.State.BranchCode, StringComparer.Ordinal)
                .ThenBy(room => room.State.Floor)
                .ThenBy(room => room.State.RoomCode, StringComparer.Ordinal)
                .Select(room => new RoomBoardItem(room.State, room.RowVersion, ActionsFor(room.State)))]);
    }

    /// <summary>@ears .sdd/features/booking-simulator/SPEC.md#REQ-205</summary>
    public static IReadOnlyList<RoomAction> ActionsFor(HotelOpsRoomState room) => room.Status switch
    {
        Domain.Enums.RoomStatus.READY when !room.IsBlocked => [RoomAction.RESERVE],
        Domain.Enums.RoomStatus.RESERVED => [RoomAction.CHECK_IN, RoomAction.CANCEL],
        Domain.Enums.RoomStatus.OCCUPIED => [RoomAction.CHECK_OUT],
        _ => [],
    };
}
