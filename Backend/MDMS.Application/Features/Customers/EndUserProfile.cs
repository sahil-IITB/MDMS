using System.ComponentModel.DataAnnotations;

namespace MDMS.Application.Features.Customers;

public sealed record EndUserProfile(
    Guid Id,
    string Name,
    string Email,
    string Phone,
    NotificationPreferences NotificationPreferences);

public sealed record NotificationPreferences(bool Email, bool Sms);

public sealed record UpdateEndUserProfileRequest(
    [Required, StringLength(120)] string Name,
    [Required, RegularExpression(@"^[+\d][\d\s()-]{7,17}$")] string Phone);

public sealed record UpdateNotificationPreferencesRequest(
    [Required] bool? Email,
    [Required] bool? Sms);
