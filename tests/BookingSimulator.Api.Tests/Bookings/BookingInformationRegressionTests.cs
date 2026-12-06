using System.Text.Json;
using BookingSimulator.Api.Domain;
using BookingSimulator.Api.Domain.Entities;
using BookingSimulator.Api.Domain.Enums;
using BookingSimulator.Api.Shared.Errors;
using BookingSimulator.Api.Tests.Fakes;
using BookingSimulator.Api.UseCase.Bookings;
using BookingSimulator.Api.UseCase.Integration;
using Microsoft.Extensions.Logging;

namespace BookingSimulator.Api.Tests.Bookings;

/// <summary>
/// REQ-135..REQ-138, NFR-018: booking cũ không dữ liệu giả, giữ dữ liệu và giá, payload tích hợp không đổi,
/// không lộ giấy tờ/điện thoại/email. Chỉ dùng dữ liệu khách giả.
/// </summary>
public sealed class BookingInformationRegressionTests
{
    private const string FakeId = "0123456789AB";
    private const string FakePhone = "0912345678";
    private const string FakeEmail = "khach.gia@example.test";

    /// <summary>Booking từ trước migration: chỉ tên, số khách, ghi chú; không điện thoại, giấy tờ hay giá.</summary>
    private static async Task<Booking> AddLegacyAsync(
        TestWorld world,
        Room room,
        BookingStatus status,
        int checkInOffset = 0,
        int nights = 2)
    {
        var booking = Booking.Create(
            $"BK-LEGACY-{world.Bookings.Bookings.Count + 1}",
            room.RoomId,
            "Khach Cu",
            2,
            world.Today.AddDays(checkInOffset),
            world.Today.AddDays(checkInOffset + nights),
            BookingSource.RESERVATION,
            "ghi chu cu",
            TestWorld.Now);
        await world.Bookings.AddAsync(booking);

        if (status == BookingStatus.RESERVED)
        {
            if (checkInOffset == 0)
            {
                room.Reserve(booking.BookingId, TestWorld.Now);
            }
        }
        else if (status == BookingStatus.IN_HOUSE)
        {
            booking.CheckIn(TestWorld.Now);
            room.Occupy(booking.BookingId, TestWorld.Now);
        }

        return booking;
    }

    [Fact]
    public async Task Legacy_reservation_can_check_in_after_supplying_id_and_phone()
    {
        var world = new TestWorld();
        var room = world.AddRoom("101");
        var legacy = await AddLegacyAsync(world, room, BookingStatus.RESERVED);

        var withoutId = await TestWorld.ErrorCodeOf(() => world.CheckIn.ExecuteAsync(legacy.BookingCode));
        var withoutPhone = await TestWorld.ErrorCodeOf(() =>
            world.CheckIn.ExecuteAsync(legacy.BookingCode, new CheckInSupplement(GuestIdNumber: FakeId)));
        await world.CheckIn.ExecuteAsync(legacy.BookingCode, new CheckInSupplement(FakeId, FakePhone));

        Assert.Equal(ErrorCodes.GuestIdRequired, withoutId);
        Assert.Equal(ErrorCodes.ValidationError, withoutPhone);
        Assert.Equal(BookingStatus.IN_HOUSE, legacy.Status);
        Assert.Equal(FakeId, legacy.GuestIdNumber);
        Assert.Equal(FakePhone, legacy.GuestPhone);
        Assert.Equal(RoomStatus.OCCUPIED, room.Status);
    }

    [Fact]
    public async Task Legacy_in_house_booking_keeps_check_out_and_room_move()
    {
        var world = new TestWorld();
        var from = world.AddRoom("101");
        world.AddRoom("102");
        var legacy = await AddLegacyAsync(world, from, BookingStatus.IN_HOUSE);

        await world.Move.ExecuteAsync(legacy.BookingCode, "102", SourceRoomCondition.USED);
        var result = await world.CheckOut.ExecuteAsync(legacy.BookingCode);

        Assert.Equal(BookingStatus.CHECKED_OUT, legacy.Status);
        Assert.Equal(BookingStatus.CHECKED_OUT, result.Status);
        Assert.Null(legacy.NightlyRate);
        Assert.Null(legacy.ExpectedTotal);
    }

