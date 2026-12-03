using MDMS.Domain.Enums;

namespace MDMS.Domain.Entities;

public sealed class Payment
{
    public Guid Id { get; set; }

    public Guid BillId { get; set; }

    public DateTimeOffset PaymentDate { get; set; }

    public decimal Amount { get; set; }

    public string Method { get; set; } = string.Empty;

    public string TransactionId { get; set; } = string.Empty;

    public PaymentStatus Status { get; set; }

    public Bill Bill { get; set; } = null!;
}
