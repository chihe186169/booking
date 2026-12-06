using BookingSimulator.Api.Domain.Entities;

namespace BookingSimulator.Api.UseCase.Ports;

public interface IInboundReceiptRepository
{
    Task<bool> ExistsAsync(string eventId, CancellationToken cancellationToken = default);

    Task AddAsync(InboundReceipt receipt, CancellationToken cancellationToken = default);
}
