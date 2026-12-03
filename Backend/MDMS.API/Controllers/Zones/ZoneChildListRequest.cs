using System.ComponentModel.DataAnnotations;

namespace MDMS.API.Controllers.Zones;

public sealed class ZoneChildListRequest
{
    [Range(1, 100000)]
    public int Page { get; init; } = 1;

    [Range(1, 100)]
    public int PageSize { get; init; } = 25;

    [MaxLength(100)]
    public string? Search { get; init; }

    [MaxLength(24)]
    public string? Status { get; init; }

    [Required]
    [MaxLength(32)]
    public string SortBy { get; init; } = string.Empty;

    [RegularExpression("(?i)^(asc|desc)$")]
    public string SortOrder { get; init; } = "asc";
}
