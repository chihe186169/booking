using BookingSimulator.Api.Domain;
using BookingSimulator.Api.Shared.Errors;
using BookingSimulator.Api.UseCase.Ports;
using BookingSimulator.Api.UseCase.Sync;

namespace BookingSimulator.Api.UseCase.Rooms;

/// <summary>
/// Ghi nhận thao tác của người vận hành thành một yêu cầu chờ đồng bộ. Simulator không gửi gì sang HotelOps:
/// HotelOps tự đến lấy yêu cầu, quyết định hợp lệ hay không (kể cả kiểm tra <c>RowVersion</c>) rồi báo kết quả.
/// </summary>
public sealed class RoomActionHandler(ISyncRequestStore store)
{
    /// <summary>
    /// @ears .sdd/features/booking-simulator/SPEC.md#REQ-211
    /// </summary>
    public SyncRequest Execute(long roomId, RoomAction action, string rowVersion) =>
        store.TrySubmit(roomId, action, rowVersion)
        ?? throw new DomainRuleException(
            ErrorCodes.SyncPending,
            "Phòng này đang chờ HotelOps đồng bộ yêu cầu trước, chưa gửi thêm được.");
}
