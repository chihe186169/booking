using System.Text.Json;
using BookingSimulator.Api.Infra.Persistence;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;

namespace BookingSimulator.Api.Tests.Persistence;

/// <summary>
/// Diễn tập migration RoomStatusV2 trên database tạm <c>BookingSimulatorDB_Test_{guid}</c>:
/// migrate tới schema trước đó, chèn phòng AVAILABLE/READY/OCCUPIED, migrate lên mới nhất và kiểm tra ánh xạ.
/// Không chạm <c>BookingSimulatorDB</c>.
/// </summary>
public sealed class RoomStatusMigrationTests : IAsyncLifetime
{
    private const string TestDbPrefix = "BookingSimulatorDB_Test_";
    private const string PreviousMigration = "20261205182000_AlignBookingEventsForInbound";
    private string _connectionString = string.Empty;

    public Task InitializeAsync()
    {
        _connectionString = new SqlConnectionStringBuilder(ReadBaseConnectionString())
        {
            InitialCatalog = TestDbPrefix + Guid.NewGuid().ToString("N"),
        }.ConnectionString;
        return Task.CompletedTask;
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
    public async Task Migration_maps_available_to_dirty_and_keeps_other_statuses()
    {
        await using (var db = NewContext())
        {
            await db.GetService<IMigrator>().MigrateAsync(PreviousMigration);
            await db.Database.ExecuteSqlRawAsync(
                "INSERT INTO [Rooms] ([RoomCode],[BranchCode],[Floor],[RoomTypeCode],[Capacity],[Status],[IsBlocked],[TurnoverNo],[LastStatusSource]) VALUES " +
                "(N'A1',N'HN',1,N'STD',2,N'AVAILABLE',0,0,N'SIMULATOR')," +
                "(N'A2',N'HN',1,N'STD',2,N'AVAILABLE',1,3,N'SIMULATOR')," +
                "(N'R1',N'HN',1,N'STD',2,N'READY',0,0,N'SIMULATOR')," +
                "(N'O1',N'HN',1,N'STD',2,N'OCCUPIED',0,1,N'SIMULATOR');");
        }

        await using (var db = NewContext())
        {
            await db.Database.MigrateAsync();
            Assert.Empty(await db.Database.GetPendingMigrationsAsync());

            var statuses = await db.Database
                .SqlQueryRaw<RoomRow>("SELECT [RoomCode], [Status], [IsBlocked], [TurnoverNo] FROM [Rooms]")
                .ToDictionaryAsync(r => r.RoomCode);

            Assert.Equal("DIRTY", statuses["A1"].Status);
            Assert.Equal("DIRTY", statuses["A2"].Status);
            Assert.True(statuses["A2"].IsBlocked);
            Assert.Equal(3, statuses["A2"].TurnoverNo);
            Assert.Equal("READY", statuses["R1"].Status);
            Assert.Equal("OCCUPIED", statuses["O1"].Status);
            Assert.DoesNotContain(statuses.Values, r => r.Status == "AVAILABLE");

            // Model mới đọc được mọi dòng sau migration (không còn giá trị enum lạ).
            Assert.Equal(4, await db.Rooms.CountAsync());
        }
    }

    private sealed record RoomRow(string RoomCode, string Status, bool IsBlocked, int TurnoverNo);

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
}
