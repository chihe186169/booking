using BookingSimulator.Api.Domain;
using BookingSimulator.Api.Domain.Entities;
using BookingSimulator.Api.Shared.Errors;
using BookingSimulator.Api.UseCase.Ports;
using BookingSimulator.Api.UseCase.Sync;

namespace BookingSimulator.Api.UseCase.Rooms;

/// <summary>Simulator chỉ đặt và hủy đặt phòng.</summary>
public enum RoomAction
{
    RESERVE,
    CANCEL,
}

/// <param name="Sync">
/// Yêu cầu đang chờ HotelOps, hoặc yêu cầu vừa bị từ chối; <c>null</c> nếu phòng không có gì cần báo.
/// </param>
public sealed record RoomBoardItem(
    HotelOpsRoomState Room,
    string RowVersion,
    IReadOnlyList<RoomAction> AvailableActions,
    SyncRequest? Sync);

/// <param name="ReadAt">Lúc HotelOps đẩy danh sách phòng đang hiển thị sang Booking.</param>
/// <param name="Stale">HotelOps đã lâu không đẩy phòng: vẫn hiển thị nhưng mọi thao tác bị khóa.</param>
public sealed record RoomBoard(DateTimeOffset ReadAt, bool Stale, IReadOnlyList<RoomBoardItem> Rooms);

/// <summary>
/// Bảng phòng dựng từ lần HotelOps đẩy đang hiển thị (đã qua độ trễ đồng bộ). Simulator không gọi HotelOps; chỉ gắn
/// thêm yêu cầu đồng bộ mà chính Simulator đang giữ, và cho thấy ngay kết quả dự kiến của thao tác vừa gửi.
/// </summary>
public sealed class RoomBoardQuery(
    IRoomSnapshotStore snapshots,
    ISyncRequestStore syncRequests,
    TimeProvider clock,
    RoomSyncPolicy policy)
{
    /// <summary>Lý do từ chối chỉ hiện trong thời gian này, sau đó coi như đã đọc.</summary>
    public static readonly TimeSpan RejectionVisibleFor = TimeSpan.FromMinutes(10);

    /// <summary>
    /// Sau khi HotelOps báo đã áp dụng, kết quả dự kiến còn được giữ tối đa chừng này (cộng độ trễ đồng bộ) để chờ
    /// danh sách phòng mới của HotelOps hiện ra; quá hạn thì bảng trở về đúng dữ liệu HotelOps.
    /// </summary>
    public static readonly TimeSpan SettleGrace = TimeSpan.FromSeconds(30);

    /// <summary>
    /// @ears .sdd/features/booking-simulator/SPEC.md#REQ-203
    /// @ears .sdd/features/booking-simulator/SPEC.md#REQ-204
    /// @ears .sdd/features/booking-simulator/SPEC.md#REQ-209
    /// @ears .sdd/features/booking-simulator/SPEC.md#REQ-214
    /// @ears .sdd/features/booking-simulator/SPEC.md#REQ-219
    /// </summary>
    public RoomBoard Get()
    {
        var view = snapshots.View()
            ?? throw new DomainRuleException(
                ErrorCodes.RoomsNotSynced,
                "HotelOps chưa đẩy danh sách phòng sang Booking.");

        var now = clock.GetUtcNow();
        var shown = view.Shown;
        var stale = now - view.LastReceivedAt > policy.StaleAfter;
        var latest = syncRequests.LatestByRoom();

        return new RoomBoard(
            shown.ReceivedAt,
            stale,
            [.. shown.Rooms
                .OrderBy(room => room.State.BranchCode, StringComparer.Ordinal)
                .ThenBy(room => room.State.Floor)
                .ThenBy(room => room.State.RoomCode, StringComparer.Ordinal)
                .Select(room => ToItem(room, latest.GetValueOrDefault(room.State.HotelOpsRoomId), shown, now, stale))]);
    }

    private RoomBoardItem ToItem(
        HotelOpsRoom room, SyncRequest? request, RoomSnapshot shown, DateTimeOffset now, bool stale)
    {
        var rejected = request?.Status == SyncStatus.REJECTED && now - request.ResolvedAt < RejectionVisibleFor;
        var overlay = request is not null && IsInFlight(request, shown, now);

        // Thao tác của chính Booking hiện ngay; trạng thái thật của HotelOps sẽ thay thế khi nó đồng bộ về.
        var state = overlay ? Preview(room.State, request!.Action) : room.State;

        // Đang chờ HotelOps, hoặc dữ liệu phòng đã cũ, thì không cho thao tác trên phòng này.
        return new RoomBoardItem(
            state,
            room.RowVersion,
            overlay || stale ? [] : ActionsFor(state),
            overlay || rejected ? request : null);
    }

    /// <summary>
    /// Yêu cầu còn đang trên đường đồng bộ: chưa có kết quả, hoặc HotelOps đã áp dụng nhưng lần đẩy đang hiển thị
    /// vẫn cũ hơn kết quả đó.
    /// </summary>
    private bool IsInFlight(SyncRequest request, RoomSnapshot shown, DateTimeOffset now) => request.Status switch
    {
        SyncStatus.PENDING_SYNC => true,
        SyncStatus.APPLIED => request.ResolvedAt is { } resolvedAt
            && resolvedAt > shown.ReceivedAt
            && now - resolvedAt < policy.Delay + SettleGrace,
        _ => false,
    };

    /// <summary>Kết quả dự kiến nếu HotelOps áp dụng yêu cầu: đặt thì RESERVED, hủy thì quay về trạng thái sẵn sàng.</summary>
    private static HotelOpsRoomState Preview(HotelOpsRoomState room, RoomAction action) => action switch
    {
        RoomAction.RESERVE => room with { Status = Domain.Enums.RoomStatus.RESERVED, SecondaryReadiness = null },
        _ => room with
        {
            Status = RoomStatusMapper.MapStatus("READY", room.SecondaryReadiness ?? "READY"),
            SecondaryReadiness = null,
        },
    };

    /// <summary>@ears .sdd/features/booking-simulator/SPEC.md#REQ-205</summary>
    public static IReadOnlyList<RoomAction> ActionsFor(HotelOpsRoomState room) => room.Status switch
    {
        Domain.Enums.RoomStatus.READY when !room.IsBlocked => [RoomAction.RESERVE],
        Domain.Enums.RoomStatus.RESERVED => [RoomAction.CANCEL],
        _ => [],
    };
}
