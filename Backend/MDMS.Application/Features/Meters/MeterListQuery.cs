using MDMS.Domain.Enums;

namespace MDMS.Application.Features.Meters;

public sealed record MeterListQuery(
    Guid? ZoneId,
    int Page,
    int PageSize,
    string? Search,
    MeterStatus? Status,
    MeterSortField SortBy,
    bool SortDescending);
