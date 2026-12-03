using MDMS.Domain.Enums;
namespace MDMS.Domain.Entities;

public sealed class Meter
{
    public Guid Id { get; set; }
    public Guid CustomerAccountId { get; set; }
    public CustomerAccount CustomerAccount { get; set; } = null!;
    public string MeterNumber { get; set; } = string.Empty;
    public bool IsActive { get; set; } = true;
    public MeterStatus Status { get; set; } = MeterStatus.Active;
    public string? Address { get; set; }
    public DateOnly? InstalledOn { get; set; }
    public string? Tariff { get; set; }

    public ICollection<MeterReading> Readings { get; set; } = new List<MeterReading>();
}
