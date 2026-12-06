using System.Text.Json;
using BookingSimulator.Api.Domain;
using BookingSimulator.Api.Domain.Enums;
using BookingSimulator.Api.Shared.Errors;
using BookingSimulator.Api.Tests.Fakes;
using BookingSimulator.Api.UseCase.Bookings;

namespace BookingSimulator.Api.Tests.Bookings;

public class BookingLifecycleTests
{
    // ---- Check-in ----

    [Theory]
    [InlineData(RoomStatus.DIRTY)]
    [InlineData(RoomStatus.CLEANING)]
    [InlineData(RoomStatus.INSPECTION)]
    public async Task Check_in_requires_ready_room(RoomStatus status)
    {
        var world = new TestWorld();
        world.AddRoom("101", status);
        var reservation = await world.ReserveAsync("101");

        // REQ-087: phòng chưa sẵn sàng không bị giữ; REQ-016: nhận phòng bị từ chối.
        Assert.Equal(status, world.RoomOf("101").Status);
        Assert.Null(world.RoomOf("101").CurrentBookingId);
        Assert.Equal(ErrorCodes.RoomNotReady,
            await TestWorld.ErrorCodeOf(() => world.CheckIn.ExecuteAsync(reservation.BookingCode)));
        Assert.Equal(BookingStatus.RESERVED, world.BookingOf(reservation.BookingCode).Status);
    }

    [Fact]
    public async Task Same_day_reservation_holds_ready_room_and_checks_in_from_reserved()
    {
        var world = new TestWorld();
        world.AddRoom("101");
        var reservation = await world.ReserveAsync("101");

        Assert.Equal(RoomStatus.RESERVED, reservation.RoomStatus);
        Assert.Equal(reservation.BookingId, world.RoomOf("101").CurrentBookingId);

        var result = await world.CheckIn.ExecuteAsync(reservation.BookingCode);

        Assert.Equal(BookingStatus.IN_HOUSE, result.Status);
        Assert.Equal(RoomStatus.OCCUPIED, result.RoomStatus);
        Assert.Equal(reservation.BookingId, world.RoomOf("101").CurrentBookingId);
    }

    [Fact]
    public async Task Check_in_rejects_room_held_by_another_booking()
    {
        var world = new TestWorld();
        world.AddRoom("101");
        var holder = await world.ReserveAsync("101", nights: 1);
        var other = BookingSimulator.Api.Domain.Entities.Booking.Create(
            "BK-2026-OTHER1", world.RoomOf("101").RoomId, "Khach", 1, world.Today, world.Today.AddDays(1),
            BookingSource.RESERVATION, null, TestWorld.Now);
        await world.Bookings.AddAsync(other);

        Assert.Equal(ErrorCodes.RoomNotReady,
            await TestWorld.ErrorCodeOf(() => world.CheckIn.ExecuteAsync("BK-2026-OTHER1")));
        Assert.Equal(holder.BookingId, world.RoomOf("101").CurrentBookingId);
        Assert.Equal(RoomStatus.RESERVED, world.RoomOf("101").Status);
    }

    [Theory]
    [InlineData(1)]
    [InlineData(3)]
    public async Task Check_in_before_check_in_date_is_rejected(int offset)
    {
        var world = new TestWorld();
        world.AddRoom("101");
        var reservation = await world.ReserveAsync("101", checkInOffset: offset);

        Assert.Equal(ErrorCodes.CheckInDateInvalid,
            await TestWorld.ErrorCodeOf(() => world.CheckIn.ExecuteAsync(reservation.BookingCode)));
        Assert.Equal(RoomStatus.READY, world.RoomOf("101").Status);
        Assert.Equal(BookingStatus.RESERVED, world.BookingOf(reservation.BookingCode).Status);
    }

    [Fact]
    public async Task Check_in_on_or_after_check_out_date_is_rejected()
    {
        var world = new TestWorld();
        world.AddRoom("101");
        var reservation = await world.ReserveAsync("101", nights: 1);
        world.Clock.UtcNow = TestWorld.Now.AddDays(1);

        Assert.Equal(ErrorCodes.CheckInDateInvalid,
            await TestWorld.ErrorCodeOf(() => world.CheckIn.ExecuteAsync(reservation.BookingCode)));
    }

