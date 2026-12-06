using BookingSimulator.Api.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace BookingSimulator.Api.Infra.Persistence.Configurations;

public sealed class IntegrationSettingConfiguration : IEntityTypeConfiguration<IntegrationSetting>
{
    public void Configure(EntityTypeBuilder<IntegrationSetting> builder)
    {
        builder.ToTable("IntegrationSettings");
        builder.HasKey(setting => setting.IntegrationSettingId);

        builder.Property(setting => setting.Mode).HasConversion<string>().HasMaxLength(20).IsRequired();
        builder.Property(setting => setting.HotelOpsBaseUrl).HasMaxLength(300).IsRequired();
        builder.Property(setting => setting.ApiKeyRef).HasMaxLength(120).IsRequired();
    }
}
