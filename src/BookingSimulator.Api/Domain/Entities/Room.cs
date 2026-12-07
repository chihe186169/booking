using BookingSimulator.Api.Domain.Enums;

namespace BookingSimulator.Api.Domain.Entities;

/// <summary>
/// Phòng vật lý của một chi nhánh. Trạng thái vận hành do Simulator hoặc HotelOps cập nhật;
/// mỗi bên giữ số bàn giao (turnover) riêng để phát hiện phản hồi cũ.
/// </summary>
public sealed class Room
{
    public int RoomId { get; private set; }

    public string RoomCode { get; private set; } = string.Empty;

    public string BranchCode { get; private set; } = string.Empty;

    public int Floor { get; private set; }

    public string RoomTypeCode { get; private set; } = string.Empty;

    public int Capacity { get; private set; }

    public RoomStatus Status { get; private set; }

    public bool IsBlocked { get; private set; }

    public int? CurrentBookingId { get; private set; }

    public int TurnoverNo { get; private set; }

    public StatusSource LastStatusSource { get; private set; }

    public DateTime? LastStatusAt { get; private set; }

    public byte[] RowVersion { get; private set; } = [];

    /// <summary>ID phòng bên HotelOps; null nghĩa là phòng của riêng Simulator (chế độ Standalone).</summary>
    public long? HotelOpsRoomId { get; private set; }

    public long? HotelOpsBranchId { get; private set; }

    public string? BranchName { get; private set; }

    public string? FloorName { get; private set; }

    public string? RoomTypeName { get; private set; }

    public string? CleaningStatus { get; private set; }

    public bool IsFromHotelOps => HotelOpsRoomId is not null;

    private Room()
    {
    }

    public static Room CreateFromHotelOps(HotelOpsRoomState state, DateTime now)
    {
        var room = new Room
        {
            HotelOpsRoomId = state.HotelOpsRoomId,
            LastStatusSource = StatusSource.HOTELOPS,
            LastStatusAt = now,
        };
        room.ApplyHotelOpsState(state, now);
        return room;
    }

    /// <summary>
    /// Ghi đè danh mục và trạng thái phòng theo HotelOps. Không đổi trạng thái booking; phòng không còn
    /// RESERVED/OCCUPIED thì gỡ liên kết giữ phòng.
    /// </summary>
    /// <remarks>@ears .sdd/features/booking-simulator/SPEC.md#REQ-185</remarks>
    public void ApplyHotelOpsState(HotelOpsRoomState state, DateTime now)
    {
        var changed = Status != state.Status
            || IsBlocked != state.IsBlocked
            || TurnoverNo != state.TurnoverNo
            || CleaningStatus != state.CleaningStatus;

        HotelOpsBranchId = state.HotelOpsBranchId;
        BranchCode = state.BranchCode;
        BranchName = state.BranchName;
        RoomCode = state.RoomCode;
        Floor = state.Floor;
        FloorName = state.FloorName;
        RoomTypeCode = state.RoomTypeCode;
        RoomTypeName = state.RoomTypeName;
        Capacity = state.Capacity;
        Status = state.Status;
        IsBlocked = state.IsBlocked;
        TurnoverNo = state.TurnoverNo;
        CleaningStatus = state.CleaningStatus;

        if (state.Status is not (RoomStatus.RESERVED or RoomStatus.OCCUPIED))
        {
            CurrentBookingId = null;
        }

        if (changed)
        {
            LastStatusSource = StatusSource.HOTELOPS;
            LastStatusAt = now;
        }
    }

    public static Room Create(
        string roomCode,
        string branchCode,
        int floor,
        string roomTypeCode,
        int capacity,
        RoomStatus status,
        bool isBlocked)
    {
        return new Room
        {
            RoomCode = roomCode,
            BranchCode = branchCode,
            Floor = floor,
            RoomTypeCode = roomTypeCode,
            Capacity = capacity,
            Status = status,
            IsBlocked = isBlocked,
            TurnoverNo = 1,
            LastStatusSource = StatusSource.SEED,
        };
    }

    public bool CanHost(int guestCount) => guestCount <= Capacity;

    public bool IsSellable => !IsBlocked && Status != RoomStatus.OUT_OF_SERVICE;

    /// <summary>Phòng giữ được cho reservation hôm nay: READY, không block, chưa có booking giữ/ở.</summary>
    public bool CanBeHeld => Status == RoomStatus.READY && !IsBlocked && CurrentBookingId is null;

