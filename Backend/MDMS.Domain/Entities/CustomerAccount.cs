namespace MDMS.Domain.Entities;

public sealed class CustomerAccount
{
    public Guid Id { get; set; }
    public Guid ApplicationUserId { get; set; }
    public string ZoneName { get; set; } = string.Empty;
    public string TimeZoneId { get; set; } = "Asia/Kolkata";
    public bool IsActive { get; set; } = true;
    public Guid? ZoneId { get; set; }

    public ICollection<Meter> Meters { get; set; } = new List<Meter>();

    public ICollection<Bill> Bills { get; set; } = new List<Bill>();

    public ICollection<EndUserNotification> Notifications { get; set; } = new List<EndUserNotification>();
}
