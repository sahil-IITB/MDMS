using MDMS.Domain.Entities;
using MDMS.Infrastructure.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace MDMS.Infrastructure.Persistence.Configurations;

public sealed class ZoneConfiguration : IEntityTypeConfiguration<Zone>
{
    public void Configure(EntityTypeBuilder<Zone> builder)
    {
        builder.HasKey(zone => zone.Id);
        builder.Property(zone => zone.Name).HasMaxLength(160).IsRequired();
        builder.Property(zone => zone.Code).HasMaxLength(40).IsRequired();
        builder.Property(zone => zone.Region).HasMaxLength(160).IsRequired();
        builder.Property(zone => zone.SyncInterval).HasMaxLength(40).IsRequired();
        builder.Property(zone => zone.MaintenanceWindow).HasMaxLength(80).IsRequired();
        builder.HasIndex(zone => zone.AdministratorUserId).IsUnique();
        builder.HasIndex(zone => zone.Code).IsUnique();
        builder.HasOne<ApplicationUser>()
            .WithMany()
            .HasForeignKey(zone => zone.AdministratorUserId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}

public sealed class ZoneServiceAreaConfiguration : IEntityTypeConfiguration<ZoneServiceArea>
{
    public void Configure(EntityTypeBuilder<ZoneServiceArea> builder)
    {
        builder.HasKey(area => area.Id);
        builder.Property(area => area.Name).HasMaxLength(160).IsRequired();
        builder.HasIndex(area => new { area.ZoneId, area.Name }).IsUnique();
        builder.HasOne(area => area.Zone)
            .WithMany(zone => zone.ServiceAreas)
            .HasForeignKey(area => area.ZoneId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}

public sealed class ZoneAlertConfiguration : IEntityTypeConfiguration<ZoneAlert>
{
    public void Configure(EntityTypeBuilder<ZoneAlert> builder)
    {
        builder.HasKey(alert => alert.Id);
        builder.Property(alert => alert.Title).HasMaxLength(180).IsRequired();
        builder.Property(alert => alert.Detail).HasMaxLength(1200).IsRequired();
        builder.Property(alert => alert.MeterNumber).HasMaxLength(80).IsRequired();
        builder.Property(alert => alert.Location).HasMaxLength(160).IsRequired();
        builder.Property(alert => alert.Severity).HasMaxLength(24).IsRequired();
        builder.Property(alert => alert.Status).HasMaxLength(24).IsRequired();
        builder.HasIndex(alert => new { alert.ZoneId, alert.Status });
        builder.HasOne(alert => alert.Zone)
            .WithMany(zone => zone.Alerts)
            .HasForeignKey(alert => alert.ZoneId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}

public sealed class ZoneMeterOperationConfiguration : IEntityTypeConfiguration<ZoneMeterOperation>
{
    public void Configure(EntityTypeBuilder<ZoneMeterOperation> builder)
    {
        builder.HasKey(operation => operation.Id);
        builder.Property(operation => operation.Type).HasMaxLength(40).IsRequired();
        builder.Property(operation => operation.Status).HasMaxLength(24).IsRequired();
        builder.HasIndex(operation => new { operation.ZoneId, operation.CreatedAt });
        builder.HasOne(operation => operation.Zone)
            .WithMany(zone => zone.MeterOperations)
            .HasForeignKey(operation => operation.ZoneId)
            .OnDelete(DeleteBehavior.Cascade);
        builder.HasOne(operation => operation.Meter)
            .WithMany()
            .HasForeignKey(operation => operation.MeterId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}

public sealed class ZoneTeamMemberConfiguration : IEntityTypeConfiguration<ZoneTeamMember>
{
    public void Configure(EntityTypeBuilder<ZoneTeamMember> builder)
    {
        builder.HasKey(member => member.Id);
        builder.Property(member => member.Name).HasMaxLength(160).IsRequired();
        builder.Property(member => member.Email).HasMaxLength(256).IsRequired();
        builder.Property(member => member.Phone).HasMaxLength(40).IsRequired();
        builder.Property(member => member.Role).HasMaxLength(40).IsRequired();
        builder.Property(member => member.Status).HasMaxLength(24).IsRequired();
        builder.HasIndex(member => new { member.ZoneId, member.Email }).IsUnique();
        builder.HasIndex(member => member.ApplicationUserId).IsUnique();
        builder.HasOne(member => member.Zone)
            .WithMany(zone => zone.TeamMembers)
            .HasForeignKey(member => member.ZoneId)
            .OnDelete(DeleteBehavior.Cascade);
        builder.HasOne<ApplicationUser>()
            .WithMany()
            .HasForeignKey(member => member.ApplicationUserId)
            .OnDelete(DeleteBehavior.SetNull);
    }
}
