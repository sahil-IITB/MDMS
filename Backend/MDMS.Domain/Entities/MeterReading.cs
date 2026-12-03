namespace MDMS.Domain.Entities;

public sealed class MeterReading
{
    public Guid Id { get; set; }

    public Guid MeterId { get; set; }

    public DateTimeOffset RecordedAt { get; set; }

    public decimal ReadingKwh { get; set; }

    public decimal ConsumptionKwh { get; set; }

    public string Signal { get; set; } = "Good";

    public string Notes { get; set; } = string.Empty;

    public Meter Meter { get; set; } = null!;
}
