using BookingSimulator.Api.Domain.Entities;
using BookingSimulator.Api.Domain.Enums;
using BookingSimulator.Api.UseCase.Ports;

namespace BookingSimulator.Api.UseCase.Bookings;

/// <summary>Kết quả chung cho check-in, walk-in, check-out, chuyển phòng và hủy.</summary>
public sealed record BookingActionResult(
    string BookingCode,
    string RoomCode,
    BookingStatus Status,
    RoomStatus RoomStatus,
    int TurnoverNo,
    DateTime? OccurredAt,
    bool Idempotent,
    string? OutboundEventId,
    DeliveryStatus? OutboundStatus,
    string? SourceRoomCode = null,
    string? OutboundError = null)
{
    public static BookingActionResult Applied(
        Booking booking,
        Room room,
        BookingEvent outbound,
        DateTime now,
        string? sourceRoomCode = null) => new(
            booking.BookingCode,
            room.RoomCode,
            booking.Status,
            room.Status,
            room.TurnoverNo,
            now,
            false,
            outbound.EventId,
            outbound.Status,
            sourceRoomCode);

    /// <summary>
    /// Kết quả cho yêu cầu lặp lại: trả mốc thời gian và sự kiện outbound đã ghi lần đầu, không tạo mới.
    /// </summary>
    public static async Task<BookingActionResult> IdempotentAsync(
        IBookingEventRepository bookingEventRepository,
        Booking booking,
        Room room,
        BookingEventType eventType,
        CancellationToken cancellationToken,
        string? sourceRoomCode = null)
    {
        var existing = (await bookingEventRepository.ListByBookingAsync(booking.BookingId, cancellationToken))
            .Where(evt => evt.EventType == eventType && evt.Direction == EventDirection.OUTBOUND)
            .OrderBy(evt => evt.CreatedAt)
            .LastOrDefault();

        return new BookingActionResult(
            booking.BookingCode,
            room.RoomCode,
            booking.Status,
            room.Status,
            room.TurnoverNo,
            existing?.CreatedAt,
            true,
            existing?.EventId,
            existing?.Status,
            sourceRoomCode);
    }
}
