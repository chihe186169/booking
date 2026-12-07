using BookingSimulator.Api.Domain.Entities;
using BookingSimulator.Api.UseCase.Ports;
using Microsoft.EntityFrameworkCore;

namespace BookingSimulator.Api.Infra.Persistence.Repositories;

public sealed class HotelOpsOperationRepository(BookingSimulatorDbContext db) : IHotelOpsOperationRepository
{
    public async Task AddAsync(HotelOpsOperation operation, CancellationToken cancellationToken = default) =>
        await db.HotelOpsOperations.AddAsync(operation, cancellationToken);

    public Task<HotelOpsOperation?> GetAsync(Guid operationId, CancellationToken cancellationToken = default) =>
        db.HotelOpsOperations.FirstOrDefaultAsync(operation => operation.OperationId == operationId, cancellationToken);

    public async Task<IReadOnlyList<HotelOpsOperation>> ListUnresolvedAsync(
        CancellationToken cancellationToken = default) =>
        await db.HotelOpsOperations
            .Where(operation => operation.Status == HotelOpsOperationStatus.PENDING
                || operation.Status == HotelOpsOperationStatus.LOCAL_PENDING)
            .ToListAsync(cancellationToken);

    public async Task<IReadOnlyList<HotelOpsOperation>> ListSucceededAsync(
        string bookingCode,
        CancellationToken cancellationToken = default) =>
        await db.HotelOpsOperations
            .AsNoTracking()
            .Where(operation => operation.BookingCode == bookingCode
                && operation.Status == HotelOpsOperationStatus.SUCCEEDED)
            .OrderByDescending(operation => operation.CreatedAt)
            .ToListAsync(cancellationToken);

    public async Task<IReadOnlyList<HotelOpsOperation>> ListRecentAsync(
        int take,
        CancellationToken cancellationToken = default) =>
        await db.HotelOpsOperations
            .AsNoTracking()
            .OrderByDescending(operation => operation.CreatedAt)
            .Take(take)
            .ToListAsync(cancellationToken);
}
