using BookingSimulator.Api.Domain.Entities;

namespace BookingSimulator.Api.UseCase.Ports;

public interface IRoomRepository
{
    Task<Room?> GetByIdAsync(int roomId, CancellationToken cancellationToken = default);

    Task<Room?> GetByCodeAsync(string branchCode, string roomCode, CancellationToken cancellationToken = default);

    Task<IReadOnlyList<Room>> ListAsync(CancellationToken cancellationToken = default);

    Task<int> CountAsync(CancellationToken cancellationToken = default);

    /// <summary>Các phòng đã ánh xạ với HotelOps, được theo dõi để cập nhật.</summary>
    Task<IReadOnlyList<Room>> ListMappedForUpdateAsync(CancellationToken cancellationToken = default);

    Task AddAsync(Room room, CancellationToken cancellationToken = default);
}
