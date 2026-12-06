using System.Globalization;
using System.Text.RegularExpressions;
using BookingSimulator.Api.Domain;
using BookingSimulator.Api.Domain.Entities;
using BookingSimulator.Api.Domain.Enums;
using BookingSimulator.Api.Shared.Errors;

namespace BookingSimulator.Api.UseCase.Bookings;

public enum BookingInputMode
{
    Reservation,
    WalkIn,
}

/// <summary>Dữ liệu thô từ request; chưa cắt khoảng trắng và chưa kiểm tra.</summary>
public sealed record RawBookingInput(
    string? GuestName,
    string? GuestPhone,
    string? GuestEmail,
    string? GuestIdNumber,
    string? BookingChannel,
    string? OtaReference,
    int? AdultCount,
    int? ChildCount,
    int? GuestCount,
    string? Note,
    string? ExpectedArrivalTime,
    string? ExpectedDepartureTime,
    decimal? DepositAmount);

/// <summary>
/// Các trường thông tin khách/đặt phòng do client gửi kèm lệnh tạo booking. Không có đơn giá, tổng tiền hay số đêm:
/// backend tự tính (REQ-125).
/// </summary>
public sealed record BookingExtras(
    string? GuestPhone = null,
    string? GuestEmail = null,
    string? GuestIdNumber = null,
    string? BookingChannel = null,
    string? OtaReference = null,
    int? AdultCount = null,
    int? ChildCount = null,
    string? ExpectedArrivalTime = null,
    string? ExpectedDepartureTime = null,
    decimal? DepositAmount = null,
    string? RoomTypeCode = null)
{
    public RawBookingInput ToRaw(string? guestName, int? guestCount, string? note) => new(
        guestName,
        GuestPhone,
        GuestEmail,
        GuestIdNumber,
        BookingChannel,
        OtaReference,
        AdultCount,
        ChildCount,
        guestCount,
        note,
        ExpectedArrivalTime,
        ExpectedDepartureTime,
        DepositAmount);
}

/// <summary>Giấy tờ/điện thoại bổ sung khi nhận phòng (REQ-131).</summary>
public sealed record CheckInSupplement(string? GuestIdNumber = null, string? GuestPhone = null);

/// <summary>Thông tin khách và đặt phòng đã chuẩn hóa, an toàn để lưu.</summary>
public sealed record BookingGuestInfo(
    string GuestName,
    string GuestPhone,
    string? GuestEmail,
    string? GuestIdNumber,
    BookingChannel Channel,
    string? OtaReference,
    int AdultCount,
    int ChildCount,
    string? Note,
    TimeOnly? ExpectedArrivalTime,
    TimeOnly ExpectedDepartureTime,
    decimal? DepositAmount)
{
    public int GuestCount => AdultCount + ChildCount;

    public BookingInformation ToBookingInformation(decimal nightlyRate, decimal expectedTotal) => new(
        GuestPhone,
        GuestEmail,
        GuestIdNumber,
        Channel,
        OtaReference,
        AdultCount,
        ChildCount,
        ExpectedArrivalTime,
        ExpectedDepartureTime,
        nightlyRate,
        expectedTotal,
        DepositAmount);
}

/// <summary>
/// Kiểm tra dùng chung cho reservation, walk-in và bổ sung khi nhận phòng. Thông báo lỗi chỉ nêu tên trường
/// và quy tắc, không bao giờ chứa giá trị khách nhập (NFR-018).
/// </summary>
public static partial class BookingInputValidator
{
    public const int MaxNameLength = 120;
    public const int MaxEmailLength = 254;
    public const int MaxNoteLength = 500;
    public const int MaxOtaLength = 50;
    public const int MaxPhoneLength = 20;

    private static readonly TimeOnly DefaultArrival = new(14, 0);
    private static readonly TimeOnly DefaultDeparture = new(12, 0);

    [GeneratedRegex(@"^[0-9+\-.() ]+$")]
    private static partial Regex PhoneChars();

    [GeneratedRegex(@"^[^@\s]+@[^@\s]+\.[^@\s]+$")]
    private static partial Regex EmailShape();

    [GeneratedRegex(@"^[A-Za-z0-9]{6,30}$")]
    private static partial Regex IdShape();

    [GeneratedRegex(@"^([01]\d|2[0-3]):[0-5]\d$")]
    private static partial Regex TimeShape();

