using BookingSimulator.Api.Domain;
using BookingSimulator.Api.Domain.Entities;
using BookingSimulator.Api.Domain.Enums;
using BookingSimulator.Api.Infra.Configuration;
using BookingSimulator.Api.Shared;
using BookingSimulator.Api.UseCase.Bookings;
using BookingSimulator.Api.UseCase.Integration;
using BookingSimulator.Api.UseCase.Rooms;
using BookingSimulator.Api.UseCase.Ports;
using BookingSimulator.Api.UseCase.Simulation;
using Microsoft.Extensions.Options;

namespace BookingSimulator.Api.Tests.Fakes;

/// <summary>Dựng usecase thật trên các port viết tay; thời gian cố định để kiểm tra ngày.</summary>
internal sealed class TestWorld
{
    /// <summary>10:00 giờ Việt Nam ngày 2026-06-15.</summary>
    public static readonly DateTime Now = new(2026, 6, 15, 3, 0, 0, DateTimeKind.Utc);

    public FixedClock Clock { get; } = new(Now);
    public SequentialIdGenerator Ids { get; } = new();
    public InMemoryRoomRepository Rooms { get; } = new();
    public InMemoryBookingRepository Bookings { get; } = new();
    public InMemoryBookingEventRepository Events { get; } = new();
    public InMemoryRoomMoveHistoryRepository Moves { get; } = new();
    public InMemoryInboundReceiptRepository Receipts { get; } = new();
    public InMemoryIntegrationSettingRepository Settings { get; } = new();
    public InMemoryUnitOfWork UnitOfWork { get; } = new();
    public ScriptedHotelOpsClient HotelOps { get; } = new();

    public DateOnly Today => LocalTime.TodayLocal(Clock.UtcNow);

    public Room AddRoom(
        string code,
        RoomStatus status = RoomStatus.READY,
        int capacity = 2,
        bool blocked = false,
        int floor = 1,
        string type = "STD",
        string branch = HotelDefaults.BranchCode) =>
        Rooms.Add(Room.Create(code, branch, floor, type, capacity, status, blocked));

    public OutboundEventFactory EventFactory => new(Ids);

    /// <summary>Bảng giá theo SPEC: STD 500000, SUP 750000, DLX 1000000.</summary>
    public IRoomRateProvider Rates { get; } = new RoomRateProvider(Options.Create(new RoomRateOptions
    {
        Rates = new Dictionary<string, decimal> { ["STD"] = 500_000m, ["SUP"] = 750_000m, ["DLX"] = 1_000_000m },
    }));

    /// <summary>Thông tin khách hợp lệ tối thiểu (khách giả) cho reservation/walk-in.</summary>
    public static BookingExtras GuestExtras(
        int adults = 1,
        int children = 0,
        string? idNumber = "012345678901",
        string? channel = null,
        string? phone = "0901234567") =>
        new(GuestPhone: phone, GuestIdNumber: idNumber, BookingChannel: channel, AdultCount: adults, ChildCount: children);

    private BookingCodeGenerator CodeGenerator => new(Bookings, Ids, Clock);

    public CreateReservationHandler Reservation =>
        new(Rooms, Bookings, Events, EventFactory, CodeGenerator, Rates, UnitOfWork, Clock);

    public WalkInHandler WalkIn =>
        new(Rooms, Bookings, Events, EventFactory, CodeGenerator, Rates, UnitOfWork, Clock);

    public CheckInHandler CheckIn => new(Bookings, Rooms, Events, EventFactory, UnitOfWork, Clock);

    public CheckOutHandler CheckOut => new(Bookings, Rooms, Events, EventFactory, UnitOfWork, Clock);

    public RoomMoveHandler Move => new(Bookings, Rooms, Events, Moves, Settings, EventFactory, UnitOfWork, Clock);

    public CancelBookingHandler Cancel => new(Bookings, Rooms, Events, EventFactory, UnitOfWork, Clock);

    public RoomBoardQuery Board => new(Rooms, Bookings, Clock);

    public RoomAvailabilityQuery Availability => new(Rooms, Bookings, Rates, Clock);

    public BookingQuery Query => new(Bookings, Rooms, Events, Moves);

    public DeliverOutboundEventHandler Deliver => new(Events, Settings, HotelOps, UnitOfWork, Clock);

    public RetryOutboundEventHandler Retry => new(Events, Settings, Deliver);

    public ApplyInboundRoomStatusHandler Inbound => new(Rooms, Receipts, Events, UnitOfWork, Clock);

    public IntegrationDataQuery IntegrationData => new(Events);

    public SimulateRoomStatusHandler Simulate => new(Rooms, Events, Settings, Ids, UnitOfWork, Clock);

    public SimulationModeService Mode => new(Settings, UnitOfWork, Clock);

    /// <summary>ApiKeyRef chỉ là tên biến cấu hình; test không cần và không chứa khóa thật.</summary>
    public void UseMode(IntegrationMode mode) =>
        Settings.Setting = IntegrationSetting.Create(mode, "http://hotelops.test", "HOTELOPS_API_KEY", Now);

    public static InboundRoomStatusCommand InboundStatus(
        string eventId,
        string roomCode,
        RoomStatus status,
        int turnoverNo,
        bool cleaningCompleted = true,
        InspectionResult inspection = InspectionResult.PASSED,
        bool blocked = false,
        bool hasOpenIssue = false) =>
        new(eventId, Now, HotelDefaults.BranchCode, roomCode, status, turnoverNo,
            cleaningCompleted, inspection, blocked, hasOpenIssue, "{}");

    public Task<ReservationResult> ReserveAsync(
        string roomCode,
        int checkInOffset = 0,
        int nights = 2,
        int guests = 1,
        string guest = "Nguyen Van A",
        BookingExtras? extras = null) =>
        Reservation.ExecuteAsync(new CreateReservationCommand(
            roomCode,
            null,
            guest,
            null,
            Today.AddDays(checkInOffset),
            Today.AddDays(checkInOffset + nights),
            null,
            extras ?? GuestExtras(guests)));

    /// <summary>Check-in kèm giấy tờ giả hợp lệ cho booking chưa có giấy tờ.</summary>
    public Task<BookingActionResult> CheckInWithIdAsync(string bookingCode, string idNumber = "012345678901") =>
        CheckIn.ExecuteAsync(bookingCode, new CheckInSupplement(GuestIdNumber: idNumber));

    /// <summary>
    /// Reservation hôm nay giữ phòng READY (REQ-086) rồi nhận phòng từ RESERVED của chính booking (REQ-016).
    /// </summary>
    public async Task<string> InHouseAsync(string roomCode, int nights = 2, int guests = 1)
    {
        var reservation = await ReserveAsync(roomCode, 0, nights, guests);
        await CheckInWithIdAsync(reservation.BookingCode);
        return reservation.BookingCode;
    }

    public Booking BookingOf(string code) => Bookings.Bookings.Single(booking => booking.BookingCode == code);

    public Room RoomOf(string code) => Rooms.Rooms.Single(room => room.RoomCode == code);

    public static async Task<string> ErrorCodeOf(Func<Task> action)
    {
        var error = await Assert.ThrowsAsync<DomainRuleException>(action);
        return error.ErrorCode;
    }
}
