using MDMS.Application.Features.Alerts;
using MDMS.Application.Features.Zones;
using MDMS.Domain.Entities;
using MDMS.Domain.Enums;
using MDMS.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace MDMS.Infrastructure.Features.Alerts;

public sealed class AlertQueryService(ApplicationDbContext db) : IAlertQueryService
{
    public async Task<PagedResultDto<AlertDto>> GetAlertsAsync(
        AlertListQuery query,
        CancellationToken cancellationToken = default)
    {
        ValidateQuery(query);

        IQueryable<Alert> filteredAlerts = db.Alerts.AsNoTracking();

        if (query.ZoneId.HasValue)
        {
            filteredAlerts = filteredAlerts.Where(alert => alert.ZoneId == query.ZoneId.Value);
        }

        if (query.Severity.HasValue)
        {
            filteredAlerts = filteredAlerts.Where(alert => alert.Severity == query.Severity.Value);
        }

        if (query.Status.HasValue)
        {
            filteredAlerts = filteredAlerts.Where(alert => alert.Status == query.Status.Value);
        }

        if (query.ExcludeResolved)
        {
            filteredAlerts = filteredAlerts.Where(alert => alert.Status != AlertStatus.Resolved);
        }

        var search = query.Search?.Trim().ToLowerInvariant();
        if (!string.IsNullOrEmpty(search))
        {
            filteredAlerts = filteredAlerts.Where(alert =>
                alert.AlertCode.ToLower().Contains(search) ||
                alert.Type.ToLower().Contains(search) ||
                alert.Message.ToLower().Contains(search) ||
                db.Meters.Any(meter =>
                    meter.Id == alert.MeterId &&
                    meter.MeterNumber.ToLower().Contains(search)) ||
                db.Zones.Any(zone =>
                    zone.Id == alert.ZoneId &&
                    zone.Name.ToLower().Contains(search)));
        }

        var total = await filteredAlerts.CountAsync(cancellationToken);
        IQueryable<AlertDto> alerts =
            from alert in filteredAlerts
            join zone in db.Zones.AsNoTracking()
                on alert.ZoneId equals zone.Id
            select new AlertDto(
                alert.Id,
                alert.AlertCode,
                alert.ZoneId,
                zone.Name,
                alert.MeterId,
                db.Meters.Where(meter => meter.Id == alert.MeterId)
                    .Select(meter => meter.MeterNumber)
                    .FirstOrDefault() ?? string.Empty,
                alert.Type,
                alert.Message,
                alert.Severity.ToString(),
                alert.Status.ToString(),
                alert.CreatedAt);
        if (query.SortBy == AlertSortField.CreatedAt &&
            db.Database.ProviderName == "Microsoft.EntityFrameworkCore.Sqlite")
        {
            var rows = await alerts.ToListAsync(cancellationToken);
            var orderedRows = query.SortDescending
                ? rows.OrderByDescending(alert => alert.CreatedAt)
                : rows.OrderBy(alert => alert.CreatedAt);
            var items = orderedRows
                .ThenBy(alert => alert.Id)
                .Skip((query.Page - 1) * query.PageSize)
                .Take(query.PageSize)
                .ToArray();
            return new PagedResultDto<AlertDto>(items, total);
        }

        var ordered = ApplySort(filteredAlerts, query.SortBy, query.SortDescending);
        var pagedAlerts = ordered
            .ThenBy(alert => alert.Id)
            .Skip((query.Page - 1) * query.PageSize)
            .Take(query.PageSize);
        var page = await (
            from alert in pagedAlerts
            join zone in db.Zones.AsNoTracking()
                on alert.ZoneId equals zone.Id
            select new AlertDto(
                alert.Id,
                alert.AlertCode,
                alert.ZoneId,
                zone.Name,
                alert.MeterId,
                db.Meters.Where(meter => meter.Id == alert.MeterId)
                    .Select(meter => meter.MeterNumber)
                    .FirstOrDefault() ?? string.Empty,
                alert.Type,
                alert.Message,
                alert.Severity.ToString(),
                alert.Status.ToString(),
                alert.CreatedAt))
            .ToListAsync(cancellationToken);

        return new PagedResultDto<AlertDto>(page, total);
    }

    private IOrderedQueryable<Alert> ApplySort(
        IQueryable<Alert> alerts,
        AlertSortField sortBy,
        bool descending)
    {
        return (sortBy, descending) switch
        {
            (AlertSortField.AlertCode, false) => alerts.OrderBy(alert => alert.AlertCode),
            (AlertSortField.AlertCode, true) => alerts.OrderByDescending(alert => alert.AlertCode),
            (AlertSortField.Severity, false) => alerts.OrderBy(alert => alert.Severity),
            (AlertSortField.Severity, true) => alerts.OrderByDescending(alert => alert.Severity),
            (AlertSortField.Type, false) => alerts.OrderBy(alert => alert.Type),
            (AlertSortField.Type, true) => alerts.OrderByDescending(alert => alert.Type),
            (AlertSortField.MeterNo, false) => alerts.OrderBy(alert =>
                db.Meters.Where(meter => meter.Id == alert.MeterId)
                    .Select(meter => meter.MeterNumber)
                    .FirstOrDefault() ?? string.Empty),
            (AlertSortField.MeterNo, true) => alerts.OrderByDescending(alert =>
                db.Meters.Where(meter => meter.Id == alert.MeterId)
                    .Select(meter => meter.MeterNumber)
                    .FirstOrDefault() ?? string.Empty),
            (AlertSortField.ZoneName, false) => alerts.OrderBy(alert =>
                db.Zones.Where(zone => zone.Id == alert.ZoneId)
                    .Select(zone => zone.Name)
                    .FirstOrDefault()),
            (AlertSortField.ZoneName, true) => alerts.OrderByDescending(alert =>
                db.Zones.Where(zone => zone.Id == alert.ZoneId)
                    .Select(zone => zone.Name)
                    .FirstOrDefault()),
            (AlertSortField.Status, false) => alerts.OrderBy(alert => alert.Status),
            (AlertSortField.Status, true) => alerts.OrderByDescending(alert => alert.Status),
            (AlertSortField.CreatedAt, false) => alerts.OrderBy(alert => alert.CreatedAt),
            (AlertSortField.CreatedAt, true) => alerts.OrderByDescending(alert => alert.CreatedAt),
            _ => throw new ArgumentOutOfRangeException(nameof(sortBy))
        };
    }

    private static void ValidateQuery(AlertListQuery query)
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

        if (!Enum.IsDefined(query.SortBy))
        {
            throw new ArgumentOutOfRangeException(nameof(query.SortBy));
        }

        if (query.Severity.HasValue && !Enum.IsDefined(query.Severity.Value))
        {
            throw new ArgumentOutOfRangeException(nameof(query.Severity));
        }

        if (query.Status.HasValue && !Enum.IsDefined(query.Status.Value))
        {
            throw new ArgumentOutOfRangeException(nameof(query.Status));
        }
    }
}
