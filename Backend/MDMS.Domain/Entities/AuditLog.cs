using MDMS.Domain.Enums;

namespace MDMS.Domain.Entities;

public sealed class AuditLog
{
    public Guid Id { get; set; }
    public string LogCode { get; set; } = string.Empty;
    public DateTimeOffset Timestamp { get; set; }
    public Guid? UserId { get; set; }
    public string UserDisplayName { get; set; } = string.Empty;
    public string Action { get; set; } = string.Empty;
    public string Resource { get; set; } = string.Empty;
    public AuditLogStatus Status { get; set; }
}
