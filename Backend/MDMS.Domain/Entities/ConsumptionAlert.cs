namespace MDMS.Domain.Entities;

public sealed class ConsumptionAlert
{
    public Guid Id { get; set; }
    public Guid CustomerAccountId { get; set; }
    public Guid? ZoneId { get; set; }
    public string MeterNumber { get; set; } = "";
    public decimal ConsumptionKwh { get; set; }
    public decimal ThresholdKwh { get; set; }
    public DateOnly Period { get; set; }
    public DateTimeOffset CreatedAt { get; set; }
}
