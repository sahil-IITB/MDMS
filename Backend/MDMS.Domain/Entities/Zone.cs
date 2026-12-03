using MDMS.Domain.Enums;

namespace MDMS.Domain.Entities;

public sealed class Zone
{
    public Guid Id { get; set; }
    public string ZoneCode { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
    public string? Location { get; set; }
    public string? Pincode { get; set; }
    public string? Description { get; set; }
    public Guid? AssignedAdminId { get; set; }
    public ZoneStatus Status { get; set; } = ZoneStatus.Active;
    public DateTimeOffset CreatedAt { get; set; }
}
