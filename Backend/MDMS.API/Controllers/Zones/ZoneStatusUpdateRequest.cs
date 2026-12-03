using System.ComponentModel.DataAnnotations;

namespace MDMS.API.Controllers.Zones;

public sealed class ZoneStatusUpdateRequest
{
    [Required]
    [RegularExpression("(?i)^(Active|Deactivated)$")]
    public string Status { get; init; } = string.Empty;
}
