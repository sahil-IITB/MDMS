using MDMS.Application.Features.Analytics;
using MDMS.Domain.Enums;
using MDMS.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace MDMS.Infrastructure.Features.Analytics;

public sealed class EnterpriseAnalyticsQueryService(ApplicationDbContext db)
    : IEnterpriseAnalyticsQueryService
{
    private static readonly string[] EnterpriseRoles =
    [
        "Enterprise Admin",
        "Zone Admin",
        "End-user"
    ];

    public async Task<EnterpriseDashboardDto> GetDashboardAsync(
        CancellationToken cancellationToken = default)
    {
        var criticalAlerts = db.Alerts.AsNoTracking()
            .Where(alert =>
                alert.Severity == AlertSeverity.Critical &&
                alert.Status != AlertStatus.Resolved);

        var alertCount = await criticalAlerts.CountAsync(cancellationToken);
        var recentAlertRows = await (
                from alert in criticalAlerts
                join zone in db.Zones.AsNoTracking()
                    on alert.ZoneId equals zone.Id
                select new
                {
                    alert.CreatedAt,
                    alert.Id,
                    Dto = new DashboardCriticalAlertDto(
                        alert.Id,
                        alert.AlertCode,
                        alert.Type,
                        zone.Name,
                        db.Meters.Where(meter => meter.Id == alert.MeterId)
                            .Select(meter => meter.MeterNumber)
                            .FirstOrDefault() ?? string.Empty,
                        alert.Severity.ToString())
                })
            .ToListAsync(cancellationToken);
        var recentAlerts = recentAlertRows
            .OrderByDescending(row => row.CreatedAt)
            .ThenBy(row => row.Id)
            .Take(5)
            .Select(row => row.Dto)
            .ToArray();

        return new EnterpriseDashboardDto(
            await db.Zones.CountAsync(cancellationToken),
            await db.Meters.CountAsync(cancellationToken),
            alertCount,
            recentAlerts);
    }

    public async Task<IReadOnlyList<ZoneConsumptionAverageDto>> GetZoneAveragesAsync(
        CancellationToken cancellationToken = default)
    {
        var asOfDate = await GetLatestUsageDateAsync(cancellationToken);
        var startDate = asOfDate.AddDays(-29);
        var zones = await db.Zones.AsNoTracking()
            .OrderBy(zone => zone.ZoneCode)
            .Select(zone => new { zone.Id, zone.Name })
            .ToListAsync(cancellationToken);
        var dailyUsage = await GetDailyUsageAsync(startDate, asOfDate, cancellationToken);
        var usageByZone = dailyUsage
            .GroupBy(reading => reading.ZoneId)
            .ToDictionary(
                group => group.Key,
                group =>
                {
                    var perMeter = group
                        .GroupBy(reading => reading.MeterId)
                        .Select(meter => meter.Sum(reading => reading.ConsumptionKwh))
                        .ToArray();
                    var total = perMeter.Sum();
                    return (Total: total, Average: perMeter.Length == 0 ? 0m : total / perMeter.Length);
                });

        return zones.Select(zone =>
        {
            var usage = usageByZone.GetValueOrDefault(zone.Id);
            return new ZoneConsumptionAverageDto(
                zone.Id,
                zone.Id,
                zone.Name,
                usage.Average,
                usage.Total);
        }).ToArray();
    }

    public async Task<IReadOnlyList<ZoneConsumptionComparisonDto>> GetZoneComparisonAsync(
        EnterpriseReportPeriod period,
        CancellationToken cancellationToken = default)
    {
        if (!Enum.IsDefined(period))
        {
            throw new ArgumentOutOfRangeException(nameof(period));
        }

        var asOfDate = await GetLatestUsageDateAsync(cancellationToken);
        var (startDate, labels) = GetBuckets(period, asOfDate);
        var zones = await db.Zones.AsNoTracking()
            .OrderBy(zone => zone.ZoneCode)
            .Select(zone => new { zone.Id, zone.Name })
            .ToListAsync(cancellationToken);
        var dailyUsage = await GetDailyUsageAsync(startDate, asOfDate, cancellationToken);
        var totalsByZoneAndBucket = dailyUsage
            .GroupBy(reading => (reading.ZoneId, Bucket: GetBucketIndex(period, reading.ReadingDate)))
            .ToDictionary(
                group => group.Key,
                group => group.Sum(reading => reading.ConsumptionKwh));

        return labels.Select((label, index) =>
        {
            var zoneTotals = zones.ToDictionary(
                zone => zone.Name,
                zone => totalsByZoneAndBucket.GetValueOrDefault((zone.Id, index)));
            return new ZoneConsumptionComparisonDto(
                index + 1,
                period.ToString(),
                label,
                zoneTotals);
        }).ToArray();
    }

    public async Task<IReadOnlyList<UserStatusYearDto>> GetUserStatusByYearAsync(
        CancellationToken cancellationToken = default)
    {
        var users = await db.Users.AsNoTracking()
            .Where(user => db.UserRoles.Any(userRole =>
                userRole.UserId == user.Id &&
                db.Roles.Any(role =>
                    role.Id == userRole.RoleId &&
                    EnterpriseRoles.Contains(role.Name ?? string.Empty))) &&
                user.CreatedAt.HasValue)
            .Select(user => new { user.CreatedAt, user.IsActive })
            .ToListAsync(cancellationToken);

        var statusByYear = users
            .GroupBy(user => new { Year = user.CreatedAt!.Value.Year, user.IsActive })
            .GroupBy(row => row.Key.Year)
            .Select((group, index) => new UserStatusYearDto(
                index + 1,
                group.Key,
                group.Where(row => row.Key.IsActive).Sum(row => row.Count()),
                group.Where(row => !row.Key.IsActive).Sum(row => row.Count())))
            .ToArray();

        return statusByYear;
    }

    private async Task<List<DailyZoneUsage>> GetDailyUsageAsync(
        DateOnly startDate,
        DateOnly endDate,
        CancellationToken cancellationToken)
    {
        var startAt = startDate.ToDateTime(TimeOnly.MinValue, DateTimeKind.Utc);
        var endAt = endDate.AddDays(1).ToDateTime(TimeOnly.MinValue, DateTimeKind.Utc);
        List<ReadingWithZone> readings;
        if (db.Database.ProviderName == "Microsoft.EntityFrameworkCore.Sqlite")
        {
            readings = await (
                    from reading in db.MeterReadings.AsNoTracking()
                    join meter in db.Meters.AsNoTracking()
                        on reading.MeterId equals meter.Id
                    join account in db.CustomerAccounts.AsNoTracking()
                        on meter.CustomerAccountId equals (Guid?)account.Id
                    select new ReadingWithZone(
                        reading.RecordedAt,
                        account.ZoneId,
                        meter.Id,
                        reading.ConsumptionKwh))
                .ToListAsync(cancellationToken);
            readings = readings
                .Where(reading =>
                    reading.RecordedAt >= startAt && reading.RecordedAt < endAt)
                .ToList();
        }
        else
        {
            readings = await (
                    from reading in db.MeterReadings.AsNoTracking()
                    join meter in db.Meters.AsNoTracking()
                        on reading.MeterId equals meter.Id
                    join account in db.CustomerAccounts.AsNoTracking()
                        on meter.CustomerAccountId equals (Guid?)account.Id
                    where reading.RecordedAt >= startAt && reading.RecordedAt < endAt
                    select new ReadingWithZone(
                        reading.RecordedAt,
                        account.ZoneId,
                        meter.Id,
                        reading.ConsumptionKwh))
                .ToListAsync(cancellationToken);
        }

        return readings
            .Where(reading => reading.ZoneId.HasValue)
            .Select(reading => new DailyZoneUsage(
                DateOnly.FromDateTime(reading.RecordedAt.UtcDateTime),
                reading.ZoneId!.Value,
                reading.MeterId,
                reading.ConsumptionKwh))
            .ToList();
    }

    private sealed record ReadingWithZone(
        DateTimeOffset RecordedAt,
        Guid? ZoneId,
        Guid MeterId,
        decimal ConsumptionKwh);

    private async Task<DateOnly> GetLatestUsageDateAsync(
        CancellationToken cancellationToken)
    {
        DateTimeOffset? latestRecordedAt;
        if (db.Database.ProviderName == "Microsoft.EntityFrameworkCore.Sqlite")
        {
            var recordedAtValues = await db.MeterReadings
                .Select(reading => reading.RecordedAt)
                .ToListAsync(cancellationToken);
            latestRecordedAt = recordedAtValues.Count == 0
                ? null
                : recordedAtValues.Max();
        }
        else
        {
            latestRecordedAt = await db.MeterReadings
                .Select(reading => (DateTimeOffset?)reading.RecordedAt)
                .MaxAsync(cancellationToken);
        }

        return latestRecordedAt.HasValue
            ? DateOnly.FromDateTime(latestRecordedAt.Value.UtcDateTime)
            : DateOnly.FromDateTime(DateTime.UtcNow);
    }

    private static (DateOnly StartDate, string[] Labels) GetBuckets(
        EnterpriseReportPeriod period,
        DateOnly today)
    {
        return period switch
        {
            EnterpriseReportPeriod.Week => (
                today.AddDays(-(((int)today.DayOfWeek + 6) % 7)),
                ["Mon", "Tue", "Wed", "Thu", "Fri", "Sat", "Sun"]),
            EnterpriseReportPeriod.Month => (
                new DateOnly(today.Year, today.Month, 1),
                ["Week 1", "Week 2", "Week 3", "Week 4", "Week 5"]),
            EnterpriseReportPeriod.Year => (
                new DateOnly(today.Year, 1, 1),
                ["Jan", "Feb", "Mar", "Apr", "May", "Jun", "Jul", "Aug", "Sep", "Oct", "Nov", "Dec"]),
            _ => throw new ArgumentOutOfRangeException(nameof(period))
        };
    }

    private static int GetBucketIndex(EnterpriseReportPeriod period, DateOnly date)
    {
        return period switch
        {
            EnterpriseReportPeriod.Week =>
                date.DayNumber - GetMonday(date).DayNumber,
            EnterpriseReportPeriod.Month => (date.Day - 1) / 7,
            EnterpriseReportPeriod.Year => date.Month - 1,
            _ => throw new ArgumentOutOfRangeException(nameof(period))
        };
    }

    private static DateOnly GetMonday(DateOnly date)
    {
        return date.AddDays(-(((int)date.DayOfWeek + 6) % 7));
    }

    private sealed record DailyZoneUsage(
        DateOnly ReadingDate,
        Guid ZoneId,
        Guid MeterId,
        decimal ConsumptionKwh);
}
