using MDMS.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace MDMS.Infrastructure.Persistence.Configurations;

public sealed class ZoneSettingsConfiguration : IEntityTypeConfiguration<ZoneSettings>
{
    public void Configure(EntityTypeBuilder<ZoneSettings> builder)
    {
        builder.ToTable("ZoneSettings");
        builder.HasKey(settings => settings.ZoneId);

        builder.Property(settings => settings.HighConsumptionThresholdKwh)
            .HasPrecision(14, 3)
            .IsRequired();
        builder.Property(settings => settings.LowConsumptionThresholdKwh)
            .HasPrecision(14, 3)
            .IsRequired();
        builder.Property(settings => settings.AbnormalReadingFrequencyMinutes)
            .IsRequired();
        builder.Property(settings => settings.InactiveMeterDurationHours)
            .IsRequired();

        builder.HasOne<Zone>()
            .WithOne()
            .HasForeignKey<ZoneSettings>(settings => settings.ZoneId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}
