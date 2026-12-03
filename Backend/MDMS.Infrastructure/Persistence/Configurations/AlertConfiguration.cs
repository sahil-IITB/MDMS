using MDMS.Domain.Entities;
using MDMS.Infrastructure.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace MDMS.Infrastructure.Persistence.Configurations;

public sealed class AlertConfiguration : IEntityTypeConfiguration<Alert>
{
    public void Configure(EntityTypeBuilder<Alert> builder)
    {
        builder.ToTable("Alerts");
        builder.HasKey(alert => alert.Id);

        builder.Property(alert => alert.AlertCode)
            .HasMaxLength(64)
            .IsRequired();
        builder.Property(alert => alert.Type)
            .HasMaxLength(80)
            .IsRequired();
        builder.Property(alert => alert.Message)
            .HasMaxLength(500)
            .IsRequired();
        builder.Property(alert => alert.Severity)
            .HasConversion<string>()
            .HasMaxLength(20)
            .IsRequired();
        builder.Property(alert => alert.Status)
            .HasConversion<string>()
            .HasMaxLength(20)
            .IsRequired();
        builder.Property(alert => alert.CreatedAt)
            .HasDefaultValueSql("CURRENT_TIMESTAMP");

        builder.HasIndex(alert => alert.AlertCode)
            .IsUnique();
        builder.HasIndex(alert => new { alert.ZoneId, alert.CreatedAt });
        builder.HasIndex(alert => new { alert.Severity, alert.Status });

        builder.HasOne<Zone>()
            .WithMany()
            .HasForeignKey(alert => alert.ZoneId)
            .OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<Meter>()
            .WithMany()
            .HasForeignKey(alert => alert.MeterId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}
