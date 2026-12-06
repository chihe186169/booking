using BookingSimulator.Api.Domain;
using BookingSimulator.Api.Domain.Entities;
using BookingSimulator.Api.Domain.Enums;
using BookingSimulator.Api.Infra.Configuration;
using BookingSimulator.Api.Shared.Errors;
using BookingSimulator.Api.UseCase.Bookings;
using Microsoft.Extensions.Options;

namespace BookingSimulator.Api.Tests.Bookings;

/// <summary>
/// Validator dùng chung, đơn giá cấu hình và Booking mới (REQ-117..REQ-128, NFR-018, NFR-019).
/// Dùng dữ liệu khách giả; không kiểm tra thông báo lỗi chứa giá trị.
/// </summary>
public sealed class BookingInputValidatorTests
{
    private static RawBookingInput Valid(Func<RawBookingInput, RawBookingInput>? change = null)
    {
        var input = new RawBookingInput(
            GuestName: "  Nguyen Van A ",
            GuestPhone: "0901234567",
            GuestEmail: null,
            GuestIdNumber: null,
            BookingChannel: null,
            OtaReference: null,
            AdultCount: 2,
            ChildCount: 0,
            GuestCount: null,
            Note: null,
            ExpectedArrivalTime: null,
            ExpectedDepartureTime: null,
            DepositAmount: null);
        return change is null ? input : change(input);
    }

    private static DomainRuleException Fails(RawBookingInput input, BookingInputMode mode = BookingInputMode.Reservation) =>
        Assert.Throws<DomainRuleException>(() => BookingInputValidator.Validate(input, mode));

