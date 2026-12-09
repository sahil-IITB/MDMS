using MDMS.Domain.Enums;

namespace MDMS.Domain.Entities;

public sealed class Bill
{
    public Guid Id { get; set; }
    public Guid CustomerAccountId { get; set; }
    public string BillingMonthLabel { get; set; } = string.Empty;
    public Guid? MeterId { get; set; }
    public string? MeterNumber { get; set; }
    public decimal? ConsumptionKwh { get; set; }
    public DateOnly BillingMonth { get; set; }
    public decimal Amount { get; set; }
    public DateOnly DueDate { get; set; }
    public BillStatus Status { get; set; }

    public CustomerAccount CustomerAccount { get; set; } = null!;

    public ICollection<BillDailyReading> DailyReadings { get; set; } = new List<BillDailyReading>();

    public ICollection<Payment> Payments { get; set; } = new List<Payment>();
}
