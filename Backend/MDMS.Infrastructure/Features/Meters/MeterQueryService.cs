using MDMS.Application.Features.Meters;
using MDMS.Application.Features.Zones;
using MDMS.Domain.Entities;
using MDMS.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace MDMS.Infrastructure.Features.Meters;

public sealed class MeterQueryService(ApplicationDbContext db) : IMeterQueryService
{
    public async Task<PagedResultDto<MeterDto>> GetMetersAsync(
        MeterListQuery query,
        CancellationToken cancellationToken = default)
    {
        ValidateQuery(query);

        IQueryable<Meter> meters = db.Meters
            .AsNoTracking()
            .Where(meter => meter.CustomerAccountId.HasValue);
        if (query.ZoneId.HasValue)
        {
            meters = meters.Where(meter =>
                db.CustomerAccounts.Any(account =>
                    account.Id == meter.CustomerAccountId &&
                    account.ZoneId == query.ZoneId.Value));
        }

        if (query.Status.HasValue)
        {
            meters = meters.Where(meter => meter.Status == query.Status.Value);
        }

        var search = query.Search?.Trim().ToLowerInvariant();
        if (!string.IsNullOrEmpty(search))
        {
            meters = meters.Where(meter =>
                meter.MeterNumber.ToLower().Contains(search) ||
                db.CustomerAccounts.Any(account =>
                    account.Id == meter.CustomerAccountId &&
                    db.Users.Any(user =>
                        user.Id == account.ApplicationUserId &&
                        user.DisplayName.ToLower().Contains(search))));
        }

        var total = await meters.CountAsync(cancellationToken);
        var orderedMeters = ApplySort(meters, query.SortBy, query.SortDescending);
        if (db.Database.ProviderName == "Microsoft.EntityFrameworkCore.Sqlite")
        {
            var sortByLastReading = query.SortBy == MeterSortField.LastReading;
            var sqliteMeters = sortByLastReading
                ? ProjectMeters(db, meters)
                : ProjectMeters(
                    db,
                    orderedMeters
                        .Skip((query.Page - 1) * query.PageSize)
                        .Take(query.PageSize));
            var sqliteRows = await sqliteMeters.ToListAsync(cancellationToken);
            sqliteRows = await AddLatestReadingsAsync(sqliteRows, cancellationToken);

            if (sortByLastReading)
            {
                sqliteRows = (query.SortDescending
                        ? sqliteRows.OrderByDescending(row => row.LastReading)
                        : sqliteRows.OrderBy(row => row.LastReading))
                    .ThenBy(row => row.Id)
                    .Skip((query.Page - 1) * query.PageSize)
                    .Take(query.PageSize)
                    .ToList();
            }

            return new PagedResultDto<MeterDto>(sqliteRows, total);
        }

        var rows = await orderedMeters
            .Skip((query.Page - 1) * query.PageSize)
            .Take(query.PageSize)
            .Select(meter => new MeterDto(
                meter.Id,
                meter.MeterNumber,
                db.CustomerAccounts.Where(account => account.Id == meter.CustomerAccountId)
                    .Select(account => account.ApplicationUserId)
                    .First(),
                db.Users.Where(user =>
                        user.Id == db.CustomerAccounts
                            .Where(account => account.Id == meter.CustomerAccountId)
                            .Select(account => account.ApplicationUserId)
                            .First())
                    .Select(user => user.DisplayName)
                    .First(),
                db.CustomerAccounts.Where(account => account.Id == meter.CustomerAccountId)
                    .Select(account => account.ZoneId)
                    .FirstOrDefault(),
                db.Zones.Where(zone => zone.Id ==
                        db.CustomerAccounts
                            .Where(account => account.Id == meter.CustomerAccountId)
                            .Select(account => account.ZoneId)
                            .FirstOrDefault())
                    .Select(zone => zone.Name)
                    .FirstOrDefault(),
                meter.Status.ToString(),
                meter.Address,
                meter.InstalledOn,
                meter.Tariff,
                db.MeterReadings
                    .Where(reading => reading.MeterId == meter.Id)
                    .Max(reading => (DateTimeOffset?)reading.RecordedAt),
                db.MeterReadings
                    .Where(reading =>
                        reading.MeterId == meter.Id &&
                        reading.RecordedAt == db.MeterReadings
                            .Where(latest => latest.MeterId == meter.Id)
                            .Max(latest => (DateTimeOffset?)latest.RecordedAt))
                    .Max(reading => (decimal?)reading.ReadingKwh)))
            .ToListAsync(cancellationToken);

        return new PagedResultDto<MeterDto>(rows, total);
    }

