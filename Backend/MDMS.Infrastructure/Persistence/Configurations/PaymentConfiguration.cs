using MDMS.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace MDMS.Infrastructure.Persistence.Configurations;

public sealed class PaymentConfiguration : IEntityTypeConfiguration<Payment>
{
    public void Configure(EntityTypeBuilder<Payment> builder)
    {
        builder.HasKey(payment => payment.Id);
        builder.Property(payment => payment.Amount).HasPrecision(12, 2);
        builder.Property(payment => payment.Method).HasMaxLength(40).IsRequired();
        builder.Property(payment => payment.TransactionId).HasMaxLength(120).IsRequired();
        builder.Property(payment => payment.Status).HasConversion<string>().HasMaxLength(20);
        builder.HasIndex(payment => payment.TransactionId).IsUnique();
        builder.HasIndex(payment => new { payment.BillId, payment.PaymentDate });
        builder.HasIndex(payment => payment.BillId)
            .IsUnique()
            .HasFilter("\"Status\" = 'Successful'");
        builder.HasOne(payment => payment.Bill)
            .WithMany(bill => bill.Payments)
            .HasForeignKey(payment => payment.BillId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}
