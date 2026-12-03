using MDMS.Domain.Entities;
using MDMS.Infrastructure.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace MDMS.Infrastructure.Persistence.Configurations;

public sealed class CustomerAccountConfiguration : IEntityTypeConfiguration<CustomerAccount>
{
    public void Configure(EntityTypeBuilder<CustomerAccount> builder)
    {
        builder.HasKey(account => account.Id);
        builder.Property(account => account.ZoneName).HasMaxLength(120).IsRequired();
        builder.Property(account => account.TimeZoneId)
            .HasMaxLength(64)
            .HasDefaultValue("Asia/Kolkata")
            .IsRequired();
        builder.HasIndex(account => account.ApplicationUserId).IsUnique();
        builder.HasOne<ApplicationUser>()
            .WithMany()
            .HasForeignKey(account => account.ApplicationUserId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}
