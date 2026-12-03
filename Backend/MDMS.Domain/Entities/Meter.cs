namespace MDMS.Domain.Entities;

public sealed class Meter
{
    public Guid Id { get; set; }

    public Guid CustomerAccountId { get; set; }

    public string MeterNumber { get; set; } = string.Empty;

    public bool IsActive { get; set; } = true;

    public CustomerAccount CustomerAccount { get; set; } = null!;

    public ICollection<MeterReading> Readings { get; set; } = new List<MeterReading>();
}
