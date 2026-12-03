namespace MDMS.Domain.Entities;

public sealed class UserNotificationPreference
{
    public Guid UserId { get; set; }
    public bool EmailEnabled { get; set; }
    public bool SmsEnabled { get; set; }
    public bool PushEnabled { get; set; }
    public bool CriticalAlertsOnly { get; set; }
}
