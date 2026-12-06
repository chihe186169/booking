using System.Text.Json;
using BookingSimulator.Api.Domain;
using BookingSimulator.Api.Domain.Enums;
using BookingSimulator.Api.Shared.Errors;
using BookingSimulator.Api.Tests.Fakes;
using BookingSimulator.Api.UseCase.Bookings;

namespace BookingSimulator.Api.Tests.Bookings;

public class ReservationAndWalkInTests
{
    [Fact]
    public async Task Reservation_for_today_holds_room_and_records_pending_outbound_event()
    {
        var world = new TestWorld();
        world.AddRoom("101");

        var result = await world.ReserveAsync("101", guests: 2);

        Assert.Matches(@"^BK-2026-[0-9A-F]{6}$", result.BookingCode);
        Assert.Equal(BookingStatus.RESERVED, result.Status);
        Assert.Equal(BookingSource.RESERVATION, result.Source);
        Assert.Equal(RoomStatus.RESERVED, result.RoomStatus);
        Assert.Equal(DeliveryStatus.PENDING, result.OutboundStatus);

        var evt = Assert.Single(world.Events.Events);
        Assert.Equal(BookingEventType.RESERVATION, evt.EventType);
        Assert.Equal(EventDirection.OUTBOUND, evt.Direction);
        Assert.Equal(result.OutboundEventId, evt.EventId);
    }

    [Fact]
    public async Task Future_reservation_does_not_change_room_status()
    {
        var world = new TestWorld();
        world.AddRoom("101");

        var result = await world.ReserveAsync("101", checkInOffset: 5);

        Assert.Equal(RoomStatus.READY, result.RoomStatus);
        Assert.Equal(RoomStatus.READY, world.RoomOf("101").Status);
    }

    [Fact]
    public async Task Reservation_payload_follows_integration_contract()
    {
        var world = new TestWorld();
        world.AddRoom("101");

        var result = await world.ReserveAsync("101");

        using var payload = JsonDocument.Parse(world.Events.Events.Single().Payload);
        var root = payload.RootElement;
        Assert.Equal("1.1", root.GetProperty("schemaVersion").GetString());
        Assert.Equal(JsonValueKind.Null, root.GetProperty("sourceRoomCondition").ValueKind);
        Assert.Equal(JsonValueKind.Null, root.GetProperty("reason").ValueKind);
        Assert.Equal(result.OutboundEventId, root.GetProperty("eventId").GetString());
        Assert.Equal("RESERVATION", root.GetProperty("eventType").GetString());
        Assert.Equal("HCM", root.GetProperty("branchCode").GetString());
        Assert.Equal(result.BookingCode, root.GetProperty("bookingCode").GetString());
        Assert.Equal("101", root.GetProperty("roomCode").GetString());
        Assert.Equal("RESERVED", root.GetProperty("roomStatus").GetString());
        Assert.Equal(1, root.GetProperty("turnoverNo").GetInt32());
    }

    [Theory]
    [InlineData(0, 0, ErrorCodes.InvalidDateRange)]
    [InlineData(0, -1, ErrorCodes.InvalidDateRange)]
    [InlineData(-1, 2, ErrorCodes.InvalidDateRange)]
    public async Task Reservation_rejects_invalid_date_range(int inOffset, int nights, string expected)
    {
        var world = new TestWorld();
        world.AddRoom("101");

        var code = await TestWorld.ErrorCodeOf(() => world.ReserveAsync("101", inOffset, nights));

        Assert.Equal(expected, code);
        Assert.Empty(world.Bookings.Bookings);
        Assert.Empty(world.Events.Events);
    }

    [Fact]
    public async Task Reservation_rejects_guest_count_over_capacity_or_below_one()
    {
        var world = new TestWorld();
        world.AddRoom("101", capacity: 2);

        Assert.Equal(ErrorCodes.GuestCountExceedsCapacity,
            await TestWorld.ErrorCodeOf(() => world.ReserveAsync("101", guests: 3)));
        Assert.Equal(ErrorCodes.ValidationError,
            await TestWorld.ErrorCodeOf(() => world.ReserveAsync("101", guests: 0)));
        Assert.Empty(world.Bookings.Bookings);
    }

