using System.ComponentModel.DataAnnotations;

namespace MDMS.API.Controllers.Enterprise;

public sealed class AuditLogListRequest
{
    [Range(1, 100000)]
    public int Page { get; init; } = 1;

    [Range(1, 100)]
    public int PageSize { get; init; } = 25;

    [MaxLength(100)]
    public string? Search { get; init; }

    [MaxLength(150)]
    public string? User { get; init; }

    [RegularExpression("(?i)^(Success|Failed|all)$")]
    public string? Status { get; init; }

    public DateTimeOffset? From { get; init; }

    public DateTimeOffset? To { get; init; }

    [Required]
    [RegularExpression("(?i)^(LogCode|Timestamp|User|Action|Resource|Status)$")]
    public string SortBy { get; init; } = "Timestamp";

    [RegularExpression("(?i)^(asc|desc)$")]
    public string SortOrder { get; init; } = "desc";
}
