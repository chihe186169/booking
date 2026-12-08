using BookingSimulator.Api.Domain;
using BookingSimulator.Api.Shared.Errors;
using BookingSimulator.Api.UseCase.Ports;

namespace BookingSimulator.Api.UseCase.Rooms;

/// <summary>
/// Chuyển một thao tác sang HotelOps. HotelOps quyết định hợp lệ hay không và chặn ghi đè bằng
/// <c>RowVersion</c>; Simulator không giữ trạng thái và không tự gửi lại.
/// </summary>
public sealed class RoomActionHandler(IHotelOpsGateway gateway, HotelOpsEndpoint endpoint)
{
    /// <summary>
    /// @ears .sdd/features/booking-simulator/SPEC.md#REQ-206
    /// @ears .sdd/features/booking-simulator/SPEC.md#REQ-207
    /// </summary>
    public async Task ExecuteAsync(
        long roomId,
        RoomAction action,
        string rowVersion,
        CancellationToken cancellationToken = default)
    {
        var command = new HotelOpsCommand(ToHotelOps(action), roomId, Guid.NewGuid(), rowVersion);
        var result = await gateway.SendAsync(endpoint.RequireBaseUrl(), command, cancellationToken);

        if (result.Accepted)
        {
            return;
        }

        throw result.Outcome switch
        {
            HotelOpsOutcome.NOT_SENT => new DomainRuleException(ErrorCodes.HotelOpsUnreachable, Describe(result)),
            HotelOpsOutcome.UNKNOWN => new DomainRuleException(
                ErrorCodes.HotelOpsResultUnknown,
                "HotelOps không phản hồi rõ kết quả. Làm mới bảng phòng và kiểm tra trạng thái trước khi thao tác lại."),
            _ => new DomainRuleException(ErrorCodes.HotelOpsRejected, Describe(result)),
        };
    }

    private static string ToHotelOps(RoomAction action) => action switch
    {
        RoomAction.RESERVE => "reserve",
        RoomAction.CHECK_IN => "check-in",
        RoomAction.CHECK_OUT => "check-out",
        RoomAction.CANCEL => "cancel-reservation",
        _ => throw new DomainRuleException(ErrorCodes.ValidationError, "Thao tác không hợp lệ."),
    };

    private static string Describe(HotelOpsCommandResult result) => result.ErrorCode switch
    {
        "STALE_ROW_VERSION" or "TRANSACTION_RETRY_REQUIRED" => "Phòng vừa thay đổi trên HotelOps, hãy thử lại.",
        "ROOM_NOT_FOUND" => "HotelOps không tìm thấy phòng.",
        "ROOM_NOT_READY" => "HotelOps báo phòng chưa sẵn sàng.",
        "ROOM_NOT_RESERVED" => "HotelOps báo phòng chưa được giữ.",
        "ROOM_NOT_OCCUPIED" => "HotelOps báo phòng không có khách.",
        "ACTIVE_ROOM_WORK_BLOCKS_DEPARTURE" => "HotelOps còn công việc buồng phòng đang mở, chưa trả phòng được.",
        "BRANCH_INACTIVE" => "Chi nhánh đã ngừng hoạt động trên HotelOps.",
        "ROOM_INACTIVE" => "Phòng đã ngừng hoạt động trên HotelOps.",
        "PMS_KEY_MISSING" => "Chưa cấu hình API Key tích hợp.",
        "PMS_KEY_REJECTED" => "HotelOps từ chối API Key tích hợp.",
        _ when result.Outcome == HotelOpsOutcome.NOT_SENT => "Không kết nối được HotelOps.",
        _ => $"HotelOps từ chối ({result.ErrorCode}).",
    };
}