    [Fact]
    public async Task Legacy_reservation_can_be_cancelled_and_data_is_kept()
    {
        var world = new TestWorld();
        var room = world.AddRoom("101");
        var legacy = await AddLegacyAsync(world, room, BookingStatus.RESERVED, checkInOffset: 3);

        await world.Cancel.ExecuteAsync(legacy.BookingCode);

        Assert.Equal(BookingStatus.CANCELLED, legacy.Status);
        Assert.Equal("Khach Cu", legacy.GuestName);
        Assert.Equal("ghi chu cu", legacy.Note);
        Assert.Equal(2, legacy.GuestCount);
    }

    [Fact]
    public async Task Legacy_detail_has_no_invented_values()
    {
        var world = new TestWorld();
        var room = world.AddRoom("101");
        var legacy = await AddLegacyAsync(world, room, BookingStatus.RESERVED, checkInOffset: 3);

        var detail = await world.Query.GetByCodeAsync(legacy.BookingCode);

        var info = detail.Information;
        Assert.Null(info.GuestPhone);
        Assert.Null(info.GuestEmail);
        Assert.Null(info.GuestIdMasked);
        Assert.False(info.HasGuestId);
        Assert.Null(info.NightlyRate);
        Assert.Null(info.ExpectedTotal);
        Assert.Null(info.DepositAmount);
        Assert.Null(info.ActualCheckInAt);
    }

    [Fact]
    public async Task Room_move_keeps_rate_total_and_guest_data()
    {
        var world = new TestWorld();
        world.AddRoom("101", type: "STD");
        world.AddRoom("201", type: "DLX", floor: 2);
        var code = await world.InHouseAsync("101", nights: 2);
        var booking = world.BookingOf(code);
        var (rate, total, id, phone) = (booking.NightlyRate, booking.ExpectedTotal, booking.GuestIdNumber, booking.GuestPhone);

        await world.Move.ExecuteAsync(code, "201", SourceRoomCondition.USED);

        Assert.Equal(500_000m, rate);
        Assert.Equal(rate, booking.NightlyRate);
        Assert.Equal(total, booking.ExpectedTotal);
        Assert.Equal(id, booking.GuestIdNumber);
        Assert.Equal(phone, booking.GuestPhone);
    }

    [Fact]
    public async Task Cancellation_keeps_data_and_deposit_untouched()
    {
        var world = new TestWorld();
        world.AddRoom("101");
        var extras = TestWorld.GuestExtras() with { DepositAmount = 300_000m, GuestEmail = FakeEmail };
        var reservation = await world.ReserveAsync("101", checkInOffset: 2, extras: extras);
        var booking = world.BookingOf(reservation.BookingCode);

        await world.Cancel.ExecuteAsync(reservation.BookingCode);

        Assert.Equal(BookingStatus.CANCELLED, booking.Status);
        Assert.Equal(300_000m, booking.DepositAmount);
        Assert.Equal(FakeEmail, booking.GuestEmail);
        Assert.Equal("0901234567", booking.GuestPhone);
    }

    [Fact]
    public async Task Outbound_payloads_for_all_event_types_keep_schema_1_1_and_carry_no_guest_data()
    {
        var world = new TestWorld();
        world.AddRoom("101");
        world.AddRoom("102");
        world.AddRoom("103");
        var extras = TestWorld.GuestExtras(idNumber: FakeId, phone: FakePhone) with { GuestEmail = FakeEmail };

        var reservation = await world.ReserveAsync("101", 0, 2, extras: extras);
        await world.CheckIn.ExecuteAsync(reservation.BookingCode);
        await world.Move.ExecuteAsync(reservation.BookingCode, "102", SourceRoomCondition.USED);
        await world.CheckOut.ExecuteAsync(reservation.BookingCode);
        var cancelled = await world.ReserveAsync("103", 3, 1, extras: extras);
        await world.Cancel.ExecuteAsync(cancelled.BookingCode);

        var outbound = world.Events.Events.Where(e => e.Direction == EventDirection.OUTBOUND).ToList();
        var types = outbound.Select(e => e.EventType).ToHashSet();
        foreach (var type in new[]
                 {
                     BookingEventType.RESERVATION, BookingEventType.CHECK_IN, BookingEventType.ROOM_MOVE,
                     BookingEventType.CHECK_OUT, BookingEventType.CANCELLATION,
                 })
        {
            Assert.Contains(type, types);
        }

        string[] expected =
        [
            "schemaVersion", "eventId", "eventType", "occurredAt", "branchCode", "bookingCode", "roomCode",
            "sourceRoomCode", "targetRoomCode", "roomStatus", "turnoverNo", "sourceRoomCondition", "reason",
        ];

        foreach (var evt in outbound)
        {
            using var json = JsonDocument.Parse(evt.Payload);
            Assert.Equal("1.1", json.RootElement.GetProperty("schemaVersion").GetString());
            Assert.Equal(expected.Order(), json.RootElement.EnumerateObject().Select(p => p.Name).Order());
            foreach (var secret in new[] { FakeId, FakePhone, FakeEmail, "Nguyen Van A" })
            {
                Assert.DoesNotContain(secret, evt.Payload);
            }
        }
    }

