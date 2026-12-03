using MDMS.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace MDMS.Infrastructure.Persistence.Configurations;

public sealed class EnterpriseSettingsConfiguration : IEntityTypeConfiguration<EnterpriseSettings>
{
    public void Configure(EntityTypeBuilder<EnterpriseSettings> builder)
    {
        builder.ToTable("EnterpriseSettings");
        builder.HasKey(settings => settings.Id);

        builder.Property(settings => settings.MeterReadingsRetentionMonths)
            .IsRequired();
        builder.Property(settings => settings.BillsRetentionYears)
            .IsRequired();
        builder.Property(settings => settings.AutoLogoutMinutes)
            .IsRequired();
        builder.Property(settings => settings.AuditLogRetentionDays)
            .IsRequired();
        builder.Property(settings => settings.TimeZone)
            .HasMaxLength(80)
            .IsRequired();
        builder.Property(settings => settings.DefaultLanguage)
            .HasMaxLength(16)
            .IsRequired();
        builder.Property(settings => settings.Currency)
            .HasMaxLength(3)
            .IsRequired();
    }
}
