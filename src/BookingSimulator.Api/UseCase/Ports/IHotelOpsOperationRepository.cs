using BookingSimulator.Api.Domain.Entities;

namespace BookingSimulator.Api.UseCase.Ports;

public interface IHotelOpsOperationRepository
{
    Task AddAsync(HotelOpsOperation operation, CancellationToken cancellationToken = default);

    Task<HotelOpsOperation?> GetAsync(Guid operationId, CancellationToken cancellationToken = default);

    Task<IReadOnlyList<HotelOpsOperation>> ListUnresolvedAsync(CancellationToken cancellationToken = default);

    /// <summary>Các thao tác đã thành công của một booking, mới nhất trước.</summary>
    Task<IReadOnlyList<HotelOpsOperation>> ListSucceededAsync(
        string bookingCode,
        CancellationToken cancellationToken = default);

    Task<IReadOnlyList<HotelOpsOperation>> ListRecentAsync(int take, CancellationToken cancellationToken = default);
}
