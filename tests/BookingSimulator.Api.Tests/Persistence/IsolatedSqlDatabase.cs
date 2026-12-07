using System.Text.Json;
using BookingSimulator.Api.Infra.Persistence;
using BookingSimulator.Api.Shared;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;

namespace BookingSimulator.Api.Tests.Persistence;

/// <summary>
/// Database tạm <c>BookingSimulatorDB_Test_{guid}</c> trên SQL Server thật: tạo mới, migrate, seed, xóa sau khi
/// dùng. Không chạm <c>BookingSimulatorDB</c> hay database HotelOps.
/// </summary>
internal sealed class IsolatedSqlDatabase
{
    private const string Prefix = "BookingSimulatorDB_Test_";

    private readonly string _connectionString = new SqlConnectionStringBuilder(ReadBaseConnectionString())
    {
        InitialCatalog = Prefix + Guid.NewGuid().ToString("N"),
    }.ConnectionString;

    public BookingSimulatorDbContext NewContext() =>
        new(new DbContextOptionsBuilder<BookingSimulatorDbContext>().UseSqlServer(_connectionString).Options);

    public async Task CreateAsync()
    {
        await using var db = NewContext();
        await db.Database.MigrateAsync();
        await SeedData.EnsureSeededAsync(db, new SystemClock());
    }

    public async Task DropAsync()
    {
        var builder = new SqlConnectionStringBuilder(_connectionString);
        var name = builder.InitialCatalog;
        if (!name.StartsWith(Prefix, StringComparison.Ordinal))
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
