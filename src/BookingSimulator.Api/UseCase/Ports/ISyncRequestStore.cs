using BookingSimulator.Api.UseCase.Rooms;
using BookingSimulator.Api.UseCase.Sync;

namespace BookingSimulator.Api.UseCase.Ports;

/// <summary>
/// Nơi Simulator giữ các yêu cầu chờ HotelOps đồng bộ. Mọi thao tác phải an toàn khi nhiều request chạy cùng lúc.
/// </summary>
public interface ISyncRequestStore
{
    /// <summary>Tạo yêu cầu mới; trả <c>null</c> nếu phòng đã có yêu cầu đang chờ.</summary>
    SyncRequest? TrySubmit(long roomId, RoomAction action, string rowVersion);

    /// <summary>Các yêu cầu theo thứ tự tạo, cũ trước.</summary>
    IReadOnlyList<SyncRequest> List(SyncStatus? status);

    /// <summary>Yêu cầu mới nhất của từng phòng.</summary>
    IReadOnlyDictionary<long, SyncRequest> LatestByRoom();

    SyncResolution Resolve(Guid requestId, SyncStatus outcome, string? errorCode, string? message);
}
