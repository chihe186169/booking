using BookingSimulator.Api.Domain.Enums;

namespace BookingSimulator.Api.Domain.Entities;

/// <summary>Lịch sử chuyển phòng của một booking.</summary>
public sealed class RoomMoveHistory
{
    public int RoomMoveHistoryId { get; private set; }

    public int BookingId { get; private set; }

    public int FromRoomId { get; private set; }

    public int ToRoomId { get; private set; }

    public DateTime MovedAt { get; private set; }

    /// <summary>Rỗng với bản ghi trước v2.0.0.</summary>
    public SourceRoomCondition? SourceRoomCondition { get; private set; }

    public RoomStatus? SourceStatusAfter { get; private set; }

    public string? Reason { get; private set; }

    private RoomMoveHistory()
    {
    }

    /// <remarks>@ears .sdd/features/booking-simulator/SPEC.md#REQ-038</remarks>
    public static RoomMoveHistory Create(
        int bookingId,
        int fromRoomId,
        int toRoomId,
        DateTime now,
        SourceRoomCondition sourceRoomCondition,
        RoomStatus sourceStatusAfter,
        string? reason)
    {
        return new RoomMoveHistory
        {
            BookingId = bookingId,
            FromRoomId = fromRoomId,
            ToRoomId = toRoomId,
            MovedAt = now,
            SourceRoomCondition = sourceRoomCondition,
            SourceStatusAfter = sourceStatusAfter,
            Reason = reason,
        };
    }
}