    [Fact]
    public async Task Reservation_rejects_unknown_or_blocked_room()
    {
        var world = new TestWorld();
        world.AddRoom("101", blocked: true);
        world.AddRoom("102", RoomStatus.OUT_OF_SERVICE);

        Assert.Equal(ErrorCodes.RoomNotFound, await TestWorld.ErrorCodeOf(() => world.ReserveAsync("999")));
        Assert.Equal(ErrorCodes.RoomBlocked, await TestWorld.ErrorCodeOf(() => world.ReserveAsync("101")));
        Assert.Equal(ErrorCodes.RoomBlocked, await TestWorld.ErrorCodeOf(() => world.ReserveAsync("102")));
    }

    [Fact]
    public async Task Overlapping_reservation_is_rejected_but_back_to_back_is_allowed()
    {
        var world = new TestWorld();
        world.AddRoom("101");
        await world.ReserveAsync("101", checkInOffset: 2, nights: 3); // ngày 17 → 20

        Assert.Equal(ErrorCodes.BookingOverlap,
            await TestWorld.ErrorCodeOf(() => world.ReserveAsync("101", checkInOffset: 4, nights: 2)));
        Assert.Equal(ErrorCodes.BookingOverlap,
            await TestWorld.ErrorCodeOf(() => world.ReserveAsync("101", checkInOffset: 1, nights: 2)));

        // Trả phòng cùng ngày nhận phòng không tính là chồng lấn.
        await world.ReserveAsync("101", checkInOffset: 5, nights: 1);
        await world.ReserveAsync("101", checkInOffset: 0, nights: 2);
        Assert.Equal(3, world.Bookings.Bookings.Count);
    }

    [Fact]
    public async Task Cancelled_booking_frees_its_date_range()
    {
        var world = new TestWorld();
        world.AddRoom("101");
        var first = await world.ReserveAsync("101", checkInOffset: 2);
        await world.Cancel.ExecuteAsync(first.BookingCode);

        var second = await world.ReserveAsync("101", checkInOffset: 2);

        Assert.Equal(BookingStatus.RESERVED, second.Status);
    }

    [Fact]
    public async Task Walk_in_creates_in_house_booking_and_occupies_ready_room()
    {
        var world = new TestWorld();
        world.AddRoom("101");

        var result = await world.WalkIn.ExecuteAsync(
            new WalkInCommand("101", null, "Tran Thi B", null, world.Today.AddDays(1), " ghi chú ", TestWorld.GuestExtras()));

        var booking = world.BookingOf(result.BookingCode);
        Assert.Equal(BookingStatus.IN_HOUSE, result.Status);
        Assert.Equal(BookingSource.WALK_IN, booking.Source);
        Assert.Equal(world.Today, booking.CheckInDate);
        Assert.Equal("ghi chú", booking.Note);
        Assert.Equal(RoomStatus.OCCUPIED, world.RoomOf("101").Status);
        Assert.Equal(booking.BookingId, world.RoomOf("101").CurrentBookingId);
        Assert.Equal(BookingEventType.CHECK_IN, Assert.Single(world.Events.Events).EventType);
    }

