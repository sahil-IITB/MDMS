using MDMS.Domain.Enums;

namespace MDMS.Application.Features.Zones;

public sealed record ZoneListQuery(
    int Page,
    int PageSize,
    string? Search,
    ZoneStatus? Status,
    ZoneSortField SortBy,
    bool SortDescending);
