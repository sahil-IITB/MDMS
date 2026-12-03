using System.ComponentModel.DataAnnotations;

namespace MDMS.API.Controllers.Enterprise;

public sealed class EnterpriseUserRoleUpdateRequest
{
    [Required]
    [RegularExpression("(?i)^(Zone Admin|Consumer)$")]
    public string Role { get; init; } = string.Empty;
}