    [Fact]
    public async Task Business_date_uses_vietnam_day_boundary()
    {
        var world = new TestWorld();
        world.AddRoom("101");
        // 23:30 VN ngày D-1 (16:30 UTC): reservation ngày D chưa được nhận phòng.
        var reservation = await world.ReserveAsync("101", checkInOffset: 1, nights: 1);
        world.Clock.UtcNow = new DateTime(2026, 6, 15, 16, 30, 0, DateTimeKind.Utc);
        Assert.Equal(ErrorCodes.CheckInDateInvalid,
            await TestWorld.ErrorCodeOf(() => world.CheckIn.ExecuteAsync(reservation.BookingCode)));

        // 00:30 VN ngày D (17:30 UTC ngày D-1): được nhận phòng.
        world.Clock.UtcNow = new DateTime(2026, 6, 15, 17, 30, 0, DateTimeKind.Utc);
        var result = await world.CheckIn.ExecuteAsync(reservation.BookingCode);
        Assert.Equal(BookingStatus.IN_HOUSE, result.Status);
    }

    [Fact]
    public async Task Check_in_moves_booking_in_house_and_room_occupied()
    {
        var world = new TestWorld();
        world.AddRoom("101");
        var reservation = await world.ReserveAsync("101");

        var result = await world.CheckIn.ExecuteAsync(reservation.BookingCode);

        Assert.False(result.Idempotent);
        Assert.Equal(BookingStatus.IN_HOUSE, result.Status);
        Assert.Equal(RoomStatus.OCCUPIED, result.RoomStatus);
        Assert.Equal(TestWorld.Now, result.OccurredAt);
        Assert.Equal(DeliveryStatus.PENDING, result.OutboundStatus);
        Assert.Equal(2, world.Events.Events.Count);
        Assert.Equal(BookingEventType.CHECK_IN, world.Events.Events[^1].EventType);
    }

    [Fact]
    public async Task Repeated_check_in_is_idempotent_and_keeps_first_event()
    {
        var world = new TestWorld();
        world.AddRoom("101");
        var reservation = await world.ReserveAsync("101");
        var first = await world.CheckIn.ExecuteAsync(reservation.BookingCode);

        world.Clock.UtcNow = TestWorld.Now.AddHours(1);
        var again = await world.CheckIn.ExecuteAsync(reservation.BookingCode);

        Assert.True(again.Idempotent);
        Assert.Equal(first.OutboundEventId, again.OutboundEventId);
        Assert.Equal(first.OccurredAt, again.OccurredAt);
        Assert.Equal(2, world.Events.Events.Count);
    }

    [Fact]
    public async Task Check_in_rejects_blocked_room_unknown_booking_and_wrong_status()
    {
        var world = new TestWorld();
        var room = world.AddRoom("101");
        var reservation = await world.ReserveAsync("101");
        await world.Cancel.ExecuteAsync(reservation.BookingCode);

        Assert.Equal(ErrorCodes.BookingNotFound,
            await TestWorld.ErrorCodeOf(() => world.CheckIn.ExecuteAsync("BK-0000-NOPE00")));
        Assert.Equal(ErrorCodes.BookingStatusInvalid,
            await TestWorld.ErrorCodeOf(() => world.CheckIn.ExecuteAsync(reservation.BookingCode)));

        var other = world.AddRoom("102", blocked: true);
        var blockedBooking = BookingSimulator.Api.Domain.Entities.Booking.Create(
            "BK-2026-BLOCK1", other.RoomId, "Khach", 1, world.Today, world.Today.AddDays(1),
            BookingSource.RESERVATION, null, TestWorld.Now);
        await world.Bookings.AddAsync(blockedBooking);
        Assert.Equal(ErrorCodes.RoomBlocked,
            await TestWorld.ErrorCodeOf(() => world.CheckIn.ExecuteAsync("BK-2026-BLOCK1")));
        Assert.Equal(RoomStatus.READY, room.Status);
    }

