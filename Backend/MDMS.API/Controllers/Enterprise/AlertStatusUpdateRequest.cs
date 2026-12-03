using System.ComponentModel.DataAnnotations;

namespace MDMS.API.Controllers.Enterprise;

public sealed class AlertStatusUpdateRequest
{
    [Required]
    [RegularExpression("(?i)^(Acknowledged|Resolved)$")]
    public string Status { get; init; } = string.Empty;
}
