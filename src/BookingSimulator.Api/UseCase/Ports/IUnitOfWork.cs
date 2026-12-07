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

    /// <summary>
    /// Chạy <paramref name="operation"/> rồi hủy toàn bộ thay đổi: kiểm tra nghiệp vụ cục bộ trước khi gửi
    /// lệnh sang HotelOps. Entity đã đọc trước đó không còn được theo dõi, phải đọc lại.
    /// </summary>
    Task<T> DryRunAsync<T>(
        Func<CancellationToken, Task<T>> operation,
        CancellationToken cancellationToken = default);

    /// <summary>Bỏ mọi thay đổi chưa lưu, dùng sau khi một giao dịch thất bại.</summary>
    void DiscardChanges();
}