    /// <summary>Reservation hôm nay giữ phòng: ghi booking giữ phòng vào <see cref="CurrentBookingId"/>.</summary>
    public void Reserve(int bookingId, DateTime now)
    {
        Status = RoomStatus.RESERVED;
        CurrentBookingId = bookingId;
        LastStatusSource = StatusSource.SIMULATOR;
        LastStatusAt = now;
    }

    public void Occupy(int bookingId, DateTime now)
    {
        Status = RoomStatus.OCCUPIED;
        CurrentBookingId = bookingId;
        LastStatusSource = StatusSource.SIMULATOR;
        LastStatusAt = now;
    }

    /// <summary>Trả phòng: phòng chuyển DIRTY và turnover tăng để vô hiệu phản hồi cũ.</summary>
    public int ReleaseDirty(DateTime now)
    {
        Status = RoomStatus.DIRTY;
        CurrentBookingId = null;
        TurnoverNo += 1;
        LastStatusSource = StatusSource.SIMULATOR;
        LastStatusAt = now;
        return TurnoverNo;
    }

    public bool IsHeldBy(int bookingId) => Status == RoomStatus.RESERVED && CurrentBookingId == bookingId;

    /// <summary>
    /// Hủy reservation: chỉ khi đúng booking đang giữ phòng (RESERVED) mới gỡ liên kết và về READY,
    /// kể cả khi phòng bị block (giữ nguyên cờ block và turnover). Không ghi đè trạng thái khác.
    /// Trả về true nếu đã giải phóng.
    /// </summary>
    /// <remarks>@ears .sdd/features/booking-simulator/SPEC.md#REQ-042</remarks>
    public bool ReleaseReservation(int bookingId, DateTime now)
    {
        if (!IsHeldBy(bookingId))
        {
            return false;
        }

        Status = RoomStatus.READY;
        CurrentBookingId = null;
        LastStatusSource = StatusSource.SIMULATOR;
        LastStatusAt = now;
        return true;
    }

    /// <summary>
    /// Phòng nguồn sau chuyển phòng: sang trạng thái của nhánh <c>sourceRoomCondition</c>, bỏ liên kết
    /// booking, turnover tăng đúng 1. Trả về turnover mới.
    /// </summary>
    /// <remarks>@ears .sdd/features/booking-simulator/SPEC.md#REQ-035</remarks>
    public int ReleaseAfterMove(RoomStatus status, DateTime now)
    {
        Status = status;
        CurrentBookingId = null;
        TurnoverNo += 1;
        LastStatusSource = StatusSource.SIMULATOR;
        LastStatusAt = now;
        return TurnoverNo;
    }

    /// <summary>
    /// Áp trạng thái mô phỏng; rời RESERVED (sang MAINTENANCE) thì xóa liên kết giữ phòng,
    /// booking vẫn RESERVED. Không đổi cờ block.
    /// </summary>
    /// <remarks>@ears .sdd/features/booking-simulator/SPEC.md#REQ-111</remarks>
    public void ApplySimulatedStatus(RoomStatus status, DateTime now)
    {
        if (Status == RoomStatus.RESERVED && status != RoomStatus.RESERVED)
        {
            CurrentBookingId = null;
        }

        Status = status;
        LastStatusSource = StatusSource.SIMULATED;
        LastStatusAt = now;
    }

    public void DetachBooking() => CurrentBookingId = null;

    /// <summary>Reset Simulation: đưa phòng về đúng giá trị seed và bỏ liên kết booking.</summary>
    public void ResetFrom(Room seed)
    {
        Floor = seed.Floor;
        RoomTypeCode = seed.RoomTypeCode;
        Capacity = seed.Capacity;
        Status = seed.Status;
        IsBlocked = seed.IsBlocked;
        CurrentBookingId = null;
        TurnoverNo = seed.TurnoverNo;
        LastStatusSource = StatusSource.SEED;
        LastStatusAt = null;
    }

    /// <summary>Áp trạng thái do HotelOps gửi; caller đã kiểm tra SALE/STALE trước khi gọi.</summary>
    public void ApplyHotelOpsStatus(RoomStatus status, int turnoverNo, bool blocked, DateTime now)
    {
        Status = status;
        IsBlocked = blocked;
        TurnoverNo = turnoverNo;
        LastStatusSource = StatusSource.HOTELOPS;
        LastStatusAt = now;
    }
}
