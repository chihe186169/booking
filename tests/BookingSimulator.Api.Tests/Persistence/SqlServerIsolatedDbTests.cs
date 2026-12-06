using System.Text.Json;
using BookingSimulator.Api.Domain;
using BookingSimulator.Api.Domain.Enums;
using BookingSimulator.Api.Infra.Configuration;
using BookingSimulator.Api.Infra.Persistence;
using BookingSimulator.Api.Infra.Persistence.Repositories;
using BookingSimulator.Api.Shared;
using BookingSimulator.Api.Shared.Errors;
using BookingSimulator.Api.UseCase.Bookings;
using BookingSimulator.Api.UseCase.Integration;
using BookingSimulator.Api.UseCase.Ports;
using BookingSimulator.Api.UseCase.Simulation;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;

namespace BookingSimulator.Api.Tests.Persistence;

/// <summary>
/// Kiểm thử trên SQL Server thật với database tạm <c>BookingSimulatorDB_Test_{guid}</c> (tạo mới, migrate,
/// seed, xóa sau khi chạy). Không chạm <c>BookingSimulatorDB</c> hay database HotelOps.
/// </summary>
public sealed class SqlServerIsolatedDbTests : IAsyncLifetime
{
    private const string TestDbPrefix = "BookingSimulatorDB_Test_";
    private const int Parallelism = 6;
    private string _connectionString = string.Empty;

    public async Task InitializeAsync()
    {
        var builder = new SqlConnectionStringBuilder(ReadBaseConnectionString())
        {
            InitialCatalog = TestDbPrefix + Guid.NewGuid().ToString("N"),
        };
        _connectionString = builder.ConnectionString;

        await using var db = NewContext();
        await db.Database.MigrateAsync();
        await SeedData.EnsureSeededAsync(db, new SystemClock());
    }

    public async Task DisposeAsync()
    {
        var builder = new SqlConnectionStringBuilder(_connectionString);
        var name = builder.InitialCatalog;
        if (!name.StartsWith(TestDbPrefix, StringComparison.Ordinal))
        {
            return;
        }

        SqlConnection.ClearAllPools();
        builder.InitialCatalog = "master";
        await using var connection = new SqlConnection(builder.ConnectionString);
        await connection.OpenAsync();
        await using var command = connection.CreateCommand();
        command.CommandText =
            $"IF DB_ID(N'{name}') IS NOT NULL BEGIN ALTER DATABASE [{name}] SET SINGLE_USER WITH ROLLBACK IMMEDIATE; DROP DATABASE [{name}]; END";
        await command.ExecuteNonQueryAsync();
    }

    [Fact]
    public async Task Parallel_reservations_on_same_room_create_exactly_one_booking()
    {
        var today = LocalTime.TodayLocal(DateTime.UtcNow);

        var outcomes = await RunParallelAsync(scope => scope.Reservation.ExecuteAsync(new CreateReservationCommand(
            "102", null, "Nguyen Van A", null, today, today.AddDays(2), null, GuestInfo)));

        Assert.Equal(1, outcomes.Count(o => o is null));
        Assert.All(outcomes.Where(o => o is not null), code => Assert.Contains(
            code, new[] { ErrorCodes.BookingOverlap, ErrorCodes.RoomNotReady, ErrorCodes.ConcurrencyConflict }));

        await using var db = NewContext();
        var booking = await db.Bookings.SingleAsync();
        var room = await db.Rooms.SingleAsync(r => r.RoomCode == "102");
        Assert.Equal(RoomStatus.RESERVED, room.Status);
        Assert.Equal(booking.BookingId, room.CurrentBookingId);
        Assert.Equal(1, await db.BookingEvents.CountAsync(e => e.Direction == EventDirection.OUTBOUND));
    }

