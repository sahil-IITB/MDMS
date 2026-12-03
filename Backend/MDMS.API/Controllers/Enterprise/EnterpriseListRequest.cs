using System.ComponentModel.DataAnnotations;

namespace MDMS.API.Controllers.Enterprise;

public sealed class EnterpriseListRequest
{
    [Range(1, 100000)]
    public int Page { get; init; } = 1;

    [Range(1, 100)]
    public int PageSize { get; init; } = 25;

    [MaxLength(100)]
    public string? Search { get; init; }

    [MaxLength(24)]
    public string? Status { get; init; }

    [MaxLength(24)]
    public string? Severity { get; init; }

    [MaxLength(16)]
    public string? Category { get; init; }

    public Guid? ZoneId { get; init; }

    [Required]
    [MaxLength(32)]
    public string SortBy { get; init; } = string.Empty;

    [RegularExpression("(?i)^(asc|desc)$")]
    public string SortOrder { get; init; } = "asc";
}
