using MDMS.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace MDMS.Infrastructure.Persistence.Configurations;

public sealed class MeterReadingConfiguration : IEntityTypeConfiguration<MeterReading>
{
    public void Configure(EntityTypeBuilder<MeterReading> builder)
    {
        builder.HasKey(reading => reading.Id);
        builder.Property(reading => reading.ReadingKwh).HasPrecision(14, 3);
        builder.Property(reading => reading.ConsumptionKwh).HasPrecision(12, 3);
        builder.Property(reading => reading.Notes).HasMaxLength(300).IsRequired();
        builder.Property(reading => reading.Signal).HasMaxLength(24).IsRequired();
        builder.HasIndex(reading => new { reading.MeterId, reading.RecordedAt }).IsUnique();
        builder.HasOne(reading => reading.Meter)
            .WithMany(meter => meter.Readings)
            .HasForeignKey(reading => reading.MeterId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}
