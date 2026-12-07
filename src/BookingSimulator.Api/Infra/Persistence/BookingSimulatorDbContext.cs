using BookingSimulator.Api.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace BookingSimulator.Api.Infra.Persistence;

public sealed class BookingSimulatorDbContext(DbContextOptions<BookingSimulatorDbContext> options)
    : DbContext(options)
{
    public DbSet<Room> Rooms => Set<Room>();

    public DbSet<Booking> Bookings => Set<Booking>();

    public DbSet<BookingEvent> BookingEvents => Set<BookingEvent>();

    public DbSet<RoomMoveHistory> RoomMoveHistories => Set<RoomMoveHistory>();

    public DbSet<InboundReceipt> InboundReceipts => Set<InboundReceipt>();

    public DbSet<IntegrationSetting> IntegrationSettings => Set<IntegrationSetting>();

    public DbSet<HotelOpsOperation> HotelOpsOperations => Set<HotelOpsOperation>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(BookingSimulatorDbContext).Assembly);
    }
}
