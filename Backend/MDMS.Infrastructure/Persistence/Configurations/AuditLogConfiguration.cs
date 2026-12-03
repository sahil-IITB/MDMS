using MDMS.Domain.Entities;
using MDMS.Domain.Enums;
using MDMS.Infrastructure.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace MDMS.Infrastructure.Persistence.Configurations;

public sealed class AuditLogConfiguration : IEntityTypeConfiguration<AuditLog>
{
    public void Configure(EntityTypeBuilder<AuditLog> builder)
    {
        builder.ToTable("AuditLogs");
        builder.HasKey(log => log.Id);

        builder.Property(log => log.LogCode)
            .HasMaxLength(64)
            .IsRequired();
        builder.Property(log => log.UserDisplayName)
            .HasMaxLength(150)
            .IsRequired();
        builder.Property(log => log.Action)
            .HasMaxLength(120)
            .IsRequired();
        builder.Property(log => log.Resource)
            .HasMaxLength(160)
            .IsRequired();
        builder.Property(log => log.Status)
            .HasConversion<string>()
            .HasMaxLength(20)
            .IsRequired();
        builder.Property(log => log.Timestamp)
            .HasDefaultValueSql("CURRENT_TIMESTAMP");

        builder.HasIndex(log => log.LogCode)
            .IsUnique();
        builder.HasIndex(log => log.Timestamp);
        builder.HasIndex(log => new { log.UserId, log.Status, log.Timestamp });

        builder.HasOne<ApplicationUser>()
            .WithMany()
            .HasForeignKey(log => log.UserId)
            .OnDelete(DeleteBehavior.SetNull);
    }
}
