using MDMS.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace MDMS.Infrastructure.Persistence.Configurations;

public sealed class BillConfiguration : IEntityTypeConfiguration<Bill>
{
    public void Configure(EntityTypeBuilder<Bill> builder)
    {
        builder.ToTable("Bills");
        builder.HasKey(bill => bill.Id);

        builder.Property(bill => bill.BillingMonthLabel)
            .HasMaxLength(60)
            .IsRequired();
        builder.Property(bill => bill.Amount)
            .HasPrecision(12, 2)
            .IsRequired();
        builder.Property(bill => bill.Status)
            .HasConversion<string>()
            .HasMaxLength(20)
            .IsRequired();

        builder.HasIndex(bill => new { bill.CustomerAccountId, bill.BillingMonth })
            .HasDatabaseName("IX_Bills_CustomerAccountId_BillingMonth")
            .IsUnique().HasFilter("\"MeterId\" IS NULL");
        builder.HasIndex(bill => new { bill.MeterId, bill.BillingMonth })
            .IsUnique().HasFilter("\"MeterId\" IS NOT NULL");
        builder.Property(bill => bill.MeterNumber).HasMaxLength(80);
        builder.Property(bill => bill.ConsumptionKwh).HasPrecision(16, 4);

        builder.HasOne(bill => bill.CustomerAccount)
            .WithMany(account => account.Bills)
            .HasForeignKey(bill => bill.CustomerAccountId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}