    [Theory]
    [InlineData(RoomStatus.DIRTY, false, 1, 1, ErrorCodes.RoomNotReady)]
    [InlineData(RoomStatus.READY, true, 1, 1, ErrorCodes.RoomBlocked)]
    [InlineData(RoomStatus.READY, false, 3, 1, ErrorCodes.GuestCountExceedsCapacity)]
    [InlineData(RoomStatus.READY, false, 1, 0, ErrorCodes.InvalidDateRange)]
    public async Task Walk_in_failure_creates_no_booking_and_no_event(
        RoomStatus status, bool blocked, int guests, int nights, string expected)
    {
        var world = new TestWorld();
        world.AddRoom("101", status, capacity: 2, blocked: blocked);

        var code = await TestWorld.ErrorCodeOf(() => world.WalkIn.ExecuteAsync(
            new WalkInCommand("101", null, "Khach", null, world.Today.AddDays(nights), null, TestWorld.GuestExtras(guests))));

        Assert.Equal(expected, code);
        Assert.Empty(world.Bookings.Bookings);
        Assert.Empty(world.Events.Events);
        Assert.Equal(status, world.RoomOf("101").Status);
    }

    [Fact]
    public async Task Walk_in_is_rejected_when_dates_overlap_a_future_reservation()
    {
        var world = new TestWorld();
        world.AddRoom("101");
        await world.ReserveAsync("101", checkInOffset: 1, nights: 2);

        var code = await TestWorld.ErrorCodeOf(() => world.WalkIn.ExecuteAsync(
            new WalkInCommand("101", null, "Khach", null, world.Today.AddDays(3), null, TestWorld.GuestExtras())));

        Assert.Equal(ErrorCodes.BookingOverlap, code);
        Assert.Single(world.Bookings.Bookings);
    }

    [Fact]
    public async Task Walk_in_is_rejected_on_room_held_for_another_booking()
    {
        var world = new TestWorld();
        world.AddRoom("101");
        var holder = await world.ReserveAsync("101", nights: 1);

        var code = await TestWorld.ErrorCodeOf(() => world.WalkIn.ExecuteAsync(
            new WalkInCommand("101", null, "Khach", null, world.Today.AddDays(1), null, TestWorld.GuestExtras())));

        Assert.Equal(ErrorCodes.RoomNotReady, code);
        Assert.Equal(holder.BookingId, world.RoomOf("101").CurrentBookingId);
        Assert.Equal(RoomStatus.RESERVED, world.RoomOf("101").Status);
    }
}

public class BookingInformationReservationTests
{
    [Fact]
    public async Task Reservation_stores_guest_information_rate_and_total_computed_by_backend()
    {
        var world = new TestWorld();
        world.AddRoom("101", capacity: 3);

        var result = await world.ReserveAsync(
            "101",
            nights: 2,
            extras: new BookingExtras(
                GuestPhone: " 0901 234 567 ",
                GuestEmail: "khach.gia@example.test",
                BookingChannel: "BOOKING_COM",
                OtaReference: "OTA-FAKE-1",
                AdultCount: 2,
                ChildCount: 1,
                ExpectedArrivalTime: "16:30",
                DepositAmount: 300_000m));

        var booking = world.BookingOf(result.BookingCode);
        Assert.Equal(3, booking.GuestCount);
        Assert.Equal((2, 1), (booking.AdultCount, booking.ChildCount));
        Assert.Equal("0901 234 567", booking.GuestPhone);
        Assert.Equal(BookingChannel.BOOKING_COM, booking.BookingChannel);
        Assert.Equal("OTA-FAKE-1", booking.OtaReference);
        Assert.Equal(new TimeOnly(16, 30), booking.ExpectedArrivalTime);
        Assert.Equal(new TimeOnly(12, 0), booking.ExpectedDepartureTime);
        Assert.Equal(500_000m, booking.NightlyRate);
        Assert.Equal(1_000_000m, booking.ExpectedTotal);
        Assert.Equal(300_000m, booking.DepositAmount);
        Assert.Null(booking.ActualCheckInAt);
    }

    [Fact]
    public async Task Reservation_defaults_channel_and_times()
    {
        var world = new TestWorld();
        world.AddRoom("101");

        var booking = world.BookingOf((await world.ReserveAsync("101")).BookingCode);

        Assert.Equal(BookingChannel.WALK_UP_HOTLINE, booking.BookingChannel);
        Assert.Equal(new TimeOnly(14, 0), booking.ExpectedArrivalTime);
        Assert.Equal(new TimeOnly(12, 0), booking.ExpectedDepartureTime);
    }