    // ---- Check-out ----

    [Fact]
    public async Task Check_out_marks_room_dirty_and_increments_turnover_once()
    {
        var world = new TestWorld();
        world.AddRoom("101");
        var code = await world.InHouseAsync("101");

        var result = await world.CheckOut.ExecuteAsync(code);
        var again = await world.CheckOut.ExecuteAsync(code);

        Assert.Equal(BookingStatus.CHECKED_OUT, result.Status);
        Assert.Equal(RoomStatus.DIRTY, result.RoomStatus);
        Assert.Equal(2, result.TurnoverNo);
        Assert.Null(world.RoomOf("101").CurrentBookingId);

        Assert.True(again.Idempotent);
        Assert.Equal(result.OutboundEventId, again.OutboundEventId);
        Assert.Equal(2, world.RoomOf("101").TurnoverNo);
        Assert.Single(world.Events.Events, evt => evt.EventType == BookingEventType.CHECK_OUT);

        using var payload = JsonDocument.Parse(
            world.Events.Events.Single(evt => evt.EventType == BookingEventType.CHECK_OUT).Payload);
        Assert.Equal(2, payload.RootElement.GetProperty("turnoverNo").GetInt32());
        Assert.Equal("DIRTY", payload.RootElement.GetProperty("roomStatus").GetString());
    }

    [Fact]
    public async Task Early_check_out_uses_the_same_flow()
    {
        var world = new TestWorld();
        world.AddRoom("101");
        var code = await world.InHouseAsync("101", nights: 5);

        var result = await world.CheckOut.ExecuteAsync(code);

        Assert.Equal(BookingStatus.CHECKED_OUT, result.Status);
        Assert.Equal(RoomStatus.DIRTY, result.RoomStatus);
    }

    [Fact]
    public async Task Check_out_rejects_reserved_booking()
    {
        var world = new TestWorld();
        world.AddRoom("101");
        var reservation = await world.ReserveAsync("101");

        Assert.Equal(ErrorCodes.BookingStatusInvalid,
            await TestWorld.ErrorCodeOf(() => world.CheckOut.ExecuteAsync(reservation.BookingCode)));
        Assert.Equal(1, world.RoomOf("101").TurnoverNo);
    }

    // ---- Room move ----

    [Fact]
    public async Task Move_releases_source_dirty_occupies_target_and_records_history()
    {
        var world = new TestWorld();
        world.AddRoom("101");
        world.AddRoom("102");
        var code = await world.InHouseAsync("101");

        var result = await world.Move.ExecuteAsync(code, "102", SourceRoomCondition.USED);

        var source = world.RoomOf("101");
        var target = world.RoomOf("102");
        Assert.Equal("102", result.RoomCode);
        Assert.Equal("101", result.SourceRoomCode);
        Assert.Equal(RoomStatus.DIRTY, source.Status);
        Assert.Equal(2, source.TurnoverNo);
        Assert.Null(source.CurrentBookingId);
        Assert.Equal(RoomStatus.OCCUPIED, target.Status);
        Assert.Equal(target.RoomId, world.BookingOf(code).RoomId);

        var move = Assert.Single(world.Moves.Moves);
        Assert.Equal(source.RoomId, move.FromRoomId);
        Assert.Equal(target.RoomId, move.ToRoomId);

        var evt = Assert.Single(world.Events.Events, e => e.EventType == BookingEventType.ROOM_MOVE);
        using var payload = JsonDocument.Parse(evt.Payload);
        Assert.Equal("101", payload.RootElement.GetProperty("sourceRoomCode").GetString());
        Assert.Equal("102", payload.RootElement.GetProperty("targetRoomCode").GetString());
        Assert.Equal(2, payload.RootElement.GetProperty("turnoverNo").GetInt32());
    }

    [Fact]
    public async Task Move_to_current_room_is_idempotent()
    {
        var world = new TestWorld();
        world.AddRoom("101");
        world.AddRoom("102");
        var code = await world.InHouseAsync("101");
        await world.Move.ExecuteAsync(code, "102", SourceRoomCondition.USED);

        var again = await world.Move.ExecuteAsync(code, "102", SourceRoomCondition.USED);

        Assert.True(again.Idempotent);
        Assert.Single(world.Moves.Moves);
        Assert.Single(world.Events.Events, e => e.EventType == BookingEventType.ROOM_MOVE);
    }

