using BookingSimulator.Api.Domain.Entities;
using BookingSimulator.Api.Domain.Enums;
using BookingSimulator.Api.UseCase.Ports;
using Microsoft.EntityFrameworkCore;

namespace BookingSimulator.Api.Infra.Persistence.Repositories;

public sealed class BookingRepository(BookingSimulatorDbContext db) : IBookingRepository
{
    public Task<Booking?> GetByIdAsync(int bookingId, CancellationToken cancellationToken = default) =>
        db.Bookings.FirstOrDefaultAsync(booking => booking.BookingId == bookingId, cancellationToken);

    public Task<Booking?> GetByCodeAsync(string bookingCode, CancellationToken cancellationToken = default) =>
        db.Bookings.FirstOrDefaultAsync(booking => booking.BookingCode == bookingCode, cancellationToken);

    public async Task<IReadOnlyList<Booking>> ListAsync(CancellationToken cancellationToken = default) =>
        await db.Bookings
            .AsNoTracking()
            .OrderByDescending(booking => booking.CreatedAt)
            .ToListAsync(cancellationToken);

    public async Task<IReadOnlyList<Booking>> ListActiveByRoomAsync(
        int roomId,
        CancellationToken cancellationToken = default) =>
        await db.Bookings
            .Where(booking => booking.RoomId == roomId && booking.Status != BookingStatus.CANCELLED)
            .ToListAsync(cancellationToken);

    public Task<bool> HasOverlapAsync(
        int roomId,
        DateOnly checkInDate,
        DateOnly checkOutDate,
        int? excludeBookingId,
        CancellationToken cancellationToken = default) =>
        db.Bookings.AnyAsync(
            booking =>
                booking.RoomId == roomId
                && (booking.Status == BookingStatus.RESERVED || booking.Status == BookingStatus.IN_HOUSE)
                && booking.CheckInDate < checkOutDate
                && booking.CheckOutDate > checkInDate
                && (excludeBookingId == null || booking.BookingId != excludeBookingId),
            cancellationToken);

    public async Task AddAsync(Booking booking, CancellationToken cancellationToken = default)
    {
        await db.Bookings.AddAsync(booking, cancellationToken);
    }
}