    [Fact]
    public async Task Parallel_check_outs_increment_turnover_once_and_emit_one_event()
    {
        var code = await InHouseAsync("102");
        int turnoverBefore;
        await using (var db = NewContext())
        {
            turnoverBefore = (await db.Rooms.SingleAsync(r => r.RoomCode == "102")).TurnoverNo;
        }

        var outcomes = await RunParallelAsync(scope => scope.CheckOut.ExecuteAsync(code));

        Assert.Contains(outcomes, o => o is null);
        Assert.All(outcomes.Where(o => o is not null), c => Assert.Equal(ErrorCodes.ConcurrencyConflict, c));

        await using var verify = NewContext();
        var room = await verify.Rooms.SingleAsync(r => r.RoomCode == "102");
        Assert.Equal(RoomStatus.DIRTY, room.Status);
        Assert.Equal(turnoverBefore + 1, room.TurnoverNo);
        Assert.Null(room.CurrentBookingId);
        Assert.Equal(1, await verify.BookingEvents.CountAsync(e => e.EventType == BookingEventType.CHECK_OUT));
    }

    [Fact]
    public async Task Parallel_duplicate_inbound_event_is_applied_once()
    {
        var command = new InboundRoomStatusCommand(
            "evt-concurrent-1", DateTime.UtcNow, HotelDefaults.BranchCode, "103", RoomStatus.CLEANING, 1,
            false, InspectionResult.NOT_APPLICABLE, false, false, "{}");

        var outcomes = await RunParallelAsync(scope => scope.Inbound.ExecuteAsync(command));

        Assert.All(outcomes.Where(o => o is not null), c => Assert.Equal(ErrorCodes.ConcurrencyConflict, c));
        await using var db = NewContext();
        Assert.Equal(1, await db.BookingEvents.CountAsync(e => e.EventId == "evt-concurrent-1"));
        Assert.Equal(1, await db.InboundReceipts.CountAsync(r => r.EventId == "evt-concurrent-1"));
        Assert.Equal(RoomStatus.CLEANING, (await db.Rooms.SingleAsync(r => r.RoomCode == "103")).Status);
    }

    [Fact]
    public async Task Reset_restores_seed_but_keeps_hotelops_rooms()
    {
        await InHouseAsync("102");
        await using (var scope = new HandlerScope(NewContext()))
        {
            await scope.Inbound.ExecuteAsync(new InboundRoomStatusCommand(
                "evt-reset-1", DateTime.UtcNow, HotelDefaults.BranchCode, "103", RoomStatus.CLEANING, 1,
                false, InspectionResult.NOT_APPLICABLE, false, false, "{}"));
            await scope.Reset.ExecuteAsync(confirm: true);
        }

        await using var db = NewContext();
        Assert.Equal(0, await db.Bookings.CountAsync());
        Assert.Equal(0, await db.BookingEvents.CountAsync());
        var hotelOpsRoom = await db.Rooms.SingleAsync(r => r.RoomCode == "103");
        Assert.Equal(RoomStatus.CLEANING, hotelOpsRoom.Status);
        Assert.Equal(StatusSource.HOTELOPS, hotelOpsRoom.LastStatusSource);
        var resetRoom = await db.Rooms.SingleAsync(r => r.RoomCode == "102");
        Assert.Equal(RoomStatus.READY, resetRoom.Status);
        Assert.Null(resetRoom.CurrentBookingId);
    }

    [Fact]
    public async Task Reset_in_integrated_mode_is_rejected_and_keeps_data()
    {
        await InHouseAsync("102");
        await using (var db = NewContext())
        {
            var setting = await db.IntegrationSettings.SingleAsync();
            setting.Update(IntegrationMode.INTEGRATED, setting.HotelOpsBaseUrl, setting.ApiKeyRef, DateTime.UtcNow);
            await db.SaveChangesAsync();
        }

        await using (var scope = new HandlerScope(NewContext()))
        {
            var error = await Assert.ThrowsAsync<DomainRuleException>(() => scope.Reset.ExecuteAsync(confirm: true));
            Assert.Equal(ErrorCodes.ResetNotAllowed, error.ErrorCode);
        }

        await using var verify = NewContext();
        Assert.Equal(1, await verify.Bookings.CountAsync());
        Assert.Equal(RoomStatus.OCCUPIED, (await verify.Rooms.SingleAsync(r => r.RoomCode == "102")).Status);
    }

