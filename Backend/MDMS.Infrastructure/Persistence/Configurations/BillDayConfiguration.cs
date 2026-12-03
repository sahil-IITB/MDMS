using MDMS.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace MDMS.Infrastructure.Persistence.Configurations;

public sealed class BillDayConfiguration : IEntityTypeConfiguration<BillDay>
{
    public void Configure(EntityTypeBuilder<BillDay> builder)
    {
        builder.ToTable("BillDailyReadings");
        builder.HasKey(day => day.Id);

        builder.Property(day => day.ReadingKwh)
            .HasPrecision(14, 3)
            .IsRequired();
        builder.Property(day => day.ConsumptionKwh)
            .HasPrecision(14, 3)
            .IsRequired();
        builder.Property(day => day.Cost)
            .HasPrecision(12, 2)
            .IsRequired();

        builder.HasIndex(day => new { day.BillId, day.ReadingDate })
            .HasDatabaseName("IX_BillDailyReadings_BillId_ReadingDate")
            .IsUnique();
        builder.HasOne<Bill>()
            .WithMany()
            .HasForeignKey(day => day.BillId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}
