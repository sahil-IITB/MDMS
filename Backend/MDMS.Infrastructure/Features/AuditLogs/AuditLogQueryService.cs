using MDMS.Application.Features.AuditLogs;
using MDMS.Application.Features.Zones;
using MDMS.Domain.Entities;
using MDMS.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace MDMS.Infrastructure.Features.AuditLogs;

public sealed class AuditLogQueryService(ApplicationDbContext db) : IAuditLogQueryService
{
    public async Task<PagedResultDto<AuditLogDto>> GetAuditLogsAsync(
        AuditLogListQuery query,
        CancellationToken cancellationToken = default)
    {
        ValidateQuery(query);

        var sqlite = db.Database.ProviderName == "Microsoft.EntityFrameworkCore.Sqlite";
        var useClientDateHandling = sqlite &&
            (query.From.HasValue || query.To.HasValue || query.SortBy == AuditLogSortField.Timestamp);
        IQueryable<AuditLog> filteredLogs = db.AuditLogs.AsNoTracking();
        if (query.Status.HasValue)
        {
            filteredLogs = filteredLogs.Where(log => log.Status == query.Status.Value);
        }

        if (query.From.HasValue && !useClientDateHandling)
        {
            filteredLogs = filteredLogs.Where(log => log.Timestamp >= query.From.Value);
        }

        if (query.To.HasValue && !useClientDateHandling)
        {
            filteredLogs = filteredLogs.Where(log => log.Timestamp <= query.To.Value);
        }

        var user = query.User?.Trim().ToLowerInvariant();
        if (!string.IsNullOrEmpty(user))
        {
            filteredLogs = filteredLogs.Where(log =>
                log.UserDisplayName.ToLower() == user);
        }

        var search = query.Search?.Trim().ToLowerInvariant();
        if (!string.IsNullOrEmpty(search))
        {
            filteredLogs = filteredLogs.Where(log =>
                log.LogCode.ToLower().Contains(search) ||
                log.UserDisplayName.ToLower().Contains(search) ||
                log.Action.ToLower().Contains(search) ||
                log.Resource.ToLower().Contains(search));
        }

        var logs = filteredLogs.Select(log => new AuditLogDto(
            log.Id,
            log.LogCode,
            log.Timestamp,
            log.UserDisplayName,
            log.Action,
            log.Resource,
            log.Status.ToString()));

        if (useClientDateHandling)
        {
            var rows = await logs.ToListAsync(cancellationToken);
            var dateFilteredRows = rows
                .Where(log => !query.From.HasValue || log.Timestamp >= query.From.Value)
                .Where(log => !query.To.HasValue || log.Timestamp <= query.To.Value)
                .ToArray();
            var items = ApplySort(dateFilteredRows, query.SortBy, query.SortDescending)
                .ThenBy(log => log.Id)
                .Skip((query.Page - 1) * query.PageSize)
                .Take(query.PageSize)
                .ToArray();
            return new PagedResultDto<AuditLogDto>(items, dateFilteredRows.Length);
        }

        var total = await filteredLogs.CountAsync(cancellationToken);
        var ordered = ApplySort(filteredLogs, query.SortBy, query.SortDescending);
        var page = await ordered
            .ThenBy(log => log.Id)
            .Skip((query.Page - 1) * query.PageSize)
            .Take(query.PageSize)
            .Select(log => new AuditLogDto(
                log.Id,
                log.LogCode,
                log.Timestamp,
                log.UserDisplayName,
                log.Action,
                log.Resource,
                log.Status.ToString()))
            .ToListAsync(cancellationToken);

        return new PagedResultDto<AuditLogDto>(page, total);
    }

