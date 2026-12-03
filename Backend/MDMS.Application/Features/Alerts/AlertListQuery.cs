using MDMS.Domain.Enums;

namespace MDMS.Application.Features.Alerts;

public sealed record AlertListQuery(
    Guid? ZoneId,
    int Page,
    int PageSize,
    string? Search,
    AlertSeverity? Severity,
    AlertStatus? Status,
    bool ExcludeResolved,
    AlertSortField SortBy,
    bool SortDescending);
