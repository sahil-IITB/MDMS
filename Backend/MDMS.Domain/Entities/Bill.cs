using MDMS.Domain.Enums;

namespace MDMS.Domain.Entities;

public sealed class Bill
{
    public Guid Id { get; set; }
    public Guid CustomerAccountId { get; set; }
    public string BillingMonthLabel { get; set; } = string.Empty;
    public DateOnly BillingMonth { get; set; }
    public decimal Amount { get; set; }
    public DateOnly DueDate { get; set; }
    public BillStatus Status { get; set; }
}
