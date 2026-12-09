using MDMS.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace MDMS.Infrastructure.Persistence.Configurations;

public sealed class ConsumptionAlertConfiguration : IEntityTypeConfiguration<ConsumptionAlert>
{
    public void Configure(EntityTypeBuilder<ConsumptionAlert> builder)
    {
        builder.Property(item => item.MeterNumber).HasMaxLength(80);
        builder.Property(item => item.ConsumptionKwh).HasPrecision(16, 4);
        builder.Property(item => item.ThresholdKwh).HasPrecision(16, 4);
        builder.HasIndex(item => new { item.CustomerAccountId, item.CreatedAt });
        builder.HasIndex(item => new { item.ZoneId, item.CreatedAt });
        builder.HasOne<CustomerAccount>().WithMany().HasForeignKey(item => item.CustomerAccountId);
    }
}
