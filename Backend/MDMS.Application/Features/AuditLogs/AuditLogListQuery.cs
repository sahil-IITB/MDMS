using MDMS.Domain.Enums;

namespace MDMS.Application.Features.AuditLogs;

public sealed record AuditLogListQuery(
    int Page,
    int PageSize,
    string? Search,
    string? User,
    AuditLogStatus? Status,
    DateTimeOffset? From,
    DateTimeOffset? To,
    AuditLogSortField SortBy,
    bool SortDescending);
