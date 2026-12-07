using BookingSimulator.Api.Domain.Entities;

namespace BookingSimulator.Api.UseCase.Ports;

/// <summary>Chi nhánh HotelOps đang hoạt động.</summary>
public sealed record HotelOpsBranch(long BranchId, string Code, string Name);

/// <summary>Phòng HotelOps kèm <c>RowVersion</c> chỉ dùng khi gửi lệnh.</summary>
public sealed record HotelOpsRoom(HotelOpsRoomState State, string RowVersion);

public sealed record HotelOpsSnapshot(
    IReadOnlyList<HotelOpsBranch> Branches,
    IReadOnlyList<HotelOpsRoom> Rooms,
    IReadOnlyList<string> Problems);

public enum HotelOpsOutcome
{
    SUCCESS,

    /// <summary>HotelOps xác nhận đã xử lý đúng khóa thao tác này trước đó.</summary>
    ALREADY_APPLIED,

    /// <summary>HotelOps từ chối, không thay đổi dữ liệu.</summary>
    REJECTED,

    /// <summary>Chưa gửi được tới HotelOps.</summary>
    NOT_SENT,

    /// <summary>Đã gửi nhưng không biết HotelOps có xử lý hay không.</summary>
    UNKNOWN,
}

public sealed record HotelOpsCommand(
    string Action,
    long RoomId,
    Guid OperationKey,
    string RowVersion,
    string? Reason,
    long? TargetRoomId,
    string? TargetRowVersion);

public sealed record HotelOpsCommandResult(HotelOpsOutcome Outcome, string? ErrorCode, string? ResponseBody)
{
    public bool Accepted => Outcome is HotelOpsOutcome.SUCCESS or HotelOpsOutcome.ALREADY_APPLIED;
}

/// <summary>HotelOps không đọc được (mất kết nối, chưa cấu hình API Key, khóa bị từ chối).</summary>
public sealed class HotelOpsUnavailableException(string message) : Exception(message);

/// <summary>Cổng gọi API tích hợp HotelOps. API Key nằm hoàn toàn ở adapter.</summary>
public interface IHotelOpsGateway
{
    bool IsConfigured { get; }

    Task<HotelOpsSnapshot> ReadSnapshotAsync(string baseUrl, CancellationToken cancellationToken = default);

    Task<HotelOpsCommandResult> SendAsync(
        string baseUrl,
        HotelOpsCommand command,
        CancellationToken cancellationToken = default);
}
