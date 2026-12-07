using System.Text.Json;
using BookingSimulator.Api.Infra.Persistence;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;

namespace BookingSimulator.Api.Tests.Persistence;

/// <summary>
/// Diễn tập migration BookingInformation trên database tạm <c>BookingSimulatorDB_Test_{guid}</c>:
/// migrate tới RoomStatusV2, chèn dữ liệu cũ (khách giả), BACKUP COPY_ONLY, migrate lên mới nhất, kiểm tra
/// dữ liệu và backfill, rồi RESTORE WITH MOVE sang DB tạm thứ hai để kiểm tra rollback bằng restore.
/// Không chạm <c>BookingSimulatorDB</c>.
/// </summary>
public sealed class BookingInformationMigrationTests : IAsyncLifetime
{
    private const string TestDbPrefix = "BookingSimulatorDB_Test_";
    private const string PreviousMigration = "20261206021156_RoomStatusV2";
    private readonly string _suffix = Guid.NewGuid().ToString("N");
    private string _primaryName = string.Empty;
    private string _restoredName = string.Empty;
    private string _baseConnection = string.Empty;
    private string? _backupFile;

    public Task InitializeAsync()
    {
        _baseConnection = ReadBaseConnectionString();
        _primaryName = TestDbPrefix + _suffix;
        _restoredName = TestDbPrefix + "restored_" + _suffix;
        return Task.CompletedTask;
    }

    public async Task DisposeAsync()
    {
        SqlConnection.ClearAllPools();
        foreach (var name in new[] { _primaryName, _restoredName })
        {
            if (!name.StartsWith(TestDbPrefix, StringComparison.Ordinal))
            {
                continue;
            }

            await using var connection = await OpenAsync("master");
            await ExecuteAsync(
                connection,
                $"IF DB_ID(N'{name}') IS NOT NULL BEGIN ALTER DATABASE [{name}] SET SINGLE_USER WITH ROLLBACK IMMEDIATE; DROP DATABASE [{name}]; END");
        }

        if (_backupFile is not null && File.Exists(_backupFile))
        {
            File.Delete(_backupFile);
        }
    }

    [Fact]
    public async Task Migration_backfills_legacy_bookings_keeps_data_and_restore_returns_to_previous_schema()
    {
        await using (var db = NewContext(_primaryName))
        {
            await db.GetService<IMigrator>().MigrateAsync(PreviousMigration);
            await db.Database.ExecuteSqlRawAsync(
                "INSERT INTO [Rooms] ([RoomCode],[BranchCode],[Floor],[RoomTypeCode],[Capacity],[Status],[IsBlocked],[TurnoverNo],[LastStatusSource]) VALUES " +
                "(N'L1',N'HN',1,N'STD',3,N'OCCUPIED',0,1,N'SIMULATOR'),(N'L2',N'HN',1,N'STD',3,N'READY',0,1,N'SIMULATOR');" +
                "INSERT INTO [Bookings] ([BookingCode],[RoomId],[GuestName],[GuestCount],[CheckInDate],[CheckOutDate],[Status],[Source],[Note],[CreatedAt],[UpdatedAt]) " +
                "SELECT N'BK-LEGACY-1',[RoomId],N'Khach Gia',3,'2026-06-14','2026-06-16',N'IN_HOUSE',N'RESERVATION',N'ghi chu cu',SYSUTCDATETIME(),SYSUTCDATETIME() FROM [Rooms] WHERE [RoomCode]=N'L1';" +
                "INSERT INTO [BookingEvents] ([BookingId],[EventId],[Direction],[EventType],[RoomCode],[TurnoverNo],[Source],[Status],[Attempts],[Payload],[OccurredAt],[CreatedAt]) " +
                "SELECT [BookingId],N'EVT-LEGACY-1',N'OUTBOUND',N'CHECK_IN',N'L1',1,N'SIMULATOR',N'SENT',0,N'[]',SYSUTCDATETIME(),SYSUTCDATETIME() FROM [Bookings];" +
                "INSERT INTO [RoomMoveHistories] ([BookingId],[FromRoomId],[ToRoomId],[MovedAt]) " +
                "SELECT b.[BookingId],b.[RoomId],r.[RoomId],SYSUTCDATETIME() FROM [Bookings] b CROSS JOIN [Rooms] r WHERE r.[RoomCode]=N'L2';");
        }

        var before = await SnapshotAsync(_primaryName);
        Assert.Equal(new CountSnapshot(2, 1, 1, 1), before);

        await using (var master = await OpenAsync("master"))
        {
            _backupFile = Path.Combine(
                await ScalarAsync(master, "SELECT CAST(SERVERPROPERTY('InstanceDefaultBackupPath') AS nvarchar(260))"),
                $"{_primaryName}.bak");
            await ExecuteAsync(
                master,
                $"BACKUP DATABASE [{_primaryName}] TO DISK = N'{_backupFile}' WITH COPY_ONLY, CHECKSUM, INIT");
            await ExecuteAsync(master, $"RESTORE VERIFYONLY FROM DISK = N'{_backupFile}' WITH CHECKSUM");
        }

        await using (var db = NewContext(_primaryName))
        {
            await db.Database.MigrateAsync();
            Assert.Empty(await db.Database.GetPendingMigrationsAsync());
        }

        Assert.Equal(before, await SnapshotAsync(_primaryName));

        await using (var db = NewContext(_primaryName))
        {
            var row = await db.Database.SqlQueryRaw<LegacyRow>(
                "SELECT [GuestCount],[AdultCount],[ChildCount],[GuestPhone],[GuestEmail],[GuestIdNumber],[BookingChannel],[OtaReference]," +
                "CAST([ExpectedArrivalTime] AS nvarchar(20)) AS [ExpectedArrivalTime],CAST([ExpectedDepartureTime] AS nvarchar(20)) AS [ExpectedDepartureTime]," +
                "[NightlyRate],[ExpectedTotal],[DepositAmount],[ActualCheckInAt],[GuestName],[Note] FROM [Bookings]").SingleAsync();

            Assert.Equal(3, row.GuestCount);
            Assert.Equal(3, row.AdultCount);
            Assert.Equal(0, row.ChildCount);
            Assert.Null(row.GuestPhone);
            Assert.Null(row.GuestEmail);
            Assert.Null(row.GuestIdNumber);
            Assert.Null(row.BookingChannel);
            Assert.Null(row.OtaReference);
            Assert.Null(row.ExpectedArrivalTime);
            Assert.Null(row.ExpectedDepartureTime);
            Assert.Null(row.NightlyRate);
            Assert.Null(row.ExpectedTotal);
            Assert.Null(row.DepositAmount);
            Assert.Null(row.ActualCheckInAt);
            Assert.Equal("Khach Gia", row.GuestName);
            Assert.Equal("ghi chu cu", row.Note);

            // Model mới đọc được booking cũ.
            var booking = await db.Bookings.SingleAsync();
            Assert.Equal(3, booking.AdultCount);
            Assert.Null(booking.GuestIdNumber);
        }

        await using (var master = await OpenAsync("master"))
        {
            var files = await master.QueryLogicalFilesAsync(_backupFile!);
            var dataDir = await ScalarAsync(master, "SELECT CAST(SERVERPROPERTY('InstanceDefaultDataPath') AS nvarchar(260))");
            var moves = string.Join(", ", files.Select(file =>
                $"MOVE N'{file.Logical}' TO N'{Path.Combine(dataDir, _restoredName + (file.IsLog ? "_log.ldf" : ".mdf"))}'"));
            await ExecuteAsync(
                master,
                $"RESTORE DATABASE [{_restoredName}] FROM DISK = N'{_backupFile}' WITH CHECKSUM, {moves}");
        }

        Assert.Equal(before, await SnapshotAsync(_restoredName));
        await using var restored = NewContext(_restoredName);
        var pending = (await restored.Database.GetPendingMigrationsAsync()).ToList();
        Assert.Equal(
            new List<string> { "20261206034011_BookingInformation", "20261207074824_HotelOpsIntegration" },
            pending);
        Assert.Equal(
            0,
            await restored.Database.SqlQueryRaw<int>(
                    "SELECT COUNT(*) AS [Value] FROM sys.columns WHERE object_id = OBJECT_ID(N'Bookings') AND name IN (N'GuestPhone', N'AdultCount')")
                .SingleAsync());
    }