    private static readonly BookingExtras GuestInfo = new(GuestPhone: "0901234567", AdultCount: 1, ChildCount: 0);

    private async Task<string> InHouseAsync(string roomCode)
    {
        var today = LocalTime.TodayLocal(DateTime.UtcNow);
        await using var scope = new HandlerScope(NewContext());
        var reservation = await scope.Reservation.ExecuteAsync(new CreateReservationCommand(
            roomCode, null, "Nguyen Van A", null, today, today.AddDays(2), null, GuestInfo));
        await scope.CheckIn.ExecuteAsync(reservation.BookingCode, new CheckInSupplement(GuestIdNumber: "012345678901"));
        return reservation.BookingCode;
    }

    /// <summary>Mỗi request song song có DbContext riêng; trả null khi thành công, mã lỗi nghiệp vụ khi bị từ chối.</summary>
    private async Task<string?[]> RunParallelAsync(Func<HandlerScope, Task> action)
    {
        using var start = new ManualResetEventSlim(false);
        var tasks = Enumerable.Range(0, Parallelism).Select(_ => Task.Run(async () =>
        {
            await using var scope = new HandlerScope(NewContext());
            start.Wait();
            try
            {
                await action(scope);
                return (string?)null;
            }
            catch (DomainRuleException ex)
            {
                return ex.ErrorCode;
            }
        })).ToArray();
        start.Set();
        return await Task.WhenAll(tasks);
    }

    private BookingSimulatorDbContext NewContext() =>
        new(new DbContextOptionsBuilder<BookingSimulatorDbContext>().UseSqlServer(_connectionString).Options);

    private static string ReadBaseConnectionString()
    {
        var dir = new DirectoryInfo(AppContext.BaseDirectory);
        while (dir is not null && !File.Exists(Path.Combine(dir.FullName, "BookingSimulator.slnx")))
        {
            dir = dir.Parent;
        }

        var path = Path.Combine(dir?.FullName ?? throw new InvalidOperationException("Không tìm thấy repository root."),
            "src", "BookingSimulator.Api", "appsettings.json");
        using var json = JsonDocument.Parse(File.ReadAllText(path));
        return json.RootElement.GetProperty("ConnectionStrings").GetProperty("BookingSimulator").GetString()!;
    }

    private sealed class HandlerScope(BookingSimulatorDbContext db) : IAsyncDisposable
    {
        private readonly IClock _clock = new SystemClock();
        private readonly GuidIdGenerator _ids = new();
        private readonly RoomRepository _rooms = new(db);
        private readonly BookingRepository _bookings = new(db);
        private readonly BookingEventRepository _events = new(db);
        private readonly UnitOfWork _unitOfWork = new(db);

        private static readonly IRoomRateProvider Rates = new RoomRateProvider(Options.Create(new RoomRateOptions
        {
            Rates = new Dictionary<string, decimal> { ["STD"] = 500_000m, ["SUP"] = 750_000m, ["DLX"] = 1_000_000m },
        }));

        private OutboundEventFactory EventFactory => new(_ids);

        public CreateReservationHandler Reservation => new(
            _rooms, _bookings, _events, EventFactory, new BookingCodeGenerator(_bookings, _ids, _clock), Rates, _unitOfWork, _clock);

        public CheckInHandler CheckIn => new(_bookings, _rooms, _events, EventFactory, _unitOfWork, _clock);

        public CheckOutHandler CheckOut => new(_bookings, _rooms, _events, EventFactory, _unitOfWork, _clock);

        public ApplyInboundRoomStatusHandler Inbound => new(_rooms, new InboundReceiptRepository(db), _events, _unitOfWork, _clock);

        public ResetSimulationHandler Reset => new(new SimulationResetStore(db), new IntegrationSettingRepository(db));

        public ValueTask DisposeAsync() => db.DisposeAsync();
    }
}
