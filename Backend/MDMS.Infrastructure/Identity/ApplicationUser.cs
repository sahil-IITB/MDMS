using Microsoft.AspNetCore.Identity;
namespace MDMS.Infrastructure.Identity;

public sealed class ApplicationUser : IdentityUser<Guid>
{
    public string DisplayName { get; set; } = string.Empty;

    public bool EmailNotificationsEnabled { get; set; } = true;

    public bool SmsNotificationsEnabled { get; set; }

    public bool IsActive { get; set; } = true;

    public Guid? ZoneId { get; set; }

    public DateTimeOffset? DeactivatedAt { get; set; }

    public DateTimeOffset? CreatedAt { get; set; } = DateTimeOffset.UtcNow;
}
