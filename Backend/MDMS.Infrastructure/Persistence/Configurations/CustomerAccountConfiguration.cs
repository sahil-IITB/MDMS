using MDMS.Domain.Entities;
using MDMS.Infrastructure.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace MDMS.Infrastructure.Persistence.Configurations;

public sealed class CustomerAccountConfiguration : IEntityTypeConfiguration<CustomerAccount>
{
    public void Configure(EntityTypeBuilder<CustomerAccount> builder)
    {
        builder.ToTable("CustomerAccounts");
        builder.HasKey(account => account.Id);

        builder.Property(account => account.ZoneName)
            .HasMaxLength(120)
            .IsRequired();
        builder.Property(account => account.TimeZoneId)
            .HasMaxLength(64)
            .HasDefaultValue("Asia/Kolkata")
            .IsRequired();

        builder.HasIndex(account => account.ApplicationUserId)
            .HasDatabaseName("IX_CustomerAccounts_ApplicationUserId")
            .IsUnique();
        builder.HasIndex(account => account.ZoneId);

        builder.HasOne<ApplicationUser>()
            .WithMany()
            .HasForeignKey(account => account.ApplicationUserId)
            .OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<Zone>()
            .WithMany()
            .HasForeignKey(account => account.ZoneId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}
