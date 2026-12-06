using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

namespace BookingSimulator.Api.Infra.Persistence;

/// <summary>
/// Dùng cho lệnh EF Core design-time (tạo migration). Runtime dùng cấu hình trong Program.cs.
/// </summary>
public sealed class BookingSimulatorDbContextFactory : IDesignTimeDbContextFactory<BookingSimulatorDbContext>
{
    private const string DesignTimeConnectionString =
        "Server=localhost,1433;Database=BookingSimulatorDB;Trusted_Connection=True;TrustServerCertificate=True";

    public BookingSimulatorDbContext CreateDbContext(string[] args)
    {
        var options = new DbContextOptionsBuilder<BookingSimulatorDbContext>()
            .UseSqlServer(DesignTimeConnectionString)
            .Options;

        return new BookingSimulatorDbContext(options);
    }
}
