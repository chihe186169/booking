using BookingSimulator.Api.Domain.Enums;

namespace BookingSimulator.Api.Domain.Entities;

/// <summary>
/// Bản ghi trao đổi với HotelOps. Outbound giữ trạng thái giao nhận; inbound giữ kết quả nhận
/// và nguồn (`HOTELOPS` hoặc `SIMULATED`) để không lẫn dữ liệu mô phỏng với tích hợp thật.
/// </summary>
public sealed class BookingEvent
{
    public int BookingEventId { get; private set; }

    public string EventId { get; private set; } = string.Empty;

    public int? BookingId { get; private set; }

    public BookingEventType EventType { get; private set; }

    public EventDirection Direction { get; private set; }

    public string RoomCode { get; private set; } = string.Empty;

    public int TurnoverNo { get; private set; }

    public DateTime OccurredAt { get; private set; }

    public StatusSource Source { get; private set; }

    public string Payload { get; private set; } = string.Empty;

    public DeliveryStatus Status { get; private set; }

    public int Attempts { get; private set; }

    public DateTime CreatedAt { get; private set; }

    public DateTime? LastAttemptAt { get; private set; }

    public string? LastError { get; private set; }

    private BookingEvent()
    {
    }

    public static BookingEvent CreateOutbound(
        string eventId,
        int bookingId,
        BookingEventType eventType,
        string roomCode,
        int turnoverNo,
        string payload,
        DateTime now)
    {
        return new BookingEvent
        {
            EventId = eventId,
            BookingId = bookingId,
            EventType = eventType,
            Direction = EventDirection.OUTBOUND,
            RoomCode = roomCode,
            TurnoverNo = turnoverNo,
            OccurredAt = now,
            Source = StatusSource.SIMULATOR,
            Payload = payload,
            Status = DeliveryStatus.PENDING,
            CreatedAt = now,
        };
    }

    /// <param name="status">`RECEIVED` khi đã áp dụng, `REJECTED` khi bị từ chối.</param>
    public static BookingEvent CreateInbound(
        string eventId,
        string roomCode,
        int turnoverNo,
        DateTime occurredAt,
        StatusSource source,
        string payload,
        DeliveryStatus status,
        string? error,
        DateTime now)
    {
        return new BookingEvent
        {
            EventId = eventId,
            EventType = BookingEventType.ROOM_STATUS,
            Direction = EventDirection.INBOUND,
            RoomCode = roomCode,
            TurnoverNo = turnoverNo,
            OccurredAt = occurredAt,
            Source = source,
            Payload = payload,
            Status = status,
            Attempts = 1,
            CreatedAt = now,
            LastAttemptAt = now,
            LastError = error,
        };
    }

    /// <summary>Ghi lần nhận lại một inbound `eventId` từng bị từ chối.</summary>
    public void RecordInboundResult(DeliveryStatus status, string payload, string? error, DateTime now)
    {
        Attempts += 1;
        LastAttemptAt = now;
        Status = status;
        Payload = payload;
        LastError = error;
    }

    public bool CanRetry => Direction == EventDirection.OUTBOUND && Status == DeliveryStatus.FAILED;

    public void RecordAttempt(bool acknowledged, string? error, DateTime now)
    {
        Attempts += 1;
        LastAttemptAt = now;
        Status = acknowledged ? DeliveryStatus.ACKNOWLEDGED : DeliveryStatus.FAILED;
        LastError = acknowledged ? null : error;
    }
}
