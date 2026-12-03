namespace MDMS.Domain.Entities;

public sealed class CustomerAccount
{
    public Guid Id { get; set; }
    public Guid ApplicationUserId { get; set; }
    public string ZoneName { get; set; } = string.Empty;
    public bool IsActive { get; set; }
    public string TimeZoneId { get; set; } = string.Empty;
    public Guid? ZoneId { get; set; }
}