    private IOrderedQueryable<Meter> ApplySort(
        IQueryable<Meter> meters,
        MeterSortField sortBy,
        bool descending)
    {
        IOrderedQueryable<Meter> ordered = (sortBy, descending) switch
        {
            (MeterSortField.OwnerName, false) => meters.OrderBy(meter =>
                db.Users.Where(user => user.Id ==
                        db.CustomerAccounts
                            .Where(account => account.Id == meter.CustomerAccountId)
                            .Select(account => account.ApplicationUserId)
                            .First())
                    .Select(user => user.DisplayName)
                    .First()),
            (MeterSortField.OwnerName, true) => meters.OrderByDescending(meter =>
                db.Users.Where(user => user.Id ==
                        db.CustomerAccounts
                            .Where(account => account.Id == meter.CustomerAccountId)
                            .Select(account => account.ApplicationUserId)
                            .First())
                    .Select(user => user.DisplayName)
                    .First()),
            (MeterSortField.Status, false) => meters.OrderBy(meter => meter.Status),
            (MeterSortField.Status, true) => meters.OrderByDescending(meter => meter.Status),
            (MeterSortField.LastReading, false) => meters.OrderBy(meter =>
                db.MeterReadings
                    .Where(reading => reading.MeterId == meter.Id)
                    .Max(reading => (DateTimeOffset?)reading.RecordedAt)),
            (MeterSortField.LastReading, true) => meters.OrderByDescending(meter =>
                db.MeterReadings
                    .Where(reading => reading.MeterId == meter.Id)
                    .Max(reading => (DateTimeOffset?)reading.RecordedAt)),
            (MeterSortField.MeterNo, false) => meters.OrderBy(meter => meter.MeterNumber),
            (MeterSortField.MeterNo, true) => meters.OrderByDescending(meter => meter.MeterNumber),
            _ => throw new ArgumentOutOfRangeException(nameof(sortBy))
        };

        return ordered.ThenBy(meter => meter.Id);
    }

    private static IQueryable<MeterDto> ProjectMeters(
        ApplicationDbContext db,
        IQueryable<Meter> meters)
    {
        return meters.Select(meter => new MeterDto(
            meter.Id,
            meter.MeterNumber,
            db.CustomerAccounts.Where(account => account.Id == meter.CustomerAccountId)
                .Select(account => account.ApplicationUserId)
                .First(),
            db.Users.Where(user =>
                    user.Id == db.CustomerAccounts
                        .Where(account => account.Id == meter.CustomerAccountId)
                        .Select(account => account.ApplicationUserId)
                        .First())
                .Select(user => user.DisplayName)
                .First(),
            db.CustomerAccounts.Where(account => account.Id == meter.CustomerAccountId)
                .Select(account => account.ZoneId)
                .FirstOrDefault(),
            db.Zones.Where(zone => zone.Id ==
                    db.CustomerAccounts
                        .Where(account => account.Id == meter.CustomerAccountId)
                        .Select(account => account.ZoneId)
                        .FirstOrDefault())
                .Select(zone => zone.Name)
                .FirstOrDefault(),
            meter.Status.ToString(),
            meter.Address,
            meter.InstalledOn,
            meter.Tariff,
            null,
            null));
    }

    private async Task<List<MeterDto>> AddLatestReadingsAsync(
        List<MeterDto> rows,
        CancellationToken cancellationToken)
    {
        if (rows.Count == 0)
        {
            return rows;
        }

        var meterIds = rows.Select(row => row.Id).ToArray();
        var readings = await db.MeterReadings
            .Where(reading => meterIds.Contains(reading.MeterId))
            .Select(reading => new LatestReading(
                reading.MeterId,
                reading.RecordedAt,
                reading.ReadingKwh))
            .ToListAsync(cancellationToken);
        var latestByMeter = readings
            .GroupBy(reading => reading.MeterId)
            .ToDictionary(
                group => group.Key,
                group => group
                    .OrderByDescending(reading => reading.RecordedAt)
                    .First());

        return rows
            .Select(row => latestByMeter.TryGetValue(row.Id, out var latest)
                ? row with
                {
                    LastReading = latest.RecordedAt,
                    LastReadingKwh = latest.ReadingKwh
                }
                : row)
            .ToList();
    }

    private sealed record LatestReading(
        Guid MeterId,
        DateTimeOffset RecordedAt,
        decimal ReadingKwh);

    private static void ValidateQuery(MeterListQuery query)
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
