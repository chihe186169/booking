namespace BookingSimulator.Api.UseCase.Ports;

/// <summary>
/// Ranh giới giao dịch. <see cref="ExecuteSerializableAsync{T}"/> bọc thao tác kiểm tra-rồi-ghi
/// trong transaction Serializable để chặn hai booking chồng lấn được tạo đồng thời.
/// </summary>
public interface IUnitOfWork
{
    Task<int> SaveChangesAsync(CancellationToken cancellationToken = default);

    Task<T> ExecuteSerializableAsync<T>(
        Func<CancellationToken, Task<T>> operation,
        CancellationToken cancellationToken = default);
}
