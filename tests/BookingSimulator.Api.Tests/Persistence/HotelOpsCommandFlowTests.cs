using BookingSimulator.Api.Domain;
using BookingSimulator.Api.Domain.Entities;
using BookingSimulator.Api.Domain.Enums;
using BookingSimulator.Api.Infra.Configuration;
using BookingSimulator.Api.Infra.Persistence;
using BookingSimulator.Api.Infra.Persistence.Repositories;
using BookingSimulator.Api.Shared;
using BookingSimulator.Api.Shared.Errors;
using BookingSimulator.Api.UseCase.Bookings;
using BookingSimulator.Api.UseCase.Integration;
using BookingSimulator.Api.UseCase.Ports;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;

namespace BookingSimulator.Api.Tests.Persistence;

/// <summary>
/// Luồng Integrated của Booking trên SQL Server cô lập với HotelOps <b>giả lập</b>. Chứng minh cách Booking xử lý
/// kết quả; không chứng minh tích hợp với HotelOps thật.
/// </summary>
public sealed class HotelOpsCommandFlowTests : IAsyncLifetime
{
    private const string Branch = "DVBV";
    private const string BaseUrl = "http://hotelops.test";

    private readonly IsolatedSqlDatabase _database = new();
    private readonly FakeHotelOps _hotelOps = new();

    private static DateOnly Today => LocalTime.TodayLocal(DateTime.UtcNow);

    public async Task InitializeAsync()
    {
        await _database.CreateAsync();
        await using var db = _database.NewContext();
        var setting = await db.IntegrationSettings.SingleAsync();
        setting.Update(IntegrationMode.INTEGRATED, BaseUrl, setting.ApiKeyRef, DateTime.UtcNow);
        await db.SaveChangesAsync();

        _hotelOps.Add(9001, "P101");
        _hotelOps.Add(9002, "P102");
        await SyncAsync();
    }

    public Task DisposeAsync() => _database.DropAsync();

    [Fact]
    public async Task Sync_maps_rooms_by_hotelops_id_and_leaves_local_rooms_alone()
    {
        int localRooms;
        await using (var db = _database.NewContext())
        {
            localRooms = await db.Rooms.CountAsync(room => room.HotelOpsRoomId == null);
        }

        _hotelOps.Change(9001, state => state with { RoomCode = "P101A", Status = RoomStatus.DIRTY });
        await SyncAsync();

        await using var verify = _database.NewContext();
        var room = await verify.Rooms.SingleAsync(r => r.HotelOpsRoomId == 9001);
        Assert.Equal("P101A", room.RoomCode);
        Assert.Equal(RoomStatus.DIRTY, room.Status);
        Assert.Equal(2, await verify.Rooms.CountAsync(r => r.HotelOpsRoomId != null));
        Assert.Equal(localRooms, await verify.Rooms.CountAsync(r => r.HotelOpsRoomId == null));
    }

    [Fact]
    public async Task Reservation_then_check_in_and_check_out_follow_hotelops()
    {
        var code = (await RunAsync(service => service.CreateReservationAsync(Reservation("P101")))).BookingCode;
        var checkedIn = await RunAsync(service => service.CheckInAsync(code, Supplement));
        var checkedOut = await RunAsync(service => service.CheckOutAsync(code));

        Assert.Equal(["reserve", "check-in", "check-out"], _hotelOps.Sent.Select(command => command.Action));
        Assert.Equal(DeliveryStatus.ACKNOWLEDGED, checkedIn.OutboundStatus);
        Assert.Equal(DeliveryStatus.ACKNOWLEDGED, checkedOut.OutboundStatus);

        await using var db = _database.NewContext();
        Assert.Equal(BookingStatus.CHECKED_OUT, (await db.Bookings.SingleAsync()).Status);
        Assert.Equal(RoomStatus.DIRTY, (await db.Rooms.SingleAsync(r => r.HotelOpsRoomId == 9001)).Status);
        Assert.All(await db.BookingEvents.ToListAsync(), evt => Assert.Equal(DeliveryStatus.ACKNOWLEDGED, evt.Status));
        Assert.All(
            await db.HotelOpsOperations.ToListAsync(),
            operation => Assert.Equal(HotelOpsOperationStatus.SUCCEEDED, operation.Status));
    }

