using BookingSimulator.Api.Domain.Enums;

namespace BookingSimulator.Api.Domain.Entities;

/// <summary>Thông tin khách, kênh, giờ và tiền mô phỏng lưu trên booking mới.</summary>
public sealed record BookingInformation(
    string GuestPhone,
    string? GuestEmail,
    string? GuestIdNumber,
    BookingChannel BookingChannel,
    string? OtaReference,
    int AdultCount,
    int ChildCount,
    TimeOnly? ExpectedArrivalTime,
    TimeOnly ExpectedDepartureTime,
    decimal NightlyRate,
    decimal ExpectedTotal,
    decimal? DepositAmount);

/// <summary>
/// Booking giữ trạng thái vòng đời RESERVED → IN_HOUSE → CHECKED_OUT, hoặc CANCELLED.
/// </summary>
public sealed class Booking
{
    public int BookingId { get; private set; }

    public string BookingCode { get; private set; } = string.Empty;

    public int RoomId { get; private set; }

    public string GuestName { get; private set; } = string.Empty;

    public int GuestCount { get; private set; }

    public DateOnly CheckInDate { get; private set; }

    public DateOnly CheckOutDate { get; private set; }

    public BookingStatus Status { get; private set; }

    public BookingSource Source { get; private set; }

    public string? Note { get; private set; }

    public string? GuestPhone { get; private set; }

    public string? GuestEmail { get; private set; }

    public string? GuestIdNumber { get; private set; }

    public BookingChannel? BookingChannel { get; private set; }

    public string? OtaReference { get; private set; }

    public int AdultCount { get; private set; }

    public int ChildCount { get; private set; }

    public TimeOnly? ExpectedArrivalTime { get; private set; }

    public TimeOnly? ExpectedDepartureTime { get; private set; }

    public decimal? NightlyRate { get; private set; }

    public decimal? ExpectedTotal { get; private set; }

    public decimal? DepositAmount { get; private set; }

    public DateTime? ActualCheckInAt { get; private set; }

    public DateTime CreatedAt { get; private set; }

    public DateTime UpdatedAt { get; private set; }

    private Booking()
    {
    }

    public static Booking Create(
        string bookingCode,
        int roomId,
        string guestName,
        int guestCount,
        DateOnly checkInDate,
        DateOnly checkOutDate,
        BookingSource source,
        string? note,
        DateTime now)
    {
        return new Booking
        {
            BookingCode = bookingCode,
            RoomId = roomId,
            GuestName = guestName,
            GuestCount = guestCount,
            CheckInDate = checkInDate,
            CheckOutDate = checkOutDate,
            Status = BookingStatus.RESERVED,
            Source = source,
            Note = note,
            AdultCount = guestCount,
            ChildCount = 0,
            CreatedAt = now,
            UpdatedAt = now,
        };
    }

    /// <summary>Booking đang giữ phòng theo ngày — dùng cho kiểm tra chồng lấn.</summary>
    public bool IsActive => Status is BookingStatus.RESERVED or BookingStatus.IN_HOUSE;

    /// <summary>@ears .sdd/features/booking-simulator/SPEC.md#REQ-117</summary>
    public void ApplyInformation(BookingInformation information)
    {
        GuestPhone = information.GuestPhone;
        GuestEmail = information.GuestEmail;
        GuestIdNumber = information.GuestIdNumber;
        BookingChannel = information.BookingChannel;
        OtaReference = information.OtaReference;
        AdultCount = information.AdultCount;
        ChildCount = information.ChildCount;
        GuestCount = information.AdultCount + information.ChildCount;
        ExpectedArrivalTime = information.ExpectedArrivalTime;
        ExpectedDepartureTime = information.ExpectedDepartureTime;
        NightlyRate = information.NightlyRate;
        ExpectedTotal = information.ExpectedTotal;
        DepositAmount = information.DepositAmount;
    }

    /// <summary>@ears .sdd/features/booking-simulator/SPEC.md#REQ-131</summary>
    public void RecordGuestId(string guestIdNumber)
    {
        GuestIdNumber ??= guestIdNumber;
    }

    /// <summary>@ears .sdd/features/booking-simulator/SPEC.md#REQ-131</summary>
    public void RecordGuestPhone(string guestPhone)
    {
        GuestPhone ??= guestPhone;
    }

    /// <summary>@ears .sdd/features/booking-simulator/SPEC.md#REQ-129</summary>
    public void CheckIn(DateTime now)
    {
        Status = BookingStatus.IN_HOUSE;
        ActualCheckInAt = now;
        UpdatedAt = now;
    }

    public void CheckOut(DateTime now)
    {
        Status = BookingStatus.CHECKED_OUT;
        UpdatedAt = now;
    }

    public void Cancel(DateTime now)
    {
        Status = BookingStatus.CANCELLED;
        UpdatedAt = now;
    }

    public void MoveTo(int roomId, DateTime now)
    {
        RoomId = roomId;
        UpdatedAt = now;
    }
}
