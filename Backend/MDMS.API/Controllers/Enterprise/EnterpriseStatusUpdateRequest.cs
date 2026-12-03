using System.ComponentModel.DataAnnotations;

namespace MDMS.API.Controllers.Enterprise;

public sealed class EnterpriseStatusUpdateRequest
{
    [Required]
    [RegularExpression("(?i)^(Active|Deactivated)$")]
    public string Status { get; init; } = string.Empty;
}