    [Fact]
    public void Reservation_defaults_trim_and_keep_leading_zero()
    {
        var info = BookingInputValidator.Validate(Valid(), BookingInputMode.Reservation);

        Assert.Equal("Nguyen Van A", info.GuestName);
        Assert.Equal("0901234567", info.GuestPhone);
        Assert.Equal(BookingChannel.WALK_UP_HOTLINE, info.Channel);
        Assert.Equal(new TimeOnly(14, 0), info.ExpectedArrivalTime);
        Assert.Equal(new TimeOnly(12, 0), info.ExpectedDepartureTime);
        Assert.Equal(2, info.GuestCount);
        Assert.Null(info.GuestIdNumber);
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public void Blank_name_is_rejected_naming_only_the_field(string name)
    {
        var error = Fails(Valid(i => i with { GuestName = name }));

        Assert.Equal(ErrorCodes.ValidationError, error.ErrorCode);
        Assert.Contains("guestName", error.Message);
    }

    [Fact]
    public void Name_over_120_characters_is_rejected_without_echoing_value()
    {
        var name = new string('A', 121);
        var error = Fails(Valid(i => i with { GuestName = name }));

        Assert.Equal(ErrorCodes.ValidationError, error.ErrorCode);
        Assert.DoesNotContain(name, error.Message);
    }

    [Theory]
    [InlineData("+84 (901) 234-567")]
    [InlineData("090.123.4567")]
    [InlineData("1234567")]
    [InlineData("123456789012345")]
    public void Phone_accepts_separators_and_seven_to_fifteen_digits(string phone)
    {
        var info = BookingInputValidator.Validate(Valid(i => i with { GuestPhone = phone }), BookingInputMode.Reservation);

        Assert.Equal(phone, info.GuestPhone);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("  ")]
    [InlineData("123456")]
    [InlineData("1234567890123456")]
    [InlineData("0901234567abc")]
    [InlineData("+84 (901) 234-567 000 000")]
    public void Phone_missing_or_out_of_range_is_rejected(string? phone)
    {
        var error = Fails(Valid(i => i with { GuestPhone = phone }));

        Assert.Equal(ErrorCodes.ValidationError, error.ErrorCode);
        Assert.Contains("guestPhone", error.Message);
        if (!string.IsNullOrWhiteSpace(phone))
        {
            Assert.DoesNotContain(phone.Trim(), error.Message);
        }
    }

    [Theory]
    [InlineData("khach@example.com", true)]
    [InlineData("khach example.com", false)]
    [InlineData("khach@", false)]
    public void Email_is_optional_but_must_look_like_an_email(string email, bool ok)
    {
        if (ok)
        {
            Assert.Equal(email, BookingInputValidator.Validate(Valid(i => i with { GuestEmail = email }), BookingInputMode.Reservation).GuestEmail);
            return;
        }

        var error = Fails(Valid(i => i with { GuestEmail = email }));
        Assert.Contains("guestEmail", error.Message);
        Assert.DoesNotContain(email, error.Message);
    }

    [Fact]
    public void Email_over_254_characters_is_rejected()
    {
        var email = new string('a', 250) + "@x.vn";
        Assert.Equal(ErrorCodes.ValidationError, Fails(Valid(i => i with { GuestEmail = email })).ErrorCode);
    }

    [Theory]
    [InlineData("A1B2C3", true)]
    [InlineData("079123456789", true)]
    [InlineData("12345", false)]
    [InlineData("AB-123456", false)]
    public void Guest_id_is_six_to_thirty_alphanumerics(string id, bool ok)
    {
        if (ok)
        {
            Assert.Equal(id, BookingInputValidator.Validate(Valid(i => i with { GuestIdNumber = id }), BookingInputMode.Reservation).GuestIdNumber);
            return;
        }

        var error = Fails(Valid(i => i with { GuestIdNumber = id }));
        Assert.Contains("guestIdNumber", error.Message);
        Assert.DoesNotContain(id, error.Message);
    }

    [Fact]
    public void Note_over_500_characters_is_rejected()
    {
        var error = Fails(Valid(i => i with { Note = new string('x', 501) }));
        Assert.Contains("note", error.Message);
    }

    [Theory]
    [InlineData("BOOKING_COM")]
    [InlineData("AGODA")]
    public void Ota_reference_is_allowed_for_ota_channels(string channel)
    {
        var info = BookingInputValidator.Validate(
            Valid(i => i with { BookingChannel = channel, OtaReference = " OTA-1 " }), BookingInputMode.Reservation);

        Assert.Equal("OTA-1", info.OtaReference);
    }

    [Theory]
    [InlineData("WALK_UP_HOTLINE")]
    [InlineData("COMPANY")]
    [InlineData("ZALO_FACEBOOK")]
    [InlineData("OTHER")]
    public void Ota_reference_is_rejected_for_other_channels(string channel)
    {
        var error = Fails(Valid(i => i with { BookingChannel = channel, OtaReference = "OTA-1" }));
        Assert.Contains("otaReference", error.Message);
    }

    [Fact]
    public void Ota_reference_over_50_characters_is_rejected()
    {
        var error = Fails(Valid(i => i with { BookingChannel = "AGODA", OtaReference = new string('9', 51) }));
        Assert.Contains("otaReference", error.Message);
    }

    [Theory]
    [InlineData("NOT_A_CHANNEL")]
    [InlineData("DIRECT_WALK_IN")]
    public void Reservation_rejects_unknown_channel_and_direct_walk_in(string channel)
    {
        var error = Fails(Valid(i => i with { BookingChannel = channel }));
        Assert.Contains("bookingChannel", error.Message);
    }

    [Theory]
    [InlineData(0, 0)]
    [InlineData(2, -1)]
    public void Adult_and_child_counts_must_be_in_range(int adults, int children)
    {
        var error = Fails(Valid(i => i with { AdultCount = adults, ChildCount = children }));
        Assert.Equal(ErrorCodes.ValidationError, error.ErrorCode);
    }

    [Fact]
    public void Guest_count_sent_must_equal_adults_plus_children()
    {
        Assert.Equal(
            3,
            BookingInputValidator.Validate(
                Valid(i => i with { AdultCount = 2, ChildCount = 1, GuestCount = 3 }), BookingInputMode.Reservation).GuestCount);

        var error = Fails(Valid(i => i with { AdultCount = 2, ChildCount = 1, GuestCount = 2 }));
        Assert.Contains("guestCount", error.Message);
    }

    [Theory]
    [InlineData("9:00")]
    [InlineData("24:00")]
    [InlineData("12:60")]
    [InlineData("noon")]
    public void Times_must_be_hh_mm(string time)
    {
        Assert.Contains("expectedArrivalTime", Fails(Valid(i => i with { ExpectedArrivalTime = time })).Message);
        Assert.Contains("expectedDepartureTime", Fails(Valid(i => i with { ExpectedDepartureTime = time })).Message);
    }

    [Fact]
    public void Times_are_parsed_when_valid()
    {
        var info = BookingInputValidator.Validate(
            Valid(i => i with { ExpectedArrivalTime = "08:30", ExpectedDepartureTime = "23:59" }), BookingInputMode.Reservation);

        Assert.Equal(new TimeOnly(8, 30), info.ExpectedArrivalTime);
        Assert.Equal(new TimeOnly(23, 59), info.ExpectedDepartureTime);
    }

    [Fact]
    public void Negative_deposit_is_rejected()
    {
        Assert.Contains("depositAmount", Fails(Valid(i => i with { DepositAmount = -1m })).Message);
    }

    [Fact]
    public void WalkIn_requires_guest_id_with_dedicated_code()
    {
        var error = Fails(Valid(), BookingInputMode.WalkIn);

        Assert.Equal(ErrorCodes.GuestIdRequired, error.ErrorCode);
    }

    [Fact]
    public void WalkIn_uses_direct_channel_and_has_no_arrival_time()
    {
        var info = BookingInputValidator.Validate(
            Valid(i => i with { GuestIdNumber = "A1B2C3D4" }), BookingInputMode.WalkIn);

        Assert.Equal(BookingChannel.DIRECT_WALK_IN, info.Channel);
        Assert.Null(info.ExpectedArrivalTime);
        Assert.Equal(new TimeOnly(12, 0), info.ExpectedDepartureTime);
    }

    [Fact]
    public void WalkIn_rejects_other_channel_ota_and_arrival_time()
    {
        var withId = Valid(i => i with { GuestIdNumber = "A1B2C3D4" });

        Assert.Contains("bookingChannel", Fails(withId with { BookingChannel = "AGODA" }, BookingInputMode.WalkIn).Message);
        Assert.Contains("otaReference", Fails(withId with { OtaReference = "X1" }, BookingInputMode.WalkIn).Message);
        Assert.Contains("expectedArrivalTime", Fails(withId with { ExpectedArrivalTime = "14:00" }, BookingInputMode.WalkIn).Message);
    }

    [Fact]
    public void Check_in_supplement_validators_apply_the_same_rules()
    {
        Assert.Equal("A1B2C3", BookingInputValidator.ValidateGuestId(" A1B2C3 "));
        Assert.Equal("0901234567", BookingInputValidator.ValidatePhone("0901234567"));
        Assert.Contains("guestIdNumber", Assert.Throws<DomainRuleException>(() => BookingInputValidator.ValidateGuestId("12")).Message);
        Assert.Contains("guestPhone", Assert.Throws<DomainRuleException>(() => BookingInputValidator.ValidatePhone("12")).Message);
    }

    [Fact]
    public void Rate_provider_reads_configured_rates_as_decimal()
    {
        var provider = new RoomRateProvider(Options.Create(new RoomRateOptions
        {
            Rates = new Dictionary<string, decimal> { ["STD"] = 500000m, ["SUP"] = 750000m, ["DLX"] = 1000000m },
        }));

        Assert.Equal(750000m, provider.GetNightlyRate("SUP"));
        Assert.Equal(1000000m, provider.GetNightlyRate("dlx"));
    }

    [Fact]
    public void Rate_provider_throws_rate_not_configured_for_unknown_type()
    {
        var provider = new RoomRateProvider(Options.Create(new RoomRateOptions()));

        var error = Assert.Throws<DomainRuleException>(() => provider.GetNightlyRate("PRES"));
        Assert.Equal(ErrorCodes.RoomRateNotConfigured, error.ErrorCode);
    }

    [Fact]
    public void Booking_create_defaults_legacy_style_counts_and_empty_information()
    {
        var now = new DateTime(2026, 6, 15, 3, 0, 0, DateTimeKind.Utc);
        var booking = Booking.Create(
            "BK-1", 1, "Khach", 2, new DateOnly(2026, 6, 15), new DateOnly(2026, 6, 16), BookingSource.RESERVATION, null, now);

        Assert.Equal(2, booking.AdultCount);
        Assert.Equal(0, booking.ChildCount);
        Assert.Null(booking.GuestPhone);
        Assert.Null(booking.ActualCheckInAt);
        Assert.Null(booking.NightlyRate);
    }

    [Fact]
    public void Booking_check_in_records_actual_time_and_supplements_only_when_empty()
    {
        var now = new DateTime(2026, 6, 15, 3, 0, 0, DateTimeKind.Utc);
        var booking = Booking.Create(
            "BK-1", 1, "Khach", 2, new DateOnly(2026, 6, 15), new DateOnly(2026, 6, 16), BookingSource.RESERVATION, null, now);

        booking.RecordGuestId("A1B2C3D4");
        booking.RecordGuestId("ZZZZZZZZ");
        booking.RecordGuestPhone("0901234567");
        booking.RecordGuestPhone("0999999999");
        booking.CheckIn(now.AddHours(1));

        Assert.Equal("A1B2C3D4", booking.GuestIdNumber);
        Assert.Equal("0901234567", booking.GuestPhone);
        Assert.Equal(now.AddHours(1), booking.ActualCheckInAt);
    }

    [Fact]
    public void Booking_apply_information_stores_all_new_fields()
    {
        var now = new DateTime(2026, 6, 15, 3, 0, 0, DateTimeKind.Utc);
        var info = BookingInputValidator.Validate(
            Valid(i => i with { BookingChannel = "AGODA", OtaReference = "AG-9", DepositAmount = 100000m, AdultCount = 2, ChildCount = 1, GuestEmail = "a@b.vn", GuestIdNumber = "A1B2C3" }),
            BookingInputMode.Reservation);
        var booking = Booking.Create(
            "BK-1", 1, info.GuestName, info.GuestCount, new DateOnly(2026, 6, 15), new DateOnly(2026, 6, 17), BookingSource.RESERVATION, null, now);

        booking.ApplyInformation(info.ToBookingInformation(nightlyRate: 500000m, expectedTotal: 1000000m));

        Assert.Equal(3, booking.AdultCount + booking.ChildCount);
        Assert.Equal(BookingChannel.AGODA, booking.BookingChannel);
        Assert.Equal("AG-9", booking.OtaReference);
        Assert.Equal(500000m, booking.NightlyRate);
        Assert.Equal(1000000m, booking.ExpectedTotal);
        Assert.Equal(100000m, booking.DepositAmount);
        Assert.Equal(new TimeOnly(14, 0), booking.ExpectedArrivalTime);
    }
}
