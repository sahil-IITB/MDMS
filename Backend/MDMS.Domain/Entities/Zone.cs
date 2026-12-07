using MDMS.Domain.Enums;

namespace MDMS.Domain.Entities;

public sealed class Zone
{
    public Guid Id { get; set; }

    public Guid? AdministratorUserId { get; set; }

    public Guid? AssignedAdminId { get; set; }

    public string Name { get; set; } = string.Empty;

    public string Code { get; set; } = string.Empty;

    public string ZoneCode { get; set; } = string.Empty;

    public string Region { get; set; } = string.Empty;

    public string? Location { get; set; }

    public double? Latitude { get; set; }

    public double? Longitude { get; set; }

    public string? Pincode { get; set; }

    public string? Description { get; set; }

    public string SyncInterval { get; set; } = "15 minutes";

    public int AlertThreshold { get; set; } = 20;

    public bool EmailAlerts { get; set; } = true;

    public bool SmsAlerts { get; set; }

    public bool WeeklyReport { get; set; } = true;

    public string MaintenanceWindow { get; set; } = "02:00–04:00";

    public ZoneStatus Status { get; set; } = ZoneStatus.Active;

    public DateTimeOffset CreatedAt { get; set; }

    public ICollection<ZoneServiceArea> ServiceAreas { get; set; } = new List<ZoneServiceArea>();

    public ICollection<Meter> Meters { get; set; } = new List<Meter>();

    public ICollection<ZoneAlert> Alerts { get; set; } = new List<ZoneAlert>();

    public ICollection<ZoneMeterOperation> MeterOperations { get; set; } = new List<ZoneMeterOperation>();

    public ICollection<ZoneTeamMember> TeamMembers { get; set; } = new List<ZoneTeamMember>();
}
