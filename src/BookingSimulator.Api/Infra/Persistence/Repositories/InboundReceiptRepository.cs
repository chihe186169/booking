using BookingSimulator.Api.Domain.Entities;
using BookingSimulator.Api.UseCase.Ports;
using Microsoft.EntityFrameworkCore;

namespace BookingSimulator.Api.Infra.Persistence.Repositories;

public sealed class InboundReceiptRepository(BookingSimulatorDbContext db) : IInboundReceiptRepository
{
    public Task<bool> ExistsAsync(string eventId, CancellationToken cancellationToken = default) =>
        db.InboundReceipts.AnyAsync(receipt => receipt.EventId == eventId, cancellationToken);

    public async Task AddAsync(InboundReceipt receipt, CancellationToken cancellationToken = default)
    {
        await db.InboundReceipts.AddAsync(receipt, cancellationToken);
    }
}