    [Theory]
    [InlineData(RoomStatus.DIRTY, false, 2, ErrorCodes.RoomNotReady)]
    [InlineData(RoomStatus.READY, true, 2, ErrorCodes.RoomBlocked)]
    [InlineData(RoomStatus.READY, false, 1, ErrorCodes.GuestCountExceedsCapacity)]
    public async Task Move_rejects_unsuitable_target_without_changes(
        RoomStatus targetStatus, bool blocked, int capacity, string expected)
    {
        var world = new TestWorld();
        world.AddRoom("101");
        world.AddRoom("102", targetStatus, capacity: capacity, blocked: blocked);
        var code = await world.InHouseAsync("101", guests: 2);

        Assert.Equal(expected, await TestWorld.ErrorCodeOf(() => world.Move.ExecuteAsync(code, "102", SourceRoomCondition.USED)));
        Assert.Equal(RoomStatus.OCCUPIED, world.RoomOf("101").Status);
        Assert.Equal(1, world.RoomOf("101").TurnoverNo);
        Assert.Empty(world.Moves.Moves);
    }

    [Fact]
    public async Task Move_rejects_target_with_overlapping_booking_and_non_in_house_booking()
    {
        var world = new TestWorld();
        world.AddRoom("101");
        world.AddRoom("102");
        var code = await world.InHouseAsync("101", nights: 3);
        var other = await world.ReserveAsync("102", checkInOffset: 1);

        Assert.Equal(ErrorCodes.BookingOverlap, await TestWorld.ErrorCodeOf(() => world.Move.ExecuteAsync(code, "102", SourceRoomCondition.USED)));
        Assert.Equal(ErrorCodes.BookingStatusInvalid,
            await TestWorld.ErrorCodeOf(() => world.Move.ExecuteAsync(other.BookingCode, "101", SourceRoomCondition.USED)));
        Assert.Equal(ErrorCodes.RoomNotFound, await TestWorld.ErrorCodeOf(() => world.Move.ExecuteAsync(code, "999", SourceRoomCondition.USED)));
    }

    // ---- Cancel ----

    [Fact]
    public async Task Cancelling_due_reservation_returns_room_to_ready_without_turnover_change()
    {
        var world = new TestWorld();
        world.AddRoom("101");
        var reservation = await world.ReserveAsync("101");

        var result = await world.Cancel.ExecuteAsync(reservation.BookingCode);

        Assert.Equal(BookingStatus.CANCELLED, result.Status);
        Assert.Equal(RoomStatus.READY, result.RoomStatus);
        Assert.Equal(1, result.TurnoverNo);
        Assert.Single(world.Events.Events, e => e.EventType == BookingEventType.CANCELLATION);
    }

    [Fact]
    public async Task Cancelling_future_reservation_leaves_room_status_untouched()
    {
        var world = new TestWorld();
        world.AddRoom("101", RoomStatus.DIRTY);
        var reservation = await world.ReserveAsync("101", checkInOffset: 3);

        var result = await world.Cancel.ExecuteAsync(reservation.BookingCode);

        Assert.Equal(RoomStatus.DIRTY, result.RoomStatus);
    }

    [Theory]
    [InlineData(RoomStatus.DIRTY)]
    [InlineData(RoomStatus.CLEANING)]
    [InlineData(RoomStatus.INSPECTION)]
    public async Task Cancelling_same_day_reservation_on_unready_room_never_makes_it_ready(RoomStatus status)
    {
        var world = new TestWorld();
        world.AddRoom("101", status);
        var reservation = await world.ReserveAsync("101");

        var result = await world.Cancel.ExecuteAsync(reservation.BookingCode);

        Assert.Equal(status, result.RoomStatus);
        Assert.Equal(1, result.TurnoverNo);
    }

