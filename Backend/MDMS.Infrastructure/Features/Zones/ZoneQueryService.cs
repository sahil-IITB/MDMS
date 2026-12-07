using MDMS.Application.Features.Zones;
using MDMS.Domain.Entities;
using MDMS.Domain.Enums;
using MDMS.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace MDMS.Infrastructure.Features.Zones;

public sealed class ZoneQueryService(ApplicationDbContext db) : IZoneQueryService
{
    public Task<bool> ZoneExistsAsync(
        Guid id,
        CancellationToken cancellationToken = default)
    {
        return db.Zones.AnyAsync(zone => zone.Id == id, cancellationToken);
    }

    public async Task<PagedResultDto<ZoneDto>> GetZonesAsync(
        ZoneListQuery query,
        CancellationToken cancellationToken = default)
    {
        ValidateQuery(query);

        IQueryable<Zone> zones = db.Zones.AsNoTracking();
        if (query.Status.HasValue)
        {
            zones = zones.Where(zone => zone.Status == query.Status.Value);
        }

        var search = query.Search?.Trim().ToLowerInvariant();
        if (!string.IsNullOrEmpty(search))
        {
            zones = zones.Where(zone =>
                zone.Name.ToLower().Contains(search) ||
                zone.ZoneCode.ToLower().Contains(search) ||
                db.Users.Any(user =>
                    user.Id == zone.AssignedAdminId &&
                    user.DisplayName.ToLower().Contains(search)));
        }

        var total = await zones.CountAsync(cancellationToken);
        var orderedZones = ApplySort(zones, query.SortBy, query.SortDescending);
        var items = await orderedZones
            .Skip((query.Page - 1) * query.PageSize)
            .Take(query.PageSize)
            .Select(zone => new ZoneDto(
                zone.Id,
                zone.ZoneCode,
                zone.Name,
                zone.Location,
                zone.Pincode,
                zone.Description,
                zone.AssignedAdminId,
                db.Users.Where(user => user.Id == zone.AssignedAdminId)
                    .Select(user => user.DisplayName)
                    .FirstOrDefault(),
                zone.Status.ToString(),
                db.Meters.Count(meter =>
                    db.CustomerAccounts.Any(account =>
                        account.Id == meter.CustomerAccountId &&
                        account.ZoneId == zone.Id)),
                zone.Latitude,
                zone.Longitude))
            .ToListAsync(cancellationToken);

        return new PagedResultDto<ZoneDto>(items, total);
    }

    public Task<ZoneDto?> GetZoneByIdAsync(
        Guid id,
        CancellationToken cancellationToken = default)
    {
        return db.Zones
            .AsNoTracking()
            .Where(zone => zone.Id == id)
            .Select(zone => new ZoneDto(
                zone.Id,
                zone.ZoneCode,
                zone.Name,
                zone.Location,
                zone.Pincode,
                zone.Description,
                zone.AssignedAdminId,
                db.Users.Where(user => user.Id == zone.AssignedAdminId)
                    .Select(user => user.DisplayName)
                    .FirstOrDefault(),
                zone.Status.ToString(),
                db.Meters.Count(meter =>
                    db.CustomerAccounts.Any(account =>
                        account.Id == meter.CustomerAccountId &&
                        account.ZoneId == zone.Id)),
                zone.Latitude,
                zone.Longitude))
            .SingleOrDefaultAsync(cancellationToken);
    }

    public async Task<ZoneSummaryDto?> GetZoneSummaryAsync(
        Guid id,
        CancellationToken cancellationToken = default)
    {
        if (!await db.Zones.AnyAsync(zone => zone.Id == id, cancellationToken))
        {
            return null;
        }

        var totalMeters = await db.Meters.CountAsync(
            meter => db.CustomerAccounts.Any(account =>
                account.Id == meter.CustomerAccountId && account.ZoneId == id),
            cancellationToken);
        var activeMeters = await db.Meters.CountAsync(
            meter => meter.Status == MeterStatus.Active &&
                db.CustomerAccounts.Any(account =>
                    account.Id == meter.CustomerAccountId && account.ZoneId == id),
            cancellationToken);
        var consumers = await (
                from account in db.CustomerAccounts.AsNoTracking()
                join user in db.Users.AsNoTracking()
                    on account.ApplicationUserId equals user.Id
                join userRole in db.UserRoles.AsNoTracking()
                    on user.Id equals userRole.UserId
                join role in db.Roles.AsNoTracking()
                    on userRole.RoleId equals role.Id
                where account.ZoneId == id && role.Name == "End-user"
                select user.Id)
            .Distinct()
            .CountAsync(cancellationToken);
        var openAlerts = await db.Alerts.CountAsync(
            alert => alert.ZoneId == id && alert.Status != AlertStatus.Resolved,
            cancellationToken);

        return new ZoneSummaryDto(totalMeters, activeMeters, consumers, openAlerts);
    }

    private IQueryable<Zone> ApplySort(
        IQueryable<Zone> zones,
        ZoneSortField sortBy,
        bool descending)
    {
        IOrderedQueryable<Zone> ordered = (sortBy, descending) switch
        {
            (ZoneSortField.Name, false) => zones.OrderBy(zone => zone.Name),
            (ZoneSortField.Name, true) => zones.OrderByDescending(zone => zone.Name),
            (ZoneSortField.AdminName, false) => zones.OrderBy(zone =>
                db.Users.Where(user => user.Id == zone.AssignedAdminId)
                    .Select(user => user.DisplayName)
                    .FirstOrDefault()),
            (ZoneSortField.AdminName, true) => zones.OrderByDescending(zone =>
                db.Users.Where(user => user.Id == zone.AssignedAdminId)
                    .Select(user => user.DisplayName)
                    .FirstOrDefault()),
            (ZoneSortField.TotalMeters, false) => zones.OrderBy(zone =>
                db.Meters.Count(meter =>
                    db.CustomerAccounts.Any(account =>
                        account.Id == meter.CustomerAccountId &&
                        account.ZoneId == zone.Id))),
            (ZoneSortField.TotalMeters, true) => zones.OrderByDescending(zone =>
                db.Meters.Count(meter =>
                    db.CustomerAccounts.Any(account =>
                        account.Id == meter.CustomerAccountId &&
                        account.ZoneId == zone.Id))),
            (ZoneSortField.Status, false) => zones.OrderBy(zone => zone.Status),
            (ZoneSortField.Status, true) => zones.OrderByDescending(zone => zone.Status),
            (ZoneSortField.ZoneCode, false) => zones.OrderBy(zone => zone.ZoneCode),
            (ZoneSortField.ZoneCode, true) => zones.OrderByDescending(zone => zone.ZoneCode),
            _ => throw new ArgumentOutOfRangeException(nameof(sortBy))
        };

        return ordered.ThenBy(zone => zone.Id);
    }

    private static void ValidateQuery(ZoneListQuery query)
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
    }
}
