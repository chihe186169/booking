using BookingSimulator.Api.Domain.Entities;
using BookingSimulator.Api.UseCase.Ports;
using Microsoft.EntityFrameworkCore;

namespace BookingSimulator.Api.Infra.Persistence.Repositories;

public sealed class RoomMoveHistoryRepository(BookingSimulatorDbContext db) : IRoomMoveHistoryRepository
{
    public async Task AddAsync(RoomMoveHistory history, CancellationToken cancellationToken = default)
    {
        await db.RoomMoveHistories.AddAsync(history, cancellationToken);
    }

    public async Task<IReadOnlyList<RoomMoveHistory>> ListByBookingAsync(
        int bookingId,
        CancellationToken cancellationToken = default) =>
        await db.RoomMoveHistories
            .AsNoTracking()
            .Where(history => history.BookingId == bookingId)
            .OrderBy(history => history.MovedAt)
            .ToListAsync(cancellationToken);
}
