using BookingSimulator.Api.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace BookingSimulator.Api.Infra.Persistence.Configurations;

public sealed class HotelOpsOperationConfiguration : IEntityTypeConfiguration<HotelOpsOperation>
{
    public void Configure(EntityTypeBuilder<HotelOpsOperation> builder)
    {
        builder.ToTable("HotelOpsOperations");
        builder.HasKey(operation => operation.OperationId);
        builder.Property(operation => operation.OperationId).ValueGeneratedNever();
        builder.Property(operation => operation.Kind).HasConversion<string>().HasMaxLength(20).IsRequired();
        builder.Property(operation => operation.Status).HasConversion<string>().HasMaxLength(20).IsRequired();
        builder.Property(operation => operation.BookingCode).HasMaxLength(32);
        builder.Property(operation => operation.BranchCode).HasMaxLength(16).IsRequired();
        builder.Property(operation => operation.RoomCode).HasMaxLength(16).IsRequired();
        builder.Property(operation => operation.TargetRoomCode).HasMaxLength(16);
        builder.Property(operation => operation.CommandJson).IsRequired();
        builder.Property(operation => operation.StepsJson).IsRequired();
        builder.Property(operation => operation.LastError).HasMaxLength(1000);
        builder.HasIndex(operation => new { operation.Status, operation.CreatedAt });
    }
}