    [Fact]
    public async Task Rejected_command_creates_no_booking()
    {
        _hotelOps.NextResults.Enqueue((HotelOpsOutcome.REJECTED, "ROOM_NOT_READY", false));

        var error = await ErrorOf(service => service.CreateReservationAsync(Reservation("P101")));

        Assert.Equal(ErrorCodes.HotelOpsRejected, error);
        await using var db = _database.NewContext();
        Assert.Equal(0, await db.Bookings.CountAsync());
        Assert.Equal(0, await db.BookingEvents.CountAsync());
        Assert.Equal(HotelOpsOperationStatus.FAILED, (await db.HotelOpsOperations.SingleAsync()).Status);
    }

    [Fact]
    public async Task Unknown_outcome_blocks_the_room_until_resumed_with_the_same_operation_key()
    {
        // HotelOps đã giữ phòng nhưng phản hồi bị mất.
        _hotelOps.NextResults.Enqueue((HotelOpsOutcome.UNKNOWN, "NO_RESPONSE", true));

        Assert.Equal(
            ErrorCodes.HotelOpsOperationUnresolved,
            await ErrorOf(service => service.CreateReservationAsync(Reservation("P101"))));
        Assert.Equal(
            ErrorCodes.HotelOpsOperationUnresolved,
            await ErrorOf(service => service.CreateReservationAsync(Reservation("P101"))));
        Assert.Single(_hotelOps.Sent);

        Guid operationId;
        await using (var db = _database.NewContext())
        {
            Assert.Equal(0, await db.Bookings.CountAsync());
            operationId = (await db.HotelOpsOperations.SingleAsync()).OperationId;
        }

        _hotelOps.NextResults.Enqueue((HotelOpsOutcome.ALREADY_APPLIED, "OPERATION_ALREADY_APPLIED", false));
        await RunAsync(async service =>
        {
            await service.ResumeAsync(operationId);
            return true;
        });

        Assert.Equal(2, _hotelOps.Sent.Count);
        Assert.Equal(_hotelOps.Sent[0].OperationKey, _hotelOps.Sent[1].OperationKey);
        await using var verify = _database.NewContext();
        Assert.Equal(1, await verify.Bookings.CountAsync());
        Assert.Equal(HotelOpsOperationStatus.SUCCEEDED, (await verify.HotelOpsOperations.SingleAsync()).Status);
    }

    [Fact]
    public async Task Walk_in_rejected_at_check_in_releases_the_held_room()
    {
        _hotelOps.NextResults.Enqueue((HotelOpsOutcome.SUCCESS, null, true));
        _hotelOps.NextResults.Enqueue((HotelOpsOutcome.REJECTED, "ROOM_NOT_RESERVED", false));

        var error = await ErrorOf(service => service.WalkInAsync(
            new WalkInCommand("P101", Branch, "Nguyen Van A", null, Today.AddDays(1), null, GuestInfo)));

        Assert.Equal(ErrorCodes.HotelOpsRejected, error);
        Assert.Equal(["reserve", "check-in", "cancel-reservation"], _hotelOps.Sent.Select(command => command.Action));
        await using var db = _database.NewContext();
        Assert.Equal(0, await db.Bookings.CountAsync());
        Assert.Equal(RoomStatus.READY, (await db.Rooms.SingleAsync(r => r.HotelOpsRoomId == 9001)).Status);
    }

    [Fact]
    public async Task While_hotelops_is_unreachable_nothing_is_sent_or_saved_until_it_returns()
    {
        _hotelOps.Offline = true;

        var error = await ErrorOf(service => service.CreateReservationAsync(Reservation("P101")));

        Assert.Equal(ErrorCodes.HotelOpsUnreachable, error);
        Assert.Empty(_hotelOps.Sent);
        await using (var db = _database.NewContext())
        {
            Assert.Equal(0, await db.Bookings.CountAsync());
        }

        _hotelOps.Offline = false;
        await RunAsync(service => service.CreateReservationAsync(Reservation("P101")));
        Assert.Single(_hotelOps.Sent);
    }

    [Fact]
    public async Task A_rejected_key_leaves_booking_unchanged()
    {
        _hotelOps.NextResults.Enqueue((HotelOpsOutcome.NOT_SENT, "PMS_KEY_REJECTED", false));

        var error = await ErrorOf(service => service.CreateReservationAsync(Reservation("P101")));

        Assert.Equal(ErrorCodes.HotelOpsUnreachable, error);
        await using var db = _database.NewContext();
        Assert.Equal(0, await db.Bookings.CountAsync());
    }

