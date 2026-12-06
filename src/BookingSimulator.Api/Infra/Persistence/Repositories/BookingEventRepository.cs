using BookingSimulator.Api.Domain.Entities;
using BookingSimulator.Api.Domain.Enums;
using BookingSimulator.Api.UseCase.Ports;
using Microsoft.EntityFrameworkCore;

namespace BookingSimulator.Api.Infra.Persistence.Repositories;

public sealed class BookingEventRepository(BookingSimulatorDbContext db) : IBookingEventRepository
{
    public async Task AddAsync(BookingEvent bookingEvent, CancellationToken cancellationToken = default)
    {
        await db.BookingEvents.AddAsync(bookingEvent, cancellationToken);
    }

    public Task<BookingEvent?> GetByEventIdAsync(
        string eventId,
        EventDirection direction,
        CancellationToken cancellationToken = default) =>
        db.BookingEvents.FirstOrDefaultAsync(
            bookingEvent => bookingEvent.EventId == eventId && bookingEvent.Direction == direction,
            cancellationToken);

    public async Task<IReadOnlyList<BookingEvent>> ListRecentAsync(
        int take,
        EventDirection? direction = null,
        DeliveryStatus? status = null,
        CancellationToken cancellationToken = default) =>
        await db.BookingEvents
            .AsNoTracking()
            .Where(bookingEvent =>
                (direction == null || bookingEvent.Direction == direction)
                && (status == null || bookingEvent.Status == status))
            .OrderByDescending(bookingEvent => bookingEvent.CreatedAt)
            .Take(take)
            .ToListAsync(cancellationToken);

    public Task<BookingEvent?> GetLatestAppliedInboundAsync(
        string roomCode,
        int turnoverNo,
        CancellationToken cancellationToken = default) =>
        db.BookingEvents
            .Where(bookingEvent => bookingEvent.Direction == EventDirection.INBOUND
                && bookingEvent.Status == DeliveryStatus.RECEIVED
                && bookingEvent.RoomCode == roomCode
                && bookingEvent.TurnoverNo == turnoverNo)
            .OrderByDescending(bookingEvent => bookingEvent.OccurredAt)
            .FirstOrDefaultAsync(cancellationToken);

    public async Task<IReadOnlyList<BookingEvent>> ListByBookingAsync(
        int bookingId,
        CancellationToken cancellationToken = default) =>
        await db.BookingEvents
            .AsNoTracking()
            .Where(bookingEvent => bookingEvent.BookingId == bookingId)
            .OrderBy(bookingEvent => bookingEvent.CreatedAt)
            .ToListAsync(cancellationToken);
}
