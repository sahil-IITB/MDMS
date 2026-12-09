using MDMS.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace MDMS.Infrastructure.Persistence.Configurations;

public sealed class BulkCommandConfiguration : IEntityTypeConfiguration<BulkCommandRequest>, IEntityTypeConfiguration<MeterCommand>
{
    public void Configure(EntityTypeBuilder<BulkCommandRequest> builder)
    {
        builder.Property(item => item.Type).HasConversion<string>().HasMaxLength(30);
        builder.HasIndex(item => item.CreatedAt);
    }

    public void Configure(EntityTypeBuilder<MeterCommand> builder)
    {
        builder.Property(item => item.Status).HasConversion<string>().HasMaxLength(20);
        builder.Property(item => item.Result).HasMaxLength(500);
        builder.HasIndex(item => new { item.BulkCommandRequestId, item.MeterId }).IsUnique();
        builder.HasOne(item => item.Meter).WithMany().OnDelete(DeleteBehavior.Restrict);
    }
}
