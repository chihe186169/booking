using BookingSimulator.Api.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace BookingSimulator.Api.Infra.Persistence.Configurations;

public sealed class BookingEventConfiguration : IEntityTypeConfiguration<BookingEvent>
{
    public void Configure(EntityTypeBuilder<BookingEvent> builder)
    {
        builder.ToTable("BookingEvents");
        builder.HasKey(bookingEvent => bookingEvent.BookingEventId);

        builder.Property(bookingEvent => bookingEvent.EventId).HasMaxLength(64).IsRequired();
        builder.Property(bookingEvent => bookingEvent.EventType).HasConversion<string>().HasMaxLength(20).IsRequired();
        builder.Property(bookingEvent => bookingEvent.Direction).HasConversion<string>().HasMaxLength(20).IsRequired();
        builder.Property(bookingEvent => bookingEvent.Status).HasConversion<string>().HasMaxLength(20).IsRequired();
        builder.Property(bookingEvent => bookingEvent.RoomCode).HasMaxLength(20).IsRequired();
        builder.Property(bookingEvent => bookingEvent.Source).HasConversion<string>().HasMaxLength(20).IsRequired();
        builder.Property(bookingEvent => bookingEvent.Payload).IsRequired();
        builder.Property(bookingEvent => bookingEvent.LastError).HasMaxLength(1000);

        builder.HasIndex(bookingEvent => new { bookingEvent.EventId, bookingEvent.Direction }).IsUnique();
        builder.HasIndex(bookingEvent => new { bookingEvent.BookingId, bookingEvent.CreatedAt });
    }
}
