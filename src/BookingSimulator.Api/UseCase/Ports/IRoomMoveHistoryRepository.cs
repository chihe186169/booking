using BookingSimulator.Api.Domain.Entities;

namespace BookingSimulator.Api.UseCase.Ports;

public interface IRoomMoveHistoryRepository
{
    Task AddAsync(RoomMoveHistory history, CancellationToken cancellationToken = default);

    Task<IReadOnlyList<RoomMoveHistory>> ListByBookingAsync(
        int bookingId,
        CancellationToken cancellationToken = default);
}
