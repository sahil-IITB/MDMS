using MDMS.Domain.Entities;
using MDMS.Infrastructure.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace MDMS.Infrastructure.Persistence.Configurations;

public sealed class ApplicationUserConfiguration : IEntityTypeConfiguration<ApplicationUser>
{
    public void Configure(EntityTypeBuilder<ApplicationUser> builder)
    {
        builder.Property(user => user.CreatedAt)
            .IsRequired(false);

        builder.HasIndex(user => user.ZoneId);

        builder.HasOne<Zone>()
            .WithMany()
            .HasForeignKey(user => user.ZoneId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}
