using BookingSimulator.Api.Domain.Entities;

namespace BookingSimulator.Api.UseCase.Ports;

/// <summary>Phòng do HotelOps đẩy sang kèm <c>RowVersion</c> để HotelOps kiểm tra khi đồng bộ yêu cầu.</summary>
public sealed record HotelOpsRoom(HotelOpsRoomState State, string RowVersion);

/// <summary>Toàn bộ danh sách phòng ở một lần HotelOps đẩy và lúc Booking nhận được.</summary>
public sealed record RoomSnapshot(DateTimeOffset ReceivedAt, IReadOnlyList<HotelOpsRoom> Rooms);

/// <param name="Shown">Lần đẩy đang hiển thị: lần mới nhất đã nhận đủ lâu (xem độ trễ đồng bộ).</param>
/// <param name="LastReceivedAt">Lần đẩy mới nhất, kể cả chưa đến lúc hiển thị; dùng để biết HotelOps còn sống.</param>
public sealed record RoomSnapshotView(RoomSnapshot Shown, DateTimeOffset LastReceivedAt);

/// <summary>
/// Nơi Simulator giữ danh sách phòng HotelOps đẩy sang. Mỗi lần đẩy thay thế toàn bộ lần trước, nhưng chỉ được hiển
/// thị sau một khoảng trễ để mô phỏng độ trễ đồng bộ giữa hai hệ thống.
/// </summary>
public interface IRoomSnapshotStore
{
    /// <summary>
    /// Lần đẩy đang hiển thị, hoặc <c>null</c> nếu HotelOps chưa đẩy lần nào kể từ khi API chạy. Lần đẩy đầu tiên
    /// hiện ngay để bảng không trống trong lúc chờ.
    /// </summary>
    RoomSnapshotView? View();

    void Replace(IReadOnlyList<HotelOpsRoom> rooms);
}
