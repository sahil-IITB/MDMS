namespace MDMS.Domain.Entities;

public sealed class EnterpriseSettings
{
    public Guid Id { get; set; }
    public int MeterReadingsRetentionMonths { get; set; }
    public int BillsRetentionYears { get; set; }
    public int AutoLogoutMinutes { get; set; }
    public int AuditLogRetentionDays { get; set; }
    public string TimeZone { get; set; } = string.Empty;
    public string DefaultLanguage { get; set; } = string.Empty;
    public string Currency { get; set; } = string.Empty;
    public bool EmailNotificationsEnabled { get; set; }
    public bool SmsNotificationsEnabled { get; set; }
    public bool PushNotificationsEnabled { get; set; }
    public bool CriticalAlertsOnly { get; set; }
}
