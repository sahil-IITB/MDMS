using System.ComponentModel.DataAnnotations;
using MDMS.Application.Features.Settings;

namespace MDMS.API.Controllers.Enterprise;

public sealed class EnterpriseSettingsUpdateRequest : IValidatableObject
{
    [Required]
    public DataRetentionSettingsRequest? DataRetention { get; init; }

    [Required]
    public EnterprisePolicySettingsRequest? Policies { get; init; }

    [Required]
    public LocalisationSettingsRequest? Localisation { get; init; }

    [Required]
    public NotificationSettingsRequest? Notifications { get; init; }

    public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
    {
        if (Localisation is not null &&
            !new[] { "Asia/Kolkata", "Asia/Dubai", "UTC" }
                .Contains(Localisation.TimeZone, StringComparer.Ordinal))
        {
            yield return new ValidationResult(
                "The time zone is not supported.",
                [nameof(Localisation.TimeZone)]);
        }

        if (Localisation is not null &&
            !new[] { "en", "en-IN", "hi", "kn" }
                .Contains(Localisation.DefaultLanguage, StringComparer.Ordinal))
        {
            yield return new ValidationResult(
                "The default language is not supported.",
                [nameof(Localisation.DefaultLanguage)]);
        }

        if (Localisation is not null &&
            !new[] { "INR", "USD" }.Contains(Localisation.Currency, StringComparer.Ordinal))
        {
            yield return new ValidationResult(
                "The currency is not supported.",
                [nameof(Localisation.Currency)]);
        }
    }

    public EnterpriseSettingsDto ToDto()
    {
        if (DataRetention is null ||
            Policies is null ||
            Localisation is null ||
            Notifications is null)
        {
            throw new InvalidOperationException(
                "Settings must be fully validated before they are mapped.");
        }

        return new EnterpriseSettingsDto(
            new DataRetentionSettingsDto(
                DataRetention.MeterReadingsMonths,
                DataRetention.BillsYears),
            new EnterprisePolicySettingsDto(
                Policies.AutoLogoutMinutes,
                Policies.AuditLogRetentionDays),
            new LocalisationSettingsDto(
                Localisation.TimeZone,
                Localisation.DefaultLanguage,
                Localisation.Currency),
            new NotificationSettingsDto(
                Notifications.EmailEnabled,
                Notifications.SmsEnabled,
                Notifications.PushEnabled,
                Notifications.CriticalAlertsOnly));
    }
}

public sealed class DataRetentionSettingsRequest
{
    [Range(1, 120)]
    public int MeterReadingsMonths { get; init; }

    [Range(1, 10)]
    public int BillsYears { get; init; }
}

public sealed class EnterprisePolicySettingsRequest
{
    [Range(5, 120)]
    public int AutoLogoutMinutes { get; init; }

    [Range(30, 3650)]
    public int AuditLogRetentionDays { get; init; }
}

public sealed class LocalisationSettingsRequest
{
    [Required]
    [MaxLength(80)]
    public string TimeZone { get; init; } = string.Empty;

    [Required]
    [MaxLength(16)]
    public string DefaultLanguage { get; init; } = string.Empty;

    [Required]
    [MaxLength(3)]
    public string Currency { get; init; } = string.Empty;
}

public sealed class NotificationSettingsRequest
{
    public bool EmailEnabled { get; init; }

    public bool SmsEnabled { get; init; }

    public bool PushEnabled { get; init; }

    public bool CriticalAlertsOnly { get; init; }
}
