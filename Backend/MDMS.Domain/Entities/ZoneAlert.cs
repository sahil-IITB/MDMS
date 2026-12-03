namespace MDMS.Domain.Entities;

public sealed class ZoneAlert
{
    public Guid Id { get; set; }

    public Guid ZoneId { get; set; }

    public string Title { get; set; } = string.Empty;

    public string Detail { get; set; } = string.Empty;

    public string MeterNumber { get; set; } = string.Empty;

    public string Location { get; set; } = string.Empty;

    public string Severity { get; set; } = "Info";

    public string Status { get; set; } = "Open";

    public DateTimeOffset CreatedAt { get; set; }

    public Zone Zone { get; set; } = null!;
}
