using MDMS.Domain.Enums;

namespace MDMS.Domain.Entities;

public sealed class Alert
{
    public Guid Id { get; set; }
    public string AlertCode { get; set; } = string.Empty;
    public Guid ZoneId { get; set; }
    public Guid? MeterId { get; set; }
    public string Type { get; set; } = string.Empty;
    public string Message { get; set; } = string.Empty;
    public AlertSeverity Severity { get; set; }
    public AlertStatus Status { get; set; } = AlertStatus.Open;
    public DateTimeOffset CreatedAt { get; set; }
}
