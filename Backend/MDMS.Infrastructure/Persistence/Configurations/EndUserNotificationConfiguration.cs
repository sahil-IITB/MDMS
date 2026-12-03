using MDMS.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace MDMS.Infrastructure.Persistence.Configurations;

public sealed class EndUserNotificationConfiguration : IEntityTypeConfiguration<EndUserNotification>
{
    public void Configure(EntityTypeBuilder<EndUserNotification> builder)
    {
        builder.HasKey(notification => notification.Id);
        builder.Property(notification => notification.Type).HasMaxLength(40).IsRequired();
        builder.Property(notification => notification.Title).HasMaxLength(160).IsRequired();
        builder.Property(notification => notification.Message).HasMaxLength(1000).IsRequired();
        builder.Property(notification => notification.ActionLabel).HasMaxLength(80);
        builder.Property(notification => notification.ActionTo).HasMaxLength(300);
        builder.HasIndex(notification => new { notification.CustomerAccountId, notification.CreatedAt });
        builder.HasOne(notification => notification.CustomerAccount)
            .WithMany(account => account.Notifications)
            .HasForeignKey(notification => notification.CustomerAccountId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}