    private static IOrderedEnumerable<AuditLogDto> ApplySort(
        IEnumerable<AuditLogDto> logs,
        AuditLogSortField sortBy,
        bool descending)
    {
        return (sortBy, descending) switch
        {
            (AuditLogSortField.LogCode, false) => logs.OrderBy(log => log.LogCode),
            (AuditLogSortField.LogCode, true) => logs.OrderByDescending(log => log.LogCode),
            (AuditLogSortField.Timestamp, false) => logs.OrderBy(log => log.Timestamp),
            (AuditLogSortField.Timestamp, true) => logs.OrderByDescending(log => log.Timestamp),
            (AuditLogSortField.User, false) => logs.OrderBy(log => log.User),
            (AuditLogSortField.User, true) => logs.OrderByDescending(log => log.User),
            (AuditLogSortField.Action, false) => logs.OrderBy(log => log.Action),
            (AuditLogSortField.Action, true) => logs.OrderByDescending(log => log.Action),
            (AuditLogSortField.Resource, false) => logs.OrderBy(log => log.Resource),
            (AuditLogSortField.Resource, true) => logs.OrderByDescending(log => log.Resource),
            (AuditLogSortField.Status, false) => logs.OrderBy(log => log.Status),
            (AuditLogSortField.Status, true) => logs.OrderByDescending(log => log.Status),
            _ => throw new ArgumentOutOfRangeException(nameof(sortBy))
        };
    }

    private static IOrderedQueryable<AuditLog> ApplySort(
        IQueryable<AuditLog> logs,
        AuditLogSortField sortBy,
        bool descending)
    {
        return (sortBy, descending) switch
        {
            (AuditLogSortField.LogCode, false) => logs.OrderBy(log => log.LogCode),
            (AuditLogSortField.LogCode, true) => logs.OrderByDescending(log => log.LogCode),
            (AuditLogSortField.Timestamp, false) => logs.OrderBy(log => log.Timestamp),
            (AuditLogSortField.Timestamp, true) => logs.OrderByDescending(log => log.Timestamp),
            (AuditLogSortField.User, false) => logs.OrderBy(log => log.UserDisplayName),
            (AuditLogSortField.User, true) => logs.OrderByDescending(log => log.UserDisplayName),
            (AuditLogSortField.Action, false) => logs.OrderBy(log => log.Action),
            (AuditLogSortField.Action, true) => logs.OrderByDescending(log => log.Action),
            (AuditLogSortField.Resource, false) => logs.OrderBy(log => log.Resource),
            (AuditLogSortField.Resource, true) => logs.OrderByDescending(log => log.Resource),
            (AuditLogSortField.Status, false) => logs.OrderBy(log => log.Status),
            (AuditLogSortField.Status, true) => logs.OrderByDescending(log => log.Status),
            _ => throw new ArgumentOutOfRangeException(nameof(sortBy))
        };
    }

    private static void ValidateQuery(AuditLogListQuery query)
    {
        if (query.Page is < 1 or > 100000)
        {
            throw new ArgumentOutOfRangeException(
                nameof(query.Page),
                "Page must be between 1 and 100000.");
        }

        if (query.PageSize is < 1 or > 100)
        {
            throw new ArgumentOutOfRangeException(
                nameof(query.PageSize),
                "Page size must be between 1 and 100.");
        }

        if (query.Search?.Length > 100)
        {
            throw new ArgumentOutOfRangeException(
                nameof(query.Search),
                "Search text cannot exceed 100 characters.");
        }

        if (query.User?.Length > 150)
        {
            throw new ArgumentOutOfRangeException(
                nameof(query.User),
                "User name cannot exceed 150 characters.");
        }

        if (query.From.HasValue && query.To.HasValue && query.From > query.To)
        {
            throw new ArgumentException("The from date must not be after the to date.");
        }

        if (!Enum.IsDefined(query.SortBy))
        {
            throw new ArgumentOutOfRangeException(nameof(query.SortBy));
        }

        if (query.Status.HasValue && !Enum.IsDefined(query.Status.Value))
        {
            throw new ArgumentOutOfRangeException(nameof(query.Status));
        }
    }
}
