using BookingSimulator.Api.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace BookingSimulator.Api.Infra.Persistence.Configurations;

public sealed class RoomConfiguration : IEntityTypeConfiguration<Room>
{
    public void Configure(EntityTypeBuilder<Room> builder)
    {
        builder.ToTable("Rooms");
        builder.HasKey(room => room.RoomId);

        builder.Property(room => room.RoomCode).HasMaxLength(16).IsRequired();
        builder.Property(room => room.BranchCode).HasMaxLength(16).IsRequired();
        builder.Property(room => room.RoomTypeCode).HasMaxLength(16).IsRequired();
        builder.Property(room => room.Status).HasConversion<string>().HasMaxLength(20).IsRequired();
        builder.Property(room => room.LastStatusSource).HasConversion<string>().HasMaxLength(20).IsRequired();
        builder.Property(room => room.RowVersion).IsRowVersion();

        builder.HasIndex(room => new { room.BranchCode, room.RoomCode }).IsUnique();
    }
}
