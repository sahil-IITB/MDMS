using MDMS.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace MDMS.Infrastructure.Persistence.Configurations;

public sealed class BillDailyReadingConfiguration : IEntityTypeConfiguration<BillDailyReading>
{
    public void Configure(EntityTypeBuilder<BillDailyReading> builder)
    {
        builder.HasKey(reading => reading.Id);
        builder.Property(reading => reading.ReadingKwh).HasPrecision(14, 3);
        builder.Property(reading => reading.ConsumptionKwh).HasPrecision(12, 3);
        builder.Property(reading => reading.Cost).HasPrecision(12, 2);
        builder.HasIndex(reading => new { reading.BillId, reading.ReadingDate }).IsUnique();
        builder.HasOne(reading => reading.Bill)
            .WithMany(bill => bill.DailyReadings)
            .HasForeignKey(reading => reading.BillId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}