    [Fact]
    public async Task Cancelling_non_holder_keeps_hold_of_the_holder()
    {
        var world = new TestWorld();
        world.AddRoom("101");
        var holder = await world.ReserveAsync("101", nights: 1);
        var later = await world.ReserveAsync("101", checkInOffset: 2, nights: 1);

        await world.Cancel.ExecuteAsync(later.BookingCode);

        Assert.Equal(RoomStatus.RESERVED, world.RoomOf("101").Status);
        Assert.Equal(holder.BookingId, world.RoomOf("101").CurrentBookingId);
    }

    [Fact]
    public async Task Cancelling_holder_of_blocked_room_releases_hold_and_keeps_block()
    {
        var world = new TestWorld();
        world.AddRoom("101");
        var holder = await world.ReserveAsync("101");
        world.RoomOf("101").ApplyHotelOpsStatus(RoomStatus.RESERVED, 1, true, TestWorld.Now);

        await world.Cancel.ExecuteAsync(holder.BookingCode);

        var room = world.RoomOf("101");
        Assert.Equal(RoomStatus.READY, room.Status);
        Assert.True(room.IsBlocked);
        Assert.Null(room.CurrentBookingId);
        Assert.Equal(1, room.TurnoverNo);
        Assert.False(room.IsSellable);
    }

    [Fact]
    public async Task Only_reserved_bookings_can_be_cancelled()
    {
        var world = new TestWorld();
        world.AddRoom("101");
        var code = await world.InHouseAsync("101");

        Assert.Equal(ErrorCodes.BookingStatusInvalid,
            await TestWorld.ErrorCodeOf(() => world.Cancel.ExecuteAsync(code)));
        Assert.Equal(RoomStatus.OCCUPIED, world.RoomOf("101").Status);
    }

    // ---- List and detail ----

    [Fact]
    public async Task Booking_list_filters_by_status_search_and_room()
    {
        var world = new TestWorld();
        world.AddRoom("101");
        world.AddRoom("102");
        var a = await world.ReserveAsync("101", checkInOffset: 1, guest: "Nguyen Van A");
        world.Clock.UtcNow = TestWorld.Now.AddMinutes(1);
        var b = await world.ReserveAsync("102", checkInOffset: 1, guest: "Le Thi B");
        await world.Cancel.ExecuteAsync(b.BookingCode);

        var all = await world.Query.ListAsync(new BookingListFilter(null, null, null));
        var cancelled = await world.Query.ListAsync(new BookingListFilter(BookingStatus.CANCELLED, null, null));
        var byGuest = await world.Query.ListAsync(new BookingListFilter(null, "nguyen", null));
        var byRoom = await world.Query.ListAsync(new BookingListFilter(null, null, "101"));

        Assert.Equal([b.BookingCode, a.BookingCode], all.Items.Select(item => item.BookingCode));
        Assert.Equal([b.BookingCode], cancelled.Items.Select(item => item.BookingCode));
        Assert.Equal([a.BookingCode], byGuest.Items.Select(item => item.BookingCode));
        Assert.Equal([a.BookingCode], byRoom.Items.Select(item => item.BookingCode));
        Assert.Equal("101", byRoom.Items[0].Room.RoomCode);
    }

    [Fact]
    public async Task Booking_detail_includes_events_and_room_moves()
    {
        var world = new TestWorld();
        world.AddRoom("101");
        world.AddRoom("102");
        var code = await world.InHouseAsync("101");
        await world.Move.ExecuteAsync(code, "102", SourceRoomCondition.USED);

        var detail = await world.Query.GetByCodeAsync(code);

        Assert.Equal("102", detail.Booking.Room.RoomCode);
        Assert.Equal(
            [BookingEventType.RESERVATION, BookingEventType.CHECK_IN, BookingEventType.ROOM_MOVE],
            detail.Events.Select(evt => evt.EventType));
        var move = Assert.Single(detail.RoomMoves);
        Assert.Equal(("101", "102"), (move.FromRoomCode, move.ToRoomCode));
        Assert.Equal(ErrorCodes.BookingNotFound,
            await TestWorld.ErrorCodeOf(() => world.Query.GetByCodeAsync("BK-0000-NOPE00")));
    }
}