    [Fact]
    public async Task Move_accepts_only_a_used_source_room_with_a_long_enough_reason()
    {
        var code = (await RunAsync(service => service.CreateReservationAsync(Reservation("P101")))).BookingCode;
        await RunAsync(service => service.CheckInAsync(code, Supplement));

        Assert.Equal(ErrorCodes.ValidationError, await ErrorOf(service => service.MoveRoomAsync(
            code, "P102", SourceRoomCondition.UNUSED_CONFIRMED, true, "Khách yêu cầu đổi phòng")));
        Assert.Equal(ErrorCodes.ValidationError, await ErrorOf(service => service.MoveRoomAsync(
            code, "P102", SourceRoomCondition.USED, false, "ngắn")));

        await RunAsync(service => service.MoveRoomAsync(
            code, "P102", SourceRoomCondition.USED, false, "Khách yêu cầu đổi phòng"));

        var move = _hotelOps.Sent[^1];
        Assert.Equal(("move", 9001L, (long?)9002L), (move.Action, move.RoomId, move.TargetRoomId));
        await using var db = _database.NewContext();
        Assert.Equal(RoomStatus.DIRTY, (await db.Rooms.SingleAsync(r => r.HotelOpsRoomId == 9001)).Status);
        Assert.Equal(RoomStatus.OCCUPIED, (await db.Rooms.SingleAsync(r => r.HotelOpsRoomId == 9002)).Status);
    }

    /// <summary>@ears .sdd/features/booking-simulator/SPEC.md#REQ-189</summary>
    [Fact]
    public async Task Stay_ended_on_hotelops_is_never_checked_out_again_for_a_later_guest()
    {
        var code = (await RunAsync(service => service.CreateReservationAsync(Reservation("P101")))).BookingCode;
        await RunAsync(service => service.CheckInAsync(code, Supplement));

        // HotelOps tự trả phòng, dọn xong rồi giao cho khách khác.
        _hotelOps.Change(9001, state => state with { Status = RoomStatus.OCCUPIED, TurnoverNo = state.TurnoverNo + 1 });
        var sent = _hotelOps.Sent.Count;

        Assert.Equal(ErrorCodes.RoomStateConflict, await ErrorOf(service => service.CheckOutAsync(code)));
        Assert.Equal(ErrorCodes.RoomStateConflict, await ErrorOf(service => service.MoveRoomAsync(
            code, "P102", SourceRoomCondition.USED, false, "Khách yêu cầu đổi phòng")));
        Assert.Equal(sent, _hotelOps.Sent.Count);
        await using var db = _database.NewContext();
        Assert.Equal(BookingStatus.IN_HOUSE, (await db.Bookings.SingleAsync()).Status);
    }

    /// <summary>@ears .sdd/features/booking-simulator/SPEC.md#REQ-189</summary>
    [Fact]
    public async Task Moved_guest_can_check_out_and_repeating_it_sends_nothing()
    {
        var code = (await RunAsync(service => service.CreateReservationAsync(Reservation("P101")))).BookingCode;
        await RunAsync(service => service.CheckInAsync(code, Supplement));
        await RunAsync(service => service.MoveRoomAsync(
            code, "P102", SourceRoomCondition.USED, false, "Khách yêu cầu đổi phòng"));

        await RunAsync(service => service.CheckOutAsync(code));
        var sent = _hotelOps.Sent.Count;
        var repeated = await RunAsync(service => service.CheckOutAsync(code));

        Assert.True(repeated.Idempotent);
        Assert.Equal(sent, _hotelOps.Sent.Count);
    }

