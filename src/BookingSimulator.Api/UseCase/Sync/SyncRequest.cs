using BookingSimulator.Api.UseCase.Rooms;

namespace BookingSimulator.Api.UseCase.Sync;

/// <summary>
/// Vòng đời một yêu cầu của người vận hành: chờ HotelOps đến lấy, rồi HotelOps báo đã áp dụng hoặc từ chối.
/// </summary>
public enum SyncStatus
{
    PENDING_SYNC,
    APPLIED,
    REJECTED,
}

/// <summary>
/// Yêu cầu đặt hoặc hủy phòng do Simulator giữ để HotelOps đồng bộ. <c>RowVersion</c> là phiên bản phòng
/// người vận hành đã thấy, HotelOps dùng nó để từ chối khi phòng đã đổi.
/// </summary>
public sealed record SyncRequest(
    Guid RequestId,
    long RoomId,
    RoomAction Action,
    string RowVersion,
    SyncStatus Status,
    DateTimeOffset CreatedAt,
    DateTimeOffset? ResolvedAt,
    string? ErrorCode,
    string? Message);

public enum SyncResolveKind
{
    /// <summary>Lần báo kết quả đầu tiên, đã ghi nhận.</summary>
    Resolved,

    /// <summary>HotelOps báo lại đúng kết quả đã ghi nhận, không đổi gì.</summary>
    AlreadyResolved,

    /// <summary>Yêu cầu đã có kết quả khác.</summary>
    Conflict,

    NotFound,
}

public sealed record SyncResolution(SyncResolveKind Kind, SyncRequest? Request);
