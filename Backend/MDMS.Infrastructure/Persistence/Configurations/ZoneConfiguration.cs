using MDMS.Domain.Entities;
using MDMS.Infrastructure.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace MDMS.Infrastructure.Persistence.Configurations;

public sealed class ZoneConfiguration : IEntityTypeConfiguration<Zone>
{
    public void Configure(EntityTypeBuilder<Zone> builder)
    {
        builder.ToTable("Zones");
        builder.HasKey(zone => zone.Id);

        builder.Property(zone => zone.ZoneCode)
            .HasMaxLength(32)
            .IsRequired();
        builder.Property(zone => zone.Name)
            .HasMaxLength(120)
            .IsRequired();
        builder.Property(zone => zone.Location)
            .HasMaxLength(160)
            .IsRequired(false);
        builder.Property(zone => zone.Pincode)
            .HasMaxLength(16)
            .IsRequired(false);
        builder.Property(zone => zone.Description)
            .HasMaxLength(500)
            .IsRequired(false);
        builder.Property(zone => zone.Status)
            .HasConversion<string>()
            .HasMaxLength(20)
            .IsRequired();
        builder.Property(zone => zone.CreatedAt)
            .HasDefaultValueSql("CURRENT_TIMESTAMP");

        builder.HasIndex(zone => zone.ZoneCode)
            .IsUnique();
        builder.HasIndex(zone => zone.AssignedAdminId)
            .IsUnique();

        builder.HasOne<ApplicationUser>()
            .WithMany()
            .HasForeignKey(zone => zone.AssignedAdminId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}
