namespace MDMS.Domain.Entities;

public sealed class ZoneServiceArea
{
    public Guid Id { get; set; }

    public Guid ZoneId { get; set; }

    public string Name { get; set; } = string.Empty;

    public Zone Zone { get; set; } = null!;
}