public class BookingInformationCheckInTests
{
    private static async Task<BookingSimulator.Api.Domain.Entities.Booking> LegacyAsync(
        TestWorld world, string roomCode, string? id = null, string? phone = null)
    {
        var room = world.RoomOf(roomCode);
        var booking = BookingSimulator.Api.Domain.Entities.Booking.Create(
            "BK-2026-LEGACY", room.RoomId, "Khach Cu", 2, world.Today, world.Today.AddDays(1),
            BookingSource.RESERVATION, null, TestWorld.Now);
        if (id is not null)
        {
            booking.RecordGuestId(id);
        }

        if (phone is not null)
        {
            booking.RecordGuestPhone(phone);
        }

        await world.Bookings.AddAsync(booking);
        return booking;
    }

    [Fact]
    public async Task Check_in_without_guest_id_fails_and_stores_nothing()
    {
        var world = new TestWorld();
        world.AddRoom("101");
        var reservation = await world.ReserveAsync("101", extras: TestWorld.GuestExtras(idNumber: null));

        Assert.Equal(ErrorCodes.GuestIdRequired,
            await TestWorld.ErrorCodeOf(() => world.CheckIn.ExecuteAsync(reservation.BookingCode)));

        var booking = world.BookingOf(reservation.BookingCode);
        Assert.Equal(BookingStatus.RESERVED, booking.Status);
        Assert.Null(booking.GuestIdNumber);
        Assert.Null(booking.ActualCheckInAt);
        Assert.Single(world.Events.Events);
    }

    [Fact]
    public async Task Supplemented_guest_id_is_saved_with_the_check_in()
    {
        var world = new TestWorld();
        world.AddRoom("101");
        var reservation = await world.ReserveAsync("101", extras: TestWorld.GuestExtras(idNumber: null));

        var result = await world.CheckIn.ExecuteAsync(
            reservation.BookingCode, new CheckInSupplement(GuestIdNumber: " AB1234567 "));

        var booking = world.BookingOf(reservation.BookingCode);
        Assert.Equal(BookingStatus.IN_HOUSE, result.Status);
        Assert.Equal("AB1234567", booking.GuestIdNumber);
        Assert.Equal(TestWorld.Now, booking.ActualCheckInAt);
    }

    [Fact]
    public async Task Invalid_supplemented_guest_id_is_rejected_and_not_saved()
    {
        var world = new TestWorld();
        world.AddRoom("101");
        var reservation = await world.ReserveAsync("101", extras: TestWorld.GuestExtras(idNumber: null));

        var error = await Assert.ThrowsAsync<DomainRuleException>(() => world.CheckIn.ExecuteAsync(
            reservation.BookingCode, new CheckInSupplement(GuestIdNumber: "12-34")));

        Assert.Equal(ErrorCodes.ValidationError, error.ErrorCode);
        Assert.Contains("guestIdNumber", error.Message);
        Assert.DoesNotContain("12-34", error.Message);
        var booking = world.BookingOf(reservation.BookingCode);
        Assert.Null(booking.GuestIdNumber);
        Assert.Equal(BookingStatus.RESERVED, booking.Status);
    }

    [Fact]
    public async Task Existing_guest_id_and_phone_are_not_overwritten_or_required_again()
    {
        var world = new TestWorld();
        world.AddRoom("101");
        var reservation = await world.ReserveAsync("101", extras: TestWorld.GuestExtras(idNumber: "ORIGINAL123"));

        await world.CheckIn.ExecuteAsync(
            reservation.BookingCode, new CheckInSupplement("OTHER456789", "0999999999"));

        var booking = world.BookingOf(reservation.BookingCode);
        Assert.Equal("ORIGINAL123", booking.GuestIdNumber);
        Assert.Equal("0901234567", booking.GuestPhone);
    }

