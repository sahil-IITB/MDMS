using MDMS.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace MDMS.Infrastructure.Persistence.Configurations;

public sealed class MeterConfiguration : IEntityTypeConfiguration<Meter>
{
    public void Configure(EntityTypeBuilder<Meter> builder)
    {
        builder.HasKey(meter => meter.Id);
        builder.Property(meter => meter.MeterNumber).HasMaxLength(80).IsRequired();
        builder.HasIndex(meter => meter.MeterNumber).IsUnique();
        builder.HasOne(meter => meter.CustomerAccount)
            .WithMany(account => account.Meters)
            .HasForeignKey(meter => meter.CustomerAccountId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}
