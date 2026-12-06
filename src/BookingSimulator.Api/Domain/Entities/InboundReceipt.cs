using BookingSimulator.Api.Domain.Enums;

namespace BookingSimulator.Api.Domain.Entities;

/// <summary>
/// Sổ nhận sự kiện inbound theo EventId. Khóa chính EventId là cơ chế chống xử lý trùng.
/// </summary>
public sealed class InboundReceipt
{
    public string EventId { get; private set; } = string.Empty;

    public string RoomCode { get; private set; } = string.Empty;

    public int TurnoverNo { get; private set; }

    public RoomStatus AppliedStatus { get; private set; }

    public InspectionResult Inspection { get; private set; }

    public DateTime ReceivedAt { get; private set; }

    private InboundReceipt()
    {
    }

    public static InboundReceipt Create(
        string eventId,
        string roomCode,
        int turnoverNo,
        RoomStatus appliedStatus,
        InspectionResult inspection,
        DateTime now)
    {
        return new InboundReceipt
        {
            EventId = eventId,
            RoomCode = roomCode,
            TurnoverNo = turnoverNo,
            AppliedStatus = appliedStatus,
            Inspection = inspection,
            ReceivedAt = now,
        };
    }
}