    /// <summary>@ears .sdd/features/booking-simulator/SPEC.md#REQ-117</summary>
    /// <summary>@ears .sdd/features/booking-simulator/SPEC.md#REQ-118</summary>
    /// <summary>@ears .sdd/features/booking-simulator/SPEC.md#REQ-119</summary>
    /// <summary>@ears .sdd/features/booking-simulator/SPEC.md#REQ-120</summary>
    /// <summary>@ears .sdd/features/booking-simulator/SPEC.md#REQ-121</summary>
    /// <summary>@ears .sdd/features/booking-simulator/SPEC.md#REQ-122</summary>
    /// <summary>@ears .sdd/features/booking-simulator/SPEC.md#REQ-123</summary>
    /// <summary>@ears .sdd/features/booking-simulator/SPEC.md#REQ-124</summary>
    /// <summary>@ears .sdd/features/booking-simulator/SPEC.md#REQ-131</summary>
    /// <summary>@ears .sdd/features/booking-simulator/SPEC.md#REQ-130</summary>
    public static BookingGuestInfo Validate(RawBookingInput input, BookingInputMode mode)
    {
        var name = Trim(input.GuestName);
        if (name is null || name.Length > MaxNameLength)
        {
            throw Invalid("guestName", "bắt buộc, 1..120 ký tự");
        }

        var phone = ValidatePhone(input.GuestPhone);

        var email = Trim(input.GuestEmail);
        if (email is not null && (email.Length > MaxEmailLength || !EmailShape().IsMatch(email)))
        {
            throw Invalid("guestEmail", "tối đa 254 ký tự, đúng định dạng email");
        }

        var id = Trim(input.GuestIdNumber);
        if (id is null && mode == BookingInputMode.WalkIn)
        {
            throw new DomainRuleException(ErrorCodes.GuestIdRequired, "Walk-in bắt buộc nhập số CCCD hoặc hộ chiếu.");
        }

        id = id is null ? null : ValidateGuestId(id);

        var channel = ResolveChannel(input.BookingChannel, mode);
        var ota = Trim(input.OtaReference);
        if (ota is not null
            && (ota.Length > MaxOtaLength || channel is not (BookingChannel.BOOKING_COM or BookingChannel.AGODA)))
        {
            throw Invalid("otaReference", "chỉ cho kênh Booking.com/Agoda, tối đa 50 ký tự");
        }

        var adults = input.AdultCount ?? 0;
        var children = input.ChildCount ?? 0;
        if (adults < 1 || children < 0)
        {
            throw Invalid("adultCount", "số người lớn ≥ 1 và số trẻ em ≥ 0");
        }

        if (input.GuestCount is { } sent && sent != adults + children)
        {
            throw Invalid("guestCount", "phải bằng adultCount + childCount");
        }

        var note = Trim(input.Note);
        if (note is not null && note.Length > MaxNoteLength)
        {
            throw Invalid("note", "tối đa 500 ký tự");
        }

        TimeOnly? arrival = null;
        if (mode == BookingInputMode.WalkIn)
        {
            if (!string.IsNullOrWhiteSpace(input.ExpectedArrivalTime))
            {
                throw Invalid("expectedArrivalTime", "walk-in không có giờ đến dự kiến");
            }
        }
        else
        {
            arrival = ParseTime(input.ExpectedArrivalTime, "expectedArrivalTime") ?? DefaultArrival;
        }

        var departure = ParseTime(input.ExpectedDepartureTime, "expectedDepartureTime") ?? DefaultDeparture;

        if (input.DepositAmount is < 0)
        {
            throw Invalid("depositAmount", "không âm");
        }

        return new BookingGuestInfo(
            name, phone, email, id, channel, ota, adults, children, note, arrival, departure, input.DepositAmount);
    }

    /// <summary>@ears .sdd/features/booking-simulator/SPEC.md#REQ-127</summary>
    /// <summary>@ears .sdd/features/booking-simulator/SPEC.md#REQ-128</summary>
    public static void ValidateDeposit(decimal? deposit, decimal expectedTotal)
    {
        if (deposit is { } value && (value < 0 || value > expectedTotal))
        {
            throw Invalid("depositAmount", "trong khoảng 0..tổng dự kiến");
        }
    }

    /// <summary>@ears .sdd/features/booking-simulator/SPEC.md#REQ-117</summary>
    public static string ValidatePhone(string? raw)
    {
        var phone = Trim(raw);
        var digits = phone?.Count(char.IsAsciiDigit) ?? 0;
        if (phone is null
            || phone.Length > MaxPhoneLength
            || !PhoneChars().IsMatch(phone)
            || digits is < 7 or > 15)
        {
            throw Invalid("guestPhone", "bắt buộc, 7..15 chữ số, tối đa 20 ký tự");
        }

        return phone;
    }

    /// <summary>@ears .sdd/features/booking-simulator/SPEC.md#REQ-117</summary>
    public static string ValidateGuestId(string? raw)
    {
        var id = Trim(raw);
        if (id is null || !IdShape().IsMatch(id))
        {
            throw Invalid("guestIdNumber", "6..30 ký tự chữ và số");
        }

        return id;
    }

    private static BookingChannel ResolveChannel(string? raw, BookingInputMode mode)
    {
        var text = Trim(raw);
        if (mode == BookingInputMode.WalkIn)
        {
            if (text is not null && text != nameof(BookingChannel.DIRECT_WALK_IN))
            {
                throw Invalid("bookingChannel", "walk-in luôn là DIRECT_WALK_IN");
            }

            return BookingChannel.DIRECT_WALK_IN;
        }

        if (text is null)
        {
            return BookingChannel.WALK_UP_HOTLINE;
        }

        if (!Enum.TryParse<BookingChannel>(text, ignoreCase: false, out var channel)
            || !Enum.IsDefined(channel)
            || channel == BookingChannel.DIRECT_WALK_IN
            || int.TryParse(text, NumberStyles.Integer, CultureInfo.InvariantCulture, out _))
        {
            throw Invalid("bookingChannel", "giá trị không thuộc danh sách cho phép");
        }

        return channel;
    }

    private static TimeOnly? ParseTime(string? raw, string field)
    {
        var text = Trim(raw);
        if (text is null)
        {
            return null;
        }

        if (!TimeShape().IsMatch(text))
        {
            throw Invalid(field, "định dạng HH:mm 00:00..23:59");
        }

        return TimeOnly.ParseExact(text, "HH:mm", CultureInfo.InvariantCulture);
    }

    private static string? Trim(string? value) =>
        string.IsNullOrWhiteSpace(value) ? null : value.Trim();

    private static DomainRuleException Invalid(string field, string rule) =>
        new(ErrorCodes.ValidationError, $"Trường {field} không hợp lệ: {rule}.");
}