    [Fact]
    public async Task Missing_phone_on_legacy_booking_names_the_field_then_can_be_supplemented()
    {
        var world = new TestWorld();
        world.AddRoom("101");
        var legacy = await LegacyAsync(world, "101", id: "LEGACYID123");

        var error = await Assert.ThrowsAsync<DomainRuleException>(() => world.CheckIn.ExecuteAsync(legacy.BookingCode));
        Assert.Equal(ErrorCodes.ValidationError, error.ErrorCode);
        Assert.Contains("guestPhone", error.Message);
        Assert.Equal(BookingStatus.RESERVED, legacy.Status);

        await world.CheckIn.ExecuteAsync(legacy.BookingCode, new CheckInSupplement(GuestPhone: "0912345678"));

        Assert.Equal("0912345678", legacy.GuestPhone);
        Assert.Equal(BookingStatus.IN_HOUSE, legacy.Status);
    }

    [Fact]
    public async Task Id_is_checked_before_phone()
    {
        var world = new TestWorld();
        world.AddRoom("101");
        var legacy = await LegacyAsync(world, "101");

        Assert.Equal(ErrorCodes.GuestIdRequired,
            await TestWorld.ErrorCodeOf(() => world.CheckIn.ExecuteAsync(legacy.BookingCode)));
    }

    [Fact]
    public async Task Booking_status_room_and_date_errors_win_over_missing_guest_id()
    {
        var world = new TestWorld();
        world.AddRoom("101");
        world.AddRoom("102", blocked: true);

        var future = await world.ReserveAsync("101", checkInOffset: 2, extras: TestWorld.GuestExtras(idNumber: null));
        Assert.Equal(ErrorCodes.CheckInDateInvalid,
            await TestWorld.ErrorCodeOf(() => world.CheckIn.ExecuteAsync(future.BookingCode)));

        var blocked = await LegacyAsync(world, "102");
        Assert.Equal(ErrorCodes.RoomBlocked,
            await TestWorld.ErrorCodeOf(() => world.CheckIn.ExecuteAsync(blocked.BookingCode)));

        var cancelled = await world.ReserveAsync("101", checkInOffset: 5, extras: TestWorld.GuestExtras(idNumber: null));
        await world.Cancel.ExecuteAsync(cancelled.BookingCode);
        Assert.Equal(ErrorCodes.BookingStatusInvalid,
            await TestWorld.ErrorCodeOf(() => world.CheckIn.ExecuteAsync(cancelled.BookingCode)));
    }

    [Fact]
    public async Task Repeated_check_in_on_in_house_booking_is_idempotent_without_supplement()
    {
        var world = new TestWorld();
        world.AddRoom("101");
        var code = await world.InHouseAsync("101");
        var events = world.Events.Events.Count;

        var again = await world.CheckIn.ExecuteAsync(code);

        Assert.True(again.Idempotent);
        Assert.Equal(events, world.Events.Events.Count);
    }

    [Fact]
    public async Task Detail_masks_guest_id_and_never_returns_the_full_number()
    {
        var world = new TestWorld();
        world.AddRoom("101");
        var reservation = await world.ReserveAsync("101", extras: TestWorld.GuestExtras(idNumber: "012345678901"));

        var info = (await world.Query.GetByCodeAsync(reservation.BookingCode)).Information;

        Assert.True(info.HasGuestId);
        Assert.NotNull(info.GuestIdMasked);
        Assert.NotEqual("012345678901", info.GuestIdMasked);
        Assert.EndsWith("901", info.GuestIdMasked);
        Assert.Equal(12, info.GuestIdMasked!.Length);
        Assert.DoesNotContain("0123456", info.GuestIdMasked);
        Assert.Equal(2, info.Nights);
    }

    [Fact]
    public async Task Detail_of_legacy_booking_returns_nulls_and_adults_equal_guest_count()
    {
        var world = new TestWorld();
        world.AddRoom("101");
        var legacy = await LegacyAsync(world, "101");

        var info = (await world.Query.GetByCodeAsync(legacy.BookingCode)).Information;

        Assert.False(info.HasGuestId);
        Assert.Null(info.GuestIdMasked);
        Assert.Null(info.GuestPhone);
        Assert.Null(info.NightlyRate);
        Assert.Null(info.ExpectedTotal);
        Assert.Equal((2, 0), (info.AdultCount, info.ChildCount));
    }
}