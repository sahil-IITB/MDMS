using MDMS.Application.Features.Settings;
using MDMS.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace MDMS.Infrastructure.Features.Settings;

public sealed class EnterpriseSettingsService(ApplicationDbContext db)
    : IEnterpriseSettingsService
{
    public async Task<EnterpriseSettingsDto?> GetAsync(
        CancellationToken cancellationToken = default)
    {
        var settings = await db.EnterpriseSettings
            .AsNoTracking()
            .SingleOrDefaultAsync(cancellationToken);
        return ToDto(settings ?? CreateDefaultSettings());
    }

    public async Task<EnterpriseSettingsDto?> UpdateAsync(
        EnterpriseSettingsDto update,
        CancellationToken cancellationToken = default)
    {
        var settings = await db.EnterpriseSettings
            .SingleOrDefaultAsync(cancellationToken);
        if (settings is null)
        {
            settings = CreateDefaultSettings();
            db.EnterpriseSettings.Add(settings);
        }

        settings.MeterReadingsRetentionMonths = update.DataRetention.MeterReadingsMonths;
        settings.BillsRetentionYears = update.DataRetention.BillsYears;
        settings.AutoLogoutMinutes = update.Policies.AutoLogoutMinutes;
        settings.AuditLogRetentionDays = update.Policies.AuditLogRetentionDays;
        settings.TimeZone = update.Localisation.TimeZone;
        settings.DefaultLanguage = update.Localisation.DefaultLanguage;
        settings.Currency = update.Localisation.Currency;
        settings.EmailNotificationsEnabled = update.Notifications.EmailEnabled;
        settings.SmsNotificationsEnabled = update.Notifications.SmsEnabled;
        settings.PushNotificationsEnabled = update.Notifications.PushEnabled;
        settings.CriticalAlertsOnly = update.Notifications.CriticalAlertsOnly;

        await db.SaveChangesAsync(cancellationToken);
        return ToDto(settings);
    }

    private static MDMS.Domain.Entities.EnterpriseSettings CreateDefaultSettings() =>
        new()
        {
            Id = Guid.NewGuid(),
            MeterReadingsRetentionMonths = 24,
            BillsRetentionYears = 7,
            AutoLogoutMinutes = 30,
            AuditLogRetentionDays = 365,
            TimeZone = "Asia/Kolkata",
            DefaultLanguage = "en-IN",
            Currency = "INR",
            EmailNotificationsEnabled = true,
            SmsNotificationsEnabled = true,
            PushNotificationsEnabled = false,
            CriticalAlertsOnly = false
        };

    private static EnterpriseSettingsDto ToDto(
        MDMS.Domain.Entities.EnterpriseSettings settings)
    {
        return new EnterpriseSettingsDto(
            new DataRetentionSettingsDto(
                settings.MeterReadingsRetentionMonths,
                settings.BillsRetentionYears),
            new EnterprisePolicySettingsDto(
                settings.AutoLogoutMinutes,
                settings.AuditLogRetentionDays),
            new LocalisationSettingsDto(
                settings.TimeZone,
                settings.DefaultLanguage,
                settings.Currency),
            new NotificationSettingsDto(
                settings.EmailNotificationsEnabled,
                settings.SmsNotificationsEnabled,
                settings.PushNotificationsEnabled,
                settings.CriticalAlertsOnly));
    }
}
