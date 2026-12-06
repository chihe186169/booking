using BookingSimulator.Api.Domain.Entities;
using BookingSimulator.Api.Domain.Enums;

namespace BookingSimulator.Api.UseCase.Ports;

public interface IBookingEventRepository
{
    Task AddAsync(BookingEvent bookingEvent, CancellationToken cancellationToken = default);

    Task<BookingEvent?> GetByEventIdAsync(
        string eventId,
        EventDirection direction,
        CancellationToken cancellationToken = default);

    Task<IReadOnlyList<BookingEvent>> ListRecentAsync(
        int take,
        EventDirection? direction = null,
        DeliveryStatus? status = null,
        CancellationToken cancellationToken = default);

    /// <summary>Event inbound đã áp dụng (RECEIVED) có occurredAt muộn nhất cho phòng và turnover.</summary>
    Task<BookingEvent?> GetLatestAppliedInboundAsync(
        string roomCode,
        int turnoverNo,
        CancellationToken cancellationToken = default);

    Task<IReadOnlyList<BookingEvent>> ListByBookingAsync(
        int bookingId,
        CancellationToken cancellationToken = default);
}