    /// <summary>@ears .sdd/features/booking-simulator/SPEC.md#REQ-199</summary>
    [Theory]
    [InlineData(RoomStatus.DIRTY)]
    [InlineData(RoomStatus.OCCUPIED)]
    public async Task Stay_ended_on_hotelops_can_be_closed_locally_without_sending_anything(RoomStatus liveStatus)
    {
        var code = (await RunAsync(service => service.CreateReservationAsync(Reservation("P101")))).BookingCode;
        await RunAsync(service => service.CheckInAsync(code, Supplement));
        // HotelOps đã trả phòng; phòng có thể đang chờ dọn hoặc đã giao cho khách khác.
        _hotelOps.Change(9001, state => state with { Status = liveStatus, TurnoverNo = state.TurnoverNo + 1 });
        var sent = _hotelOps.Sent.Count;

        var closed = await RunAsync(service => service.CloseDepartedStayAsync(code));
        var repeated = await RunAsync(service => service.CloseDepartedStayAsync(code));

        Assert.Equal(BookingStatus.CHECKED_OUT, closed.Status);
        Assert.True(repeated.Idempotent);
        Assert.Equal(sent, _hotelOps.Sent.Count);
        await using var db = _database.NewContext();
        Assert.Equal(BookingStatus.CHECKED_OUT, (await db.Bookings.SingleAsync()).Status);
        var room = await db.Rooms.SingleAsync(r => r.HotelOpsRoomId == 9001);
        Assert.Equal((liveStatus, 2, (int?)null), (room.Status, room.TurnoverNo, room.CurrentBookingId));
        var record = await db.HotelOpsOperations.SingleAsync(o => o.Kind == HotelOpsOperationKind.CLOSE_LOCAL);
        Assert.Equal((HotelOpsOperationStatus.SUCCEEDED, "[]"), (record.Status, record.StepsJson));
    }

    /// <summary>@ears .sdd/features/booking-simulator/SPEC.md#REQ-199</summary>
    [Fact]
    public async Task Local_close_is_refused_while_hotelops_still_has_the_guest_or_is_unreachable()
    {
        var code = (await RunAsync(service => service.CreateReservationAsync(Reservation("P101")))).BookingCode;
        Assert.Equal(
            ErrorCodes.BookingStatusInvalid,
            await ErrorOf(service => service.CloseDepartedStayAsync(code)));
        await RunAsync(service => service.CheckInAsync(code, Supplement));

        Assert.Equal(ErrorCodes.RoomStateConflict, await ErrorOf(service => service.CloseDepartedStayAsync(code)));

        _hotelOps.Change(9001, state => state with { Status = RoomStatus.DIRTY, TurnoverNo = state.TurnoverNo + 1 });
        _hotelOps.Offline = true;
        Assert.Equal(ErrorCodes.HotelOpsUnreachable, await ErrorOf(service => service.CloseDepartedStayAsync(code)));

        await using var db = _database.NewContext();
        Assert.Equal(BookingStatus.IN_HOUSE, (await db.Bookings.SingleAsync()).Status);
    }

    private static readonly BookingExtras GuestInfo =
        new(GuestPhone: "0901234567", GuestIdNumber: "012345678901", AdultCount: 1, ChildCount: 0);

    private static readonly CheckInSupplement Supplement = new(GuestIdNumber: "012345678901");

    private static CreateReservationCommand Reservation(string roomCode) =>
        new(roomCode, Branch, "Nguyen Van A", null, Today, Today.AddDays(2), null, GuestInfo);

    private async Task SyncAsync()
    {
        await using var db = _database.NewContext();
        await Sync(db, new UnitOfWork(db)).SyncAsync(BaseUrl);
    }

    private HotelOpsSyncService Sync(BookingSimulatorDbContext db, IUnitOfWork unitOfWork) => new(
        _hotelOps, new RoomRepository(db), new BookingRepository(db), new HotelOpsOperationRepository(db),
        unitOfWork, new HotelOpsSyncState(), new SystemClock());

