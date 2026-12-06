using BookingSimulator.Api.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace BookingSimulator.Api.Infra.Persistence.Configurations;

public sealed class RoomMoveHistoryConfiguration : IEntityTypeConfiguration<RoomMoveHistory>
{
    public void Configure(EntityTypeBuilder<RoomMoveHistory> builder)
    {
        builder.ToTable("RoomMoveHistories");
        builder.HasKey(history => history.RoomMoveHistoryId);

        builder.HasIndex(history => history.BookingId);

        builder.Property(history => history.SourceRoomCondition).HasConversion<string>().HasMaxLength(30);
        builder.Property(history => history.SourceStatusAfter).HasConversion<string>().HasMaxLength(30);
        builder.Property(history => history.Reason).HasMaxLength(500);
    }
}
