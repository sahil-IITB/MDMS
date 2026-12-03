namespace MDMS.Domain.Entities;

public sealed class BillDailyReading
{
    public Guid Id { get; set; }

    public Guid BillId { get; set; }

    public DateOnly ReadingDate { get; set; }

    public decimal ReadingKwh { get; set; }

    public decimal ConsumptionKwh { get; set; }

    public decimal Cost { get; set; }

    public Bill Bill { get; set; } = null!;
}
