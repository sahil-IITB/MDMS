namespace MDMS.Domain.Entities;

public sealed class ZoneMeterOperation
{
    public Guid Id { get; set; }

    public Guid ZoneId { get; set; }

    public Guid MeterId { get; set; }

    public string Type { get; set; } = string.Empty;

    public string Status { get; set; } = string.Empty;

    public DateTimeOffset CreatedAt { get; set; }

    public Zone Zone { get; set; } = null!;

    public Meter Meter { get; set; } = null!;
}
