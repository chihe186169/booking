using BookingSimulator.Api.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace BookingSimulator.Api.Infra.Persistence.Configurations;

public sealed class BookingConfiguration : IEntityTypeConfiguration<Booking>
{
    public void Configure(EntityTypeBuilder<Booking> builder)
    {
        builder.ToTable("Bookings");
        builder.HasKey(booking => booking.BookingId);

        builder.Property(booking => booking.BookingCode).HasMaxLength(32).IsRequired();
        builder.Property(booking => booking.GuestName).HasMaxLength(120).IsRequired();
        builder.Property(booking => booking.Status).HasConversion<string>().HasMaxLength(20).IsRequired();
        builder.Property(booking => booking.Source).HasConversion<string>().HasMaxLength(20).IsRequired();
        builder.Property(booking => booking.Note).HasMaxLength(500);
        builder.Property(booking => booking.GuestPhone).HasMaxLength(20);
        builder.Property(booking => booking.GuestEmail).HasMaxLength(254);
        builder.Property(booking => booking.GuestIdNumber).HasMaxLength(30);
        builder.Property(booking => booking.BookingChannel).HasConversion<string>().HasMaxLength(20);
        builder.Property(booking => booking.OtaReference).HasMaxLength(50);
        builder.Property(booking => booking.NightlyRate).HasColumnType("decimal(18,2)");
        builder.Property(booking => booking.ExpectedTotal).HasColumnType("decimal(18,2)");
        builder.Property(booking => booking.DepositAmount).HasColumnType("decimal(18,2)");
        builder.Property(booking => booking.ExpectedArrivalTime).HasColumnType("time");
        builder.Property(booking => booking.ExpectedDepartureTime).HasColumnType("time");

        builder.HasIndex(booking => booking.BookingCode).IsUnique();
        builder.HasIndex(booking => new { booking.RoomId, booking.CheckInDate, booking.CheckOutDate });
    }
}
