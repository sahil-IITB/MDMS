using MDMS.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace MDMS.Infrastructure.Persistence.Configurations;

public sealed class MeterConfiguration : IEntityTypeConfiguration<Meter>
{
    public void Configure(EntityTypeBuilder<Meter> builder)
    {
        builder.ToTable("Meters");
        builder.HasKey(meter => meter.Id);

        builder.Property(meter => meter.MeterNumber)
            .HasMaxLength(80)
            .IsRequired();
        builder.Property(meter => meter.CustomerName)
            .HasMaxLength(160)
            .IsRequired();
        builder.Property(meter => meter.CustomerEmail)
            .HasMaxLength(256)
            .IsRequired();
        builder.Property(meter => meter.ServiceAddress)
            .HasMaxLength(300)
            .IsRequired();
        builder.Property(meter => meter.MeterType)
            .HasMaxLength(40)
            .IsRequired();
        builder.Property(meter => meter.Status)
            .HasConversion<string>()
            .HasMaxLength(20)
            .IsRequired();
        builder.Property(meter => meter.TariffPlan)
            .HasMaxLength(120)
            .IsRequired();
        builder.Property(meter => meter.MonthlyUsageKwh).HasPrecision(14, 3);
        builder.Property(meter => meter.LastReadingKwh).HasPrecision(14, 3);
        builder.Property(meter => meter.Address)
            .HasMaxLength(250)
            .IsRequired(false);
        builder.Property(meter => meter.Tariff)
            .HasMaxLength(60)
            .IsRequired(false);

        builder.HasIndex(meter => meter.MeterNumber)
            .HasDatabaseName("IX_Meters_MeterNumber")
            .IsUnique();
        builder.HasIndex(meter => meter.CustomerAccountId)
            .HasDatabaseName("IX_Meters_CustomerAccountId");
        builder.HasOne(meter => meter.CustomerAccount)
            .WithMany(account => account.Meters)
            .HasForeignKey(meter => meter.CustomerAccountId)
            .OnDelete(DeleteBehavior.SetNull);
        builder.HasOne(meter => meter.Zone)
            .WithMany(zone => zone.Meters)
            .HasForeignKey(meter => meter.ZoneId)
            .OnDelete(DeleteBehavior.SetNull);
    }
}
