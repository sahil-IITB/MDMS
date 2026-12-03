using System.ComponentModel.DataAnnotations;

namespace MDMS.API.Controllers.Zones;

public sealed class ZoneListRequest
{
    [Range(1, 100000)]
    public int Page { get; init; } = 1;

    [Range(1, 100)]
    public int PageSize { get; init; } = 25;

    [MaxLength(100)]
    public string? Search { get; init; }

    [RegularExpression("(?i)^(Active|Deactivated)$")]
    public string? Status { get; init; }

    [RegularExpression("(?i)^(ZoneCode|Name|AdminName|TotalMeters|Status)$")]
    public string SortBy { get; init; } = "ZoneCode";

    [RegularExpression("(?i)^(asc|desc)$")]
    public string SortOrder { get; init; } = "asc";
}