    [Fact]
    public async Task Detail_response_masks_id_and_never_returns_full_id()
    {
        var world = new TestWorld();
        world.AddRoom("101");
        var reservation = await world.ReserveAsync(
            "101", extras: TestWorld.GuestExtras(idNumber: FakeId, phone: FakePhone));

        var detail = await world.Query.GetByCodeAsync(reservation.BookingCode);
        var serialized = JsonSerializer.Serialize(detail);

        Assert.True(detail.Information.HasGuestId);
        Assert.NotEqual(FakeId, detail.Information.GuestIdMasked);
        Assert.EndsWith(FakeId[^3..], detail.Information.GuestIdMasked);
        Assert.DoesNotContain(FakeId, serialized);
        Assert.Equal(FakeId.Length, detail.Information.GuestIdMasked!.Length);
    }

    [Fact]
    public async Task Validation_errors_name_the_field_but_never_echo_the_value()
    {
        var world = new TestWorld();
        world.AddRoom("101");
        const string badPhone = "ABC-SECRET-77";
        const string badEmail = "secret-not-an-email";
        const string badId = "@@SECRET@@";

        foreach (var extras in new[]
                 {
                     TestWorld.GuestExtras(phone: badPhone),
                     TestWorld.GuestExtras(idNumber: badId),
                     TestWorld.GuestExtras() with { GuestEmail = badEmail },
                 })
        {
            var exception = await Assert.ThrowsAsync<DomainRuleException>(() =>
                world.ReserveAsync("101", extras: extras));

            Assert.Equal(ErrorCodes.ValidationError, exception.ErrorCode);
            foreach (var value in new[] { badPhone, badEmail, badId, "SECRET" })
            {
                Assert.DoesNotContain(value, exception.Message);
            }
        }

        var missingId = await Assert.ThrowsAsync<DomainRuleException>(() =>
            world.WalkIn.ExecuteAsync(new WalkInCommand(
                "101", null, "Khach Gia", null, world.Today.AddDays(1), null,
                TestWorld.GuestExtras(idNumber: null, phone: FakePhone))));
        Assert.Equal(ErrorCodes.GuestIdRequired, missingId.ErrorCode);
        Assert.DoesNotContain(FakePhone, missingId.Message);
    }

    [Fact]
    public void Booking_handlers_and_queries_take_no_logger_so_nothing_can_log_guest_data()
    {
        var types = new[]
        {
            typeof(CreateReservationHandler), typeof(WalkInHandler), typeof(CheckInHandler),
            typeof(CheckOutHandler), typeof(RoomMoveHandler), typeof(CancelBookingHandler), typeof(BookingQuery),
            typeof(OutboundEventFactory), typeof(DeliverOutboundEventHandler),
        };

        foreach (var type in types)
        {
            foreach (var parameter in type.GetConstructors().SelectMany(c => c.GetParameters()))
            {
                Assert.False(
                    typeof(ILogger).IsAssignableFrom(parameter.ParameterType)
                    || parameter.ParameterType.Name.StartsWith("ILogger", StringComparison.Ordinal),
                    $"{type.Name} nhận {parameter.ParameterType.Name}");
            }
        }
    }

    [Fact]
    public async Task Second_reservation_on_same_room_and_dates_is_rejected_as_overlap()
    {
        var world = new TestWorld();
        world.AddRoom("101");

        var first = world.ReserveAsync("101", checkInOffset: 2, nights: 2);
        var second = TestWorld.ErrorCodeOf(() => world.ReserveAsync("101", checkInOffset: 2, nights: 2));
        await Task.WhenAll(first, second);

        Assert.Equal(ErrorCodes.BookingOverlap, await second);
        Assert.Single(world.Bookings.Bookings, b => b.Status == BookingStatus.RESERVED);
    }
}