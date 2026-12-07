namespace BookingSimulator.Api.Domain.Entities;

public enum HotelOpsOperationKind
{
    RESERVE,
    CANCEL,
    CHECK_IN,
    WALK_IN,
    CHECK_OUT,
    MOVE,

    /// <summary>Đóng booking cục bộ sau khi HotelOps đã trả phòng; không có lệnh nào được gửi.</summary>
    CLOSE_LOCAL,
}

public enum HotelOpsOperationStatus
{
    /// <summary>Đã ghi ý định, chưa biết chắc HotelOps đã xử lý hết các bước hay chưa.</summary>
    PENDING,

    /// <summary>HotelOps đã xử lý, Booking chưa lưu được kết quả.</summary>
    LOCAL_PENDING,
    SUCCEEDED,
    FAILED,

    /// <summary>Người dùng bỏ theo dõi sau khi tự kiểm tra trên HotelOps.</summary>
    ABANDONED,
}

/// <summary>
/// Nhật ký một thao tác ghi sang HotelOps: được lưu trước khi gửi để không gửi trùng và để hoàn tất được
/// khi mất kết nối hoặc Booking lỗi giữa chừng.
/// </summary>
public sealed class HotelOpsOperation
{
    public Guid OperationId { get; private set; }

    public HotelOpsOperationKind Kind { get; private set; }

    public HotelOpsOperationStatus Status { get; private set; }

    public string? BookingCode { get; private set; }

    public string BranchCode { get; private set; } = string.Empty;

    public int RoomId { get; private set; }

    public string RoomCode { get; private set; } = string.Empty;

    public int? TargetRoomId { get; private set; }

    public string? TargetRoomCode { get; private set; }

    /// <summary>Dữ liệu đầu vào cục bộ để hoàn tất sau; có thông tin khách nên không trả ra API.</summary>
    public string CommandJson { get; private set; } = string.Empty;

    /// <summary>Các bước đã gửi HotelOps: request, response, kết quả. Không chứa token hay mật khẩu.</summary>
    public string StepsJson { get; private set; } = "[]";

    public string? LastError { get; private set; }

    public DateTime CreatedAt { get; private set; }

    public DateTime UpdatedAt { get; private set; }

    public bool IsUnresolved => Status is HotelOpsOperationStatus.PENDING or HotelOpsOperationStatus.LOCAL_PENDING;

    private HotelOpsOperation()
    {
    }

    public static HotelOpsOperation Create(
        HotelOpsOperationKind kind,
        string? bookingCode,
        Room room,
        Room? target,
        string commandJson,
        string stepsJson,
        DateTime now) => new()
        {
            OperationId = Guid.NewGuid(),
            Kind = kind,
            Status = HotelOpsOperationStatus.PENDING,
            BookingCode = bookingCode,
            BranchCode = room.BranchCode,
            RoomId = room.RoomId,
            RoomCode = room.RoomCode,
            TargetRoomId = target?.RoomId,
            TargetRoomCode = target?.RoomCode,
            CommandJson = commandJson,
            StepsJson = stepsJson,
            CreatedAt = now,
            UpdatedAt = now,
        };

    public bool Involves(int roomId) => RoomId == roomId || TargetRoomId == roomId;

    public void RecordSteps(string stepsJson, DateTime now)
    {
        StepsJson = stepsJson;
        UpdatedAt = now;
    }

    public void ChangeStatus(HotelOpsOperationStatus status, string? error, DateTime now)
    {
        Status = status;
        LastError = error is { Length: > 1000 } ? error[..1000] : error;
        UpdatedAt = now;
    }

    public void LinkBooking(string bookingCode) => BookingCode = bookingCode;
}
