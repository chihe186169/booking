using BookingSimulator.Api.Domain;
using BookingSimulator.Api.Shared.Errors;
using BookingSimulator.Api.UseCase.Ports;
using BookingSimulator.Api.UseCase.Rooms;

namespace BookingSimulator.Api.UseCase.Sync;

public sealed record SyncRequestList(DateTimeOffset ReadAt, IReadOnlyList<SyncRequest> Requests);

/// <summary>Phần HotelOps gọi vào: lấy yêu cầu đang chờ và báo kết quả đồng bộ.</summary>
public sealed class SyncRequestService(ISyncRequestStore store, TimeProvider clock, RoomSyncPolicy policy)
{
    public const int MaxErrorCodeLength = 64;
    public const int MaxMessageLength = 300;

    /// <summary>
    /// Không chỉ định trạng thái thì trả các yêu cầu đang chờ. Yêu cầu chờ chỉ lộ ra cho HotelOps sau độ trễ đồng bộ
    /// kể từ lúc tạo, để HotelOps không thấy thay đổi của Booking ngay lập tức.
    /// @ears .sdd/features/booking-simulator/SPEC.md#REQ-212
    /// </summary>
    public SyncRequestList List(SyncStatus? status)
    {
        var now = clock.GetUtcNow();
        var wanted = status ?? SyncStatus.PENDING_SYNC;
        var requests = store.List(wanted);

        return new SyncRequestList(
            now,
            wanted == SyncStatus.PENDING_SYNC
                ? [.. requests.Where(request => now - request.CreatedAt >= policy.Delay)]
                : requests);
    }

    /// <summary>
    /// Ghi kết quả HotelOps báo về. Báo lặp đúng kết quả cũ là hợp lệ để HotelOps gửi lại khi mất phản hồi.
    /// @ears .sdd/features/booking-simulator/SPEC.md#REQ-213
    /// </summary>
    public void Report(Guid requestId, SyncStatus? outcome, string? errorCode, string? message)
    {
        if (outcome is not (SyncStatus.APPLIED or SyncStatus.REJECTED))
        {
            throw new DomainRuleException(ErrorCodes.ValidationError, "Kết quả phải là APPLIED hoặc REJECTED.");
        }

        if (errorCode?.Length > MaxErrorCodeLength || message?.Length > MaxMessageLength)
        {
            throw new DomainRuleException(ErrorCodes.ValidationError, "Mã lỗi hoặc thông báo quá dài.");
        }

        // Kết quả thành công không mang lý do từ chối.
        var resolution = outcome == SyncStatus.APPLIED
            ? store.Resolve(requestId, SyncStatus.APPLIED, null, null)
            : store.Resolve(requestId, SyncStatus.REJECTED, Clean(errorCode), Clean(message));

        switch (resolution.Kind)
        {
            case SyncResolveKind.NotFound:
                throw new DomainRuleException(ErrorCodes.SyncRequestNotFound, "Không tìm thấy yêu cầu đồng bộ.");
            case SyncResolveKind.Conflict:
                throw new DomainRuleException(
                    ErrorCodes.SyncResultConflict,
                    "Yêu cầu này đã có kết quả khác, không đổi được.");
        }
    }

    private static string? Clean(string? value) => string.IsNullOrWhiteSpace(value) ? null : value.Trim();
}
