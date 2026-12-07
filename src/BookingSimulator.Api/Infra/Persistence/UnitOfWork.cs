using System.Data;
using BookingSimulator.Api.Domain;
using BookingSimulator.Api.Shared.Errors;
using BookingSimulator.Api.UseCase.Ports;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;

namespace BookingSimulator.Api.Infra.Persistence;

public sealed class UnitOfWork(BookingSimulatorDbContext db) : IUnitOfWork
{
    /// <summary>Số lần thử lại tối đa sau lần chạy đầu khi gặp xung đột đồng thời (NFR-017).</summary>
    public const int MaxRetries = 3;

    /// <summary>1205: deadlock victim; 3960: snapshot isolation update conflict.</summary>
    private static readonly int[] RetryableSqlErrors = [1205, 3960];

    public Task<int> SaveChangesAsync(CancellationToken cancellationToken = default) =>
        db.SaveChangesAsync(cancellationToken);

    /// <summary>
    /// Chạy <paramref name="operation"/> trong transaction Serializable. Chỉ thử lại khi lỗi xảy ra
    /// trước commit và là deadlock/xung đột đồng thời: transaction cũ đã rollback, ChangeTracker được
    /// xóa và lần thử sau đọc lại toàn bộ state từ database, nên không có ghi một phần nào được giữ.
    /// Side effect ngoài database (gửi HotelOps) chạy sau commit, ngoài hàm này.
    /// </summary>
    /// <summary>@ears .sdd/features/booking-simulator/SPEC.md#NFR-017</summary>
    public async Task<T> ExecuteSerializableAsync<T>(
        Func<CancellationToken, Task<T>> operation,
        CancellationToken cancellationToken = default)
    {
        if (db.Database.CurrentTransaction is not null)
        {
            return await operation(cancellationToken);
        }

        for (var attempt = 0; ; attempt++)
        {
            var committing = false;
            try
            {
                await using var transaction = await db.Database.BeginTransactionAsync(
                    IsolationLevel.Serializable,
                    cancellationToken);

                var result = await operation(cancellationToken);
                await db.SaveChangesAsync(cancellationToken);
                committing = true;
                await transaction.CommitAsync(cancellationToken);
                return result;
            }
            catch (Exception exception) when (!committing && IsRetryable(exception))
            {
                db.ChangeTracker.Clear();
                if (attempt >= MaxRetries)
                {
                    throw new DomainRuleException(
                        ErrorCodes.ConcurrencyConflict,
                        "Dữ liệu đang được cập nhật đồng thời. Không có thay đổi nào được lưu; vui lòng thử lại.");
                }
            }
        }
    }

    public async Task<T> DryRunAsync<T>(
        Func<CancellationToken, Task<T>> operation,
        CancellationToken cancellationToken = default)
    {
        try
        {
            await using var transaction = await db.Database.BeginTransactionAsync(
                IsolationLevel.Serializable,
                cancellationToken);

            var result = await operation(cancellationToken);
            await db.SaveChangesAsync(cancellationToken);
            await transaction.RollbackAsync(cancellationToken);
            return result;
        }
        finally
        {
            db.ChangeTracker.Clear();
        }
    }

    public void DiscardChanges() => db.ChangeTracker.Clear();

    /// <summary>Không thử lại lỗi trong lúc commit vì không biết commit đã thành công hay chưa.</summary>
    internal static bool IsRetryable(Exception exception)
    {
        for (var current = exception; current is not null; current = current.InnerException)
        {
            if (current is DbUpdateConcurrencyException)
            {
                return true;
            }

            if (current is SqlException sql && sql.Errors.Cast<SqlError>().Any(e => RetryableSqlErrors.Contains(e.Number)))
            {
                return true;
            }
        }

        return false;
    }
}