    [Theory]
    [InlineData("STD", 500_000)]
    [InlineData("SUP", 750_000)]
    [InlineData("DLX", 1_000_000)]
    public async Task Rate_comes_from_room_type_and_total_is_rate_times_nights(string type, int rate)
    {
        var world = new TestWorld();
        world.AddRoom("101", type: type);

        var booking = world.BookingOf((await world.ReserveAsync("101", checkInOffset: 1, nights: 3)).BookingCode);

        Assert.Equal(rate, booking.NightlyRate);
        Assert.Equal(rate * 3m, booking.ExpectedTotal);
    }

    [Fact]
    public async Task Unconfigured_rate_is_422_error_and_creates_nothing()
    {
        var world = new TestWorld();
        world.AddRoom("101", type: "VIP");

        Assert.Equal(ErrorCodes.RoomRateNotConfigured,
            await TestWorld.ErrorCodeOf(() => world.ReserveAsync("101")));
        Assert.Empty(world.Bookings.Bookings);
        Assert.Empty(world.Events.Events);
        Assert.Equal(RoomStatus.READY, world.RoomOf("101").Status);
    }

    [Theory]
    [InlineData(1_000_000, true)]
    [InlineData(0, true)]
    [InlineData(1_000_001, false)]
    [InlineData(-1, false)]
    public async Task Deposit_must_be_between_zero_and_expected_total(int deposit, bool accepted)
    {
        var world = new TestWorld();
        world.AddRoom("101");

        var attempt = world.ReserveAsync(
            "101", nights: 2, extras: TestWorld.GuestExtras() with { DepositAmount = deposit });

        if (accepted)
        {
            Assert.Equal(deposit, world.BookingOf((await attempt).BookingCode).DepositAmount);
            return;
        }

        Assert.Equal(ErrorCodes.ValidationError, await TestWorld.ErrorCodeOf(() => attempt));
        Assert.Empty(world.Bookings.Bookings);
    }

    [Fact]
    public async Task Missing_phone_is_validation_error_naming_the_field_without_echoing_values()
    {
        var world = new TestWorld();
        world.AddRoom("101");

        var error = await Assert.ThrowsAsync<DomainRuleException>(() => world.ReserveAsync(
            "101", extras: TestWorld.GuestExtras(phone: null)));

        Assert.Equal(ErrorCodes.ValidationError, error.ErrorCode);
        Assert.Contains("guestPhone", error.Message);
        Assert.Empty(world.Bookings.Bookings);
    }

    [Fact]
    public async Task Invalid_values_are_never_echoed_in_error_message()
    {
        var world = new TestWorld();
        world.AddRoom("101");

        var error = await Assert.ThrowsAsync<DomainRuleException>(() => world.ReserveAsync(
            "101", extras: TestWorld.GuestExtras(phone: "abc-SECRET-0123")));

        Assert.DoesNotContain("SECRET", error.Message);
    }

    [Fact]
    public async Task Room_type_that_does_not_match_the_room_is_validation_error()
    {
        var world = new TestWorld();
        world.AddRoom("101", type: "STD");

        Assert.Equal(ErrorCodes.ValidationError, await TestWorld.ErrorCodeOf(() => world.ReserveAsync(
            "101", extras: TestWorld.GuestExtras() with { RoomTypeCode = "DLX" })));
        Assert.Empty(world.Bookings.Bookings);
    }

