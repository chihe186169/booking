using BookingSimulator.Api.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace BookingSimulator.Api.Infra.Persistence.Configurations;

public sealed class InboundReceiptConfiguration : IEntityTypeConfiguration<InboundReceipt>
{
    public void Configure(EntityTypeBuilder<InboundReceipt> builder)
    {
        builder.ToTable("InboundReceipts");
        builder.HasKey(receipt => receipt.EventId);

        builder.Property(receipt => receipt.EventId).HasMaxLength(64);
        builder.Property(receipt => receipt.RoomCode).HasMaxLength(16).IsRequired();
        builder.Property(receipt => receipt.AppliedStatus).HasConversion<string>().HasMaxLength(20).IsRequired();
        builder.Property(receipt => receipt.Inspection).HasConversion<string>().HasMaxLength(20).IsRequired();
    }
}
