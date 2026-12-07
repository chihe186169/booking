using BookingSimulator.Api.Domain.Entities;
using BookingSimulator.Api.UseCase.Bookings;
using BookingSimulator.Api.UseCase.Ports;

namespace BookingSimulator.Api.UseCase.Integration;

/// <summary>Một lệnh gửi HotelOps trong một thao tác; khóa thao tác cố định qua các lần gửi lại.</summary>
public sealed record HotelOpsStep
{
    public required string Action { get; init; }

    public required long RoomId { get; init; }

    public long? TargetRoomId { get; init; }

    public string? Reason { get; init; }

    public required Guid OperationKey { get; init; }

    /// <summary>Lệnh hủy giữ phòng bù lại bước giữ đã thành công khi bước sau bị từ chối.</summary>
    public bool IsCompensation { get; init; }

    public string? RowVersion { get; set; }

    public string? TargetRowVersion { get; set; }

    /// <summary>
    /// <c>turnoverNo</c> của phòng khách vào ở qua lệnh nhận phòng hoặc chuyển phòng. HotelOps tăng số này mỗi
    /// khi khách rời phòng, nên số khác đi nghĩa là phòng không còn giữ lượt lưu trú đó.
    /// </summary>
    public int? StayTurnoverNo { get; set; }

    public DateTime? SentAt { get; set; }

    public HotelOpsOutcome? Outcome { get; set; }

    public string? ErrorCode { get; set; }

    public string? Response { get; set; }

    public bool Accepted() => Outcome is HotelOpsOutcome.SUCCESS or HotelOpsOutcome.ALREADY_APPLIED;

    /// <summary>Đã gửi nhưng chưa biết HotelOps có xử lý hay không.</summary>
    public bool MaybeApplied() => SentAt is not null && Outcome is null or HotelOpsOutcome.UNKNOWN;
}

/// <summary>Đầu vào cục bộ của một thao tác, lưu lại để hoàn tất sau khi gián đoạn.</summary>
public sealed record StoredCommand(
    HotelOpsOperationKind Kind,
    string? BookingCode = null,
    CreateReservationCommand? Reservation = null,
    WalkInCommand? WalkIn = null,
    CheckInSupplement? CheckIn = null,
    string? TargetRoomCode = null,
    string? Reason = null);