    private sealed record CountSnapshot(int Rooms, int Bookings, int BookingEvents, int RoomMoveHistories);

    private sealed record LegacyRow(
        int GuestCount,
        int AdultCount,
        int ChildCount,
        string? GuestPhone,
        string? GuestEmail,
        string? GuestIdNumber,
        string? BookingChannel,
        string? OtaReference,
        string? ExpectedArrivalTime,
        string? ExpectedDepartureTime,
        decimal? NightlyRate,
        decimal? ExpectedTotal,
        decimal? DepositAmount,
        DateTime? ActualCheckInAt,
        string GuestName,
        string? Note);

    private async Task<CountSnapshot> SnapshotAsync(string name)
    {
        await using var connection = await OpenAsync(name);
        return new CountSnapshot(
            int.Parse(await ScalarAsync(connection, "SELECT CAST(COUNT(*) AS nvarchar(20)) FROM [Rooms]")),
            int.Parse(await ScalarAsync(connection, "SELECT CAST(COUNT(*) AS nvarchar(20)) FROM [Bookings]")),
            int.Parse(await ScalarAsync(connection, "SELECT CAST(COUNT(*) AS nvarchar(20)) FROM [BookingEvents]")),
            int.Parse(await ScalarAsync(connection, "SELECT CAST(COUNT(*) AS nvarchar(20)) FROM [RoomMoveHistories]")));
    }

    private BookingSimulatorDbContext NewContext(string database) =>
        new(new DbContextOptionsBuilder<BookingSimulatorDbContext>()
            .UseSqlServer(new SqlConnectionStringBuilder(_baseConnection) { InitialCatalog = database }.ConnectionString)
            .Options);

    private async Task<SqlConnection> OpenAsync(string database)
    {
        var connection = new SqlConnection(
            new SqlConnectionStringBuilder(_baseConnection) { InitialCatalog = database }.ConnectionString);
        await connection.OpenAsync();
        return connection;
    }

    private static async Task ExecuteAsync(SqlConnection connection, string sql)
    {
        await using var command = connection.CreateCommand();
        command.CommandText = sql;
        command.CommandTimeout = 120;
        await command.ExecuteNonQueryAsync();
    }

    private static async Task<string> ScalarAsync(SqlConnection connection, string sql)
    {
        await using var command = connection.CreateCommand();
        command.CommandText = sql;
        return Convert.ToString(await command.ExecuteScalarAsync()) ?? string.Empty;
    }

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
}

internal static class SqlRestoreExtensions
{
    internal sealed record LogicalFile(string Logical, bool IsLog);

    internal static async Task<List<LogicalFile>> QueryLogicalFilesAsync(this SqlConnection connection, string backupFile)
    {
        await using var command = connection.CreateCommand();
        command.CommandText = $"RESTORE FILELISTONLY FROM DISK = N'{backupFile}'";
        var files = new List<LogicalFile>();
        await using var reader = await command.ExecuteReaderAsync();
        while (await reader.ReadAsync())
        {
            files.Add(new LogicalFile(reader.GetString(0), reader.GetString(2) == "L"));
        }

        return files;
    }
}
