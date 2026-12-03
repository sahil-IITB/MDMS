using MDMS.Domain.Enums;

namespace MDMS.Domain.Entities;

public sealed class Meter
{
    public Guid Id { get; set; }

    public Guid? CustomerAccountId { get; set; }

    public Guid? ZoneId { get; set; }

    public string MeterNumber { get; set; } = string.Empty;

    public bool IsActive { get; set; } = true;

    public string CustomerName { get; set; } = string.Empty;

    public string CustomerEmail { get; set; } = string.Empty;

    public string ServiceAddress { get; set; } = string.Empty;

    public string? Address { get; set; }

    public string MeterType { get; set; } = "Smart meter";

    public MeterStatus Status { get; set; } = MeterStatus.Active;

    public DateOnly? InstalledOn { get; set; }

    public string TariffPlan { get; set; } = string.Empty;

    public string? Tariff { get; set; }

    public decimal MonthlyUsageKwh { get; set; }

    public decimal LastReadingKwh { get; set; }

    public DateTimeOffset? LastSyncAt { get; set; }

    public CustomerAccount? CustomerAccount { get; set; }

    public Zone? Zone { get; set; }

    public ICollection<MeterReading> Readings { get; set; } = new List<MeterReading>();
}
