using BookingSimulator.Api.Domain.Entities;

namespace BookingSimulator.Api.UseCase.Ports;

public interface IRoomRepository
{
    Task<Room?> GetByIdAsync(int roomId, CancellationToken cancellationToken = default);

    Task<Room?> GetByCodeAsync(string branchCode, string roomCode, CancellationToken cancellationToken = default);

    Task<IReadOnlyList<Room>> ListAsync(CancellationToken cancellationToken = default);

    Task<int> CountAsync(CancellationToken cancellationToken = default);
}