    /// <summary>Mỗi thao tác dùng DbContext riêng, giống một request.</summary>
    private async Task<T> RunAsync<T>(Func<BookingCommandService, Task<T>> action)
    {
        await using var db = _database.NewContext();
        var clock = new SystemClock();
        var ids = new GuidIdGenerator();
        var rooms = new RoomRepository(db);
        var bookings = new BookingRepository(db);
        var events = new BookingEventRepository(db);
        var settings = new IntegrationSettingRepository(db);
        var unitOfWork = new UnitOfWork(db);
        var factory = new OutboundEventFactory(ids);
        var codes = new BookingCodeGenerator(bookings, ids, clock);
        var rates = new RoomRateProvider(Options.Create(new RoomRateOptions
        {
            Rates = new Dictionary<string, decimal> { ["DEMO-STD"] = 500_000m },
        }));

        var service = new BookingCommandService(
            new CreateReservationHandler(rooms, bookings, events, factory, codes, rates, unitOfWork, clock),
            new CheckInHandler(bookings, rooms, events, factory, unitOfWork, clock),
            new WalkInHandler(rooms, bookings, events, factory, codes, rates, unitOfWork, clock),
            new CheckOutHandler(bookings, rooms, events, factory, unitOfWork, clock),
            new RoomMoveHandler(
                bookings, rooms, events, new RoomMoveHistoryRepository(db), settings, factory, unitOfWork, clock),
            new CancelBookingHandler(bookings, rooms, events, factory, unitOfWork, clock),
            settings,
            rooms,
            bookings,
            events,
            new HotelOpsOperationRepository(db),
            _hotelOps,
            Sync(db, unitOfWork),
            new HotelOpsGate(),
            unitOfWork,
            clock);

        return await action(service);
    }

    private async Task<string> ErrorOf<T>(Func<BookingCommandService, Task<T>> action)
    {
        var error = await Assert.ThrowsAsync<DomainRuleException>(() => RunAsync(action));
        return error.ErrorCode;
    }

    /// <summary>HotelOps giả: giữ trạng thái phòng và áp lệnh theo quy tắc chuyển trạng thái của HotelOps.</summary>
    private sealed class FakeHotelOps : IHotelOpsGateway
    {
        private readonly Dictionary<long, HotelOpsRoomState> _rooms = [];

        public List<HotelOpsCommand> Sent { get; } = [];

        /// <summary>Kết quả ép cho các lệnh kế tiếp; <c>Apply</c> cho biết HotelOps có đổi dữ liệu hay không.</summary>
        public Queue<(HotelOpsOutcome Outcome, string? Code, bool Apply)> NextResults { get; } = new();

        public bool Offline { get; set; }

        public bool IsConfigured => true;

        public void Add(long id, string code) => _rooms[id] = new HotelOpsRoomState(
            id, 413, Branch, "Chi nhánh Bùi Viện", code, 1, "Tầng 1", "DEMO-STD", "Phòng tiêu chuẩn", 2,
            RoomStatus.READY, false, 1, null);

        public void Change(long id, Func<HotelOpsRoomState, HotelOpsRoomState> change) =>
            _rooms[id] = change(_rooms[id]);

        public Task<HotelOpsSnapshot> ReadSnapshotAsync(string baseUrl, CancellationToken cancellationToken = default) =>
            Offline
                ? throw new HotelOpsUnavailableException("Không kết nối được HotelOps.")
                : Task.FromResult(new HotelOpsSnapshot(
                    [new HotelOpsBranch(413, Branch, "Chi nhánh Bùi Viện")],
                    _rooms.Values.Select(state => new HotelOpsRoom(state, "AAAAAAAAAAE=")).ToList(),
                    []));

        public Task<HotelOpsCommandResult> SendAsync(
            string baseUrl,
            HotelOpsCommand command,
            CancellationToken cancellationToken = default)
        {
            Sent.Add(command);
            var (outcome, code, apply) = NextResults.Count > 0
                ? NextResults.Dequeue()
                : (HotelOpsOutcome.SUCCESS, null, true);
            if (apply)
            {
                Apply(command);
            }

            return Task.FromResult(new HotelOpsCommandResult(outcome, code, null));
        }

        private void Apply(HotelOpsCommand command)
        {
            switch (command.Action)
            {
                case "reserve":
                    SetStatus(command.RoomId, RoomStatus.RESERVED);
                    break;
                case "cancel-reservation":
                    SetStatus(command.RoomId, RoomStatus.READY);
                    break;
                case "check-in":
                    SetStatus(command.RoomId, RoomStatus.OCCUPIED);
                    break;
                case "check-out":
                    Depart(command.RoomId);
                    break;
                case "move":
                    Depart(command.RoomId);
                    SetStatus(command.TargetRoomId!.Value, RoomStatus.OCCUPIED);
                    break;
            }
        }

        private void SetStatus(long id, RoomStatus status) => Change(id, state => state with { Status = status });

        private void Depart(long id) =>
            Change(id, state => state with { Status = RoomStatus.DIRTY, TurnoverNo = state.TurnoverNo + 1 });
    }
}
