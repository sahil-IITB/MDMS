namespace MDMS.Application.Features.Settings;

public sealed record EnterpriseSettingsDto(
    DataRetentionSettingsDto DataRetention,
    EnterprisePolicySettingsDto Policies,
    LocalisationSettingsDto Localisation,
    NotificationSettingsDto Notifications);

public sealed record DataRetentionSettingsDto(
    int MeterReadingsMonths,
    int BillsYears);

public sealed record EnterprisePolicySettingsDto(
    int AutoLogoutMinutes,
    int AuditLogRetentionDays);

public sealed record LocalisationSettingsDto(
    string TimeZone,
    string DefaultLanguage,
    string Currency);

public sealed record NotificationSettingsDto(
    bool EmailEnabled,
    bool SmsEnabled,
    bool PushEnabled,
    bool CriticalAlertsOnly);