    [Fact]
    public async Task Guest_count_sent_must_equal_adults_plus_children_and_adults_at_least_one()
    {
        var world = new TestWorld();
        world.AddRoom("101", capacity: 4);

        Assert.Equal(ErrorCodes.ValidationError, await TestWorld.ErrorCodeOf(() =>
            world.Reservation.ExecuteAsync(new CreateReservationCommand(
                "101", null, "Khach", 5, world.Today, world.Today.AddDays(1), null,
                TestWorld.GuestExtras(adults: 2, children: 1)))));
        Assert.Equal(ErrorCodes.ValidationError, await TestWorld.ErrorCodeOf(() =>
            world.ReserveAsync("101", extras: TestWorld.GuestExtras(adults: 0, children: 2))));
        Assert.Empty(world.Bookings.Bookings);
    }

    [Fact]
    public async Task Capacity_counts_adults_plus_children()
    {
        var world = new TestWorld();
        world.AddRoom("101", capacity: 2);

        Assert.Equal(ErrorCodes.GuestCountExceedsCapacity, await TestWorld.ErrorCodeOf(() =>
            world.ReserveAsync("101", extras: TestWorld.GuestExtras(adults: 2, children: 1))));
    }
}

public class BookingInformationWalkInTests
{
    private static WalkInCommand Command(TestWorld world, BookingExtras extras, int nights = 2) =>
        new("101", null, "Khach Gia", null, world.Today.AddDays(nights), null, extras);

    [Fact]
    public async Task Walk_in_requires_guest_id_and_creates_nothing_without_it()
    {
        var world = new TestWorld();
        world.AddRoom("101");

        Assert.Equal(ErrorCodes.GuestIdRequired, await TestWorld.ErrorCodeOf(() =>
            world.WalkIn.ExecuteAsync(Command(world, TestWorld.GuestExtras(idNumber: null)))));
        Assert.Empty(world.Bookings.Bookings);
        Assert.Empty(world.Events.Events);
        Assert.Equal(RoomStatus.READY, world.RoomOf("101").Status);
    }

    [Fact]
    public async Task Walk_in_stores_direct_channel_actual_check_in_time_and_computed_amounts()
    {
        var world = new TestWorld();
        world.AddRoom("101", type: "SUP");

        var result = await world.WalkIn.ExecuteAsync(Command(world, TestWorld.GuestExtras(), nights: 2));

        var booking = world.BookingOf(result.BookingCode);
        Assert.Equal(BookingChannel.DIRECT_WALK_IN, booking.BookingChannel);
        Assert.Null(booking.ExpectedArrivalTime);
        Assert.Equal(new TimeOnly(12, 0), booking.ExpectedDepartureTime);
        Assert.Equal(TestWorld.Now, booking.ActualCheckInAt);
        Assert.Equal(world.Today, booking.CheckInDate);
        Assert.Equal(750_000m, booking.NightlyRate);
        Assert.Equal(1_500_000m, booking.ExpectedTotal);
        Assert.Equal("012345678901", booking.GuestIdNumber);
    }

    [Fact]
    public async Task Walk_in_rejects_arrival_time_and_other_channels()
    {
        var world = new TestWorld();
        world.AddRoom("101");

        Assert.Equal(ErrorCodes.ValidationError, await TestWorld.ErrorCodeOf(() =>
            world.WalkIn.ExecuteAsync(Command(world, TestWorld.GuestExtras() with { ExpectedArrivalTime = "15:00" }))));
        Assert.Equal(ErrorCodes.ValidationError, await TestWorld.ErrorCodeOf(() =>
            world.WalkIn.ExecuteAsync(Command(world, TestWorld.GuestExtras(channel: "AGODA")))));
        Assert.Empty(world.Bookings.Bookings);
    }

    [Fact]
    public async Task Walk_in_with_unconfigured_rate_creates_nothing()
    {
        var world = new TestWorld();
        world.AddRoom("101", type: "VIP");

        Assert.Equal(ErrorCodes.RoomRateNotConfigured, await TestWorld.ErrorCodeOf(() =>
            world.WalkIn.ExecuteAsync(Command(world, TestWorld.GuestExtras()))));
        Assert.Empty(world.Bookings.Bookings);
        Assert.Equal(RoomStatus.READY, world.RoomOf("101").Status);
    }
}