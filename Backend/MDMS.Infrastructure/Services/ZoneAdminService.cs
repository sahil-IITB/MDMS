using System.Globalization;
using System.Text;
using MDMS.Application.Features.Auth;
using MDMS.Application.Features.Zones;
using MDMS.Domain.Entities;
using MDMS.Domain.Enums;
using MDMS.Infrastructure.Identity;
using MDMS.Infrastructure.Persistence;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.WebUtilities;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;

namespace MDMS.Infrastructure.Services;

public sealed class ZoneAdminService(
    ApplicationDbContext dbContext,
    UserManager<ApplicationUser> userManager,
    RoleManager<IdentityRole<Guid>> roleManager,
    IPasswordResetEmailSender emailSender,
    IConfiguration configuration,
    TimeProvider timeProvider,
    ILogger<ZoneAdminService> logger) : IZoneAdminService
{
    private static readonly string[] TariffPlans = ["Residential · Standard"];
    private static readonly string[] TeamRoles = ["Zone Admin", "Field Operator", "Customer Support"];
    private static readonly string[] UserStatuses = ["Active", "Invited", "Suspended"];
    private static readonly string[] AlertStatuses = ["Open", "Acknowledged", "Resolved"];

    public async Task<ZoneProfileDto?> GetProfileAsync(
        Guid administratorUserId,
        CancellationToken cancellationToken)
    {
        var zone = await GetZoneQuery(administratorUserId)
            .Include(item => item.ServiceAreas)
            .SingleOrDefaultAsync(cancellationToken);
        return zone is null ? null : await ToProfileAsync(zone, cancellationToken);
    }

    public async Task<ZoneProfileDto?> UpdateSettingsAsync(
        Guid administratorUserId,
        ZoneSettingsUpdateRequest request,
        CancellationToken cancellationToken)
    {
        var zone = await GetZoneQuery(administratorUserId)
            .Include(item => item.ServiceAreas)
            .SingleOrDefaultAsync(cancellationToken);
        if (zone is null)
        {
            return null;
        }

        zone.SyncInterval = request.SyncInterval;
        zone.AlertThreshold = request.AlertThreshold;
        zone.EmailAlerts = request.EmailAlerts;
        zone.SmsAlerts = request.SmsAlerts;
        zone.WeeklyReport = request.WeeklyReport;
        zone.MaintenanceWindow = request.MaintenanceWindow;
        await dbContext.SaveChangesAsync(cancellationToken);
        return await ToProfileAsync(zone, cancellationToken);
    }

    public async Task<ZoneSettingsDefaultsDto?> GetSettingsDefaultsAsync(
        Guid administratorUserId,
        CancellationToken cancellationToken)
    {
        var zoneId = await GetZoneQuery(administratorUserId)
            .Select(zone => (Guid?)zone.Id)
            .SingleOrDefaultAsync(cancellationToken);
        return zoneId is null
            ? null
            : new ZoneSettingsDefaultsDto(
                zoneId.Value.ToString(),
                "15 minutes",
                "20",
                true,
                false,
                true,
                "02:00–04:00");
    }

    public async Task<ZoneDashboardDto?> GetDashboardAsync(
        Guid administratorUserId,
        CancellationToken cancellationToken)
    {
        var zone = await GetZoneQuery(administratorUserId)
            .Include(item => item.ServiceAreas)
            .SingleOrDefaultAsync(cancellationToken);
        if (zone is null)
        {
            return null;
        }

        var meters = await dbContext.Meters
            .AsNoTracking()
            .Where(meter => meter.ZoneId == zone.Id)
            .ToListAsync(cancellationToken);
        var today = DateOnly.FromDateTime(timeProvider.GetUtcNow().ToOffset(ZoneOffset).DateTime);
        var monthStart = new DateOnly(today.Year, today.Month, 1);
        var weekStart = today.AddDays(-(((int)today.DayOfWeek + 6) % 7));
        var readingSamples = await dbContext.MeterReadings
            .AsNoTracking()
            .Where(reading =>
                reading.Meter.ZoneId == zone.Id &&
                reading.RecordedAt >= ToZoneDayStart(new DateOnly(today.Year, 1, 1)) &&
                reading.RecordedAt < ToZoneDayStart(today.AddDays(1)))
            .Select(reading => new { reading.RecordedAt, reading.ConsumptionKwh })
            .ToListAsync(cancellationToken);
        var readings = readingSamples
            .Select(reading => new
            {
                Day = DateOnly.FromDateTime(reading.RecordedAt.ToOffset(ZoneOffset).DateTime),
                Consumption = reading.ConsumptionKwh
            })
            .ToArray();

        var billingAccounts = dbContext.CustomerAccounts
            .Where(account => account.IsActive && account.ZoneId == zone.Id);
        var accountCount = await billingAccounts.CountAsync(cancellationToken);
        var totalBills = await dbContext.Bills
            .CountAsync(bill => bill.CustomerAccount.ZoneId == zone.Id, cancellationToken);
        var paidBills = await dbContext.Bills
            .CountAsync(
                bill => bill.CustomerAccount.ZoneId == zone.Id && bill.Status == Domain.Enums.BillStatus.Paid,
                cancellationToken);
        var totalMeters = meters.Count;
        var onlineMeters = meters.Count(meter => meter.Status == MeterStatus.Active);
        var offlineMeters = meters.Count(meter => meter.Status == MeterStatus.Offline);
        var maintenanceMeters = meters.Count(meter => meter.Status == MeterStatus.Maintenance);
        var areas = zone.ServiceAreas.Select(area => area.Name).ToArray();
        var highestCoverage = areas
            .Select(area => new
            {
                Area = area,
                Total = meters.Count(meter => meter.ServiceAddress.Contains(area, StringComparison.OrdinalIgnoreCase)),
                Online = meters.Count(meter =>
                    meter.Status == MeterStatus.Active &&
                    meter.ServiceAddress.Contains(area, StringComparison.OrdinalIgnoreCase))
            })
            .Where(area => area.Total > 0)
            .OrderByDescending(area => (decimal)area.Online / area.Total)
            .FirstOrDefault();
        var monthlyUsage = readings.Where(reading => reading.Day >= monthStart).Sum(reading => reading.Consumption);
        var yearlyUsage = readings.Sum(reading => reading.Consumption);
        var weeklyUsage = readings.Where(reading => reading.Day >= weekStart).Sum(reading => reading.Consumption);
        var previousMonthStart = monthStart.AddMonths(-1);
        var previousMonthUsage = await dbContext.MeterReadings
            .Where(reading =>
                reading.Meter.ZoneId == zone.Id &&
                reading.RecordedAt >= ToZoneDayStart(previousMonthStart) &&
                reading.RecordedAt < ToZoneDayStart(monthStart))
            .SumAsync(reading => (decimal?)reading.ConsumptionKwh, cancellationToken) ?? 0m;
        var lastSync = meters
            .Where(meter => meter.LastSyncAt.HasValue)
            .Select(meter => meter.LastSyncAt)
            .Max();
        return new ZoneDashboardDto(
            zone.Id.ToString(),
            totalMeters,
            onlineMeters,
            offlineMeters,
            maintenanceMeters,
            accountCount > 0 ? accountCount : meters.Select(meter => meter.CustomerEmail).Distinct().Count(),
            areas.Length,
            decimal.Round(monthlyUsage / 1000m, 2),
            decimal.Round(yearlyUsage / 1000m, 2),
            decimal.Round(weeklyUsage / 1000m, 2),
            readings.Length == 0 ? 0 : decimal.Round(readings.Average(reading => reading.Consumption), 2),
            0m,
            totalBills == 0 ? 0 : decimal.Round((decimal)paidBills * 100 / totalBills, 1),
            totalMeters == 0 ? 0 : decimal.Round((decimal)onlineMeters * 100 / totalMeters, 1),
            lastSync.HasValue ? FormatTimestamp(lastSync.Value) : "No meter syncs recorded",
            offlineMeters + maintenanceMeters,
            highestCoverage?.Area ?? "—",
            highestCoverage is null ? 0 : decimal.Round((decimal)highestCoverage.Online * 100 / highestCoverage.Total, 1),
            previousMonthUsage == 0
                ? 0
                : decimal.Round((monthlyUsage - previousMonthUsage) * 100 / previousMonthUsage, 1),
            0m);
    }

    public async Task<IReadOnlyList<ZoneMeterDto>?> GetMetersAsync(
        Guid administratorUserId,
        CancellationToken cancellationToken)
    {
        var zoneId = await GetZoneIdAsync(administratorUserId, cancellationToken);
        if (zoneId is null)
        {
            return null;
        }

        var meters = await dbContext.Meters
            .AsNoTracking()
            .Where(meter => meter.ZoneId == zoneId)
            .OrderBy(meter => meter.MeterNumber)
            .ToListAsync(cancellationToken);
        return meters.Select(ToMeterDto).ToArray();
    }

    public async Task<ZoneTablePage<ZoneMeterDto>?> GetMeterPageAsync(
        Guid administratorUserId, ZoneTableQuery query, CancellationToken cancellationToken)
    {
        var zoneId = await GetZoneIdAsync(administratorUserId, cancellationToken);
        if (!zoneId.HasValue) return null;

        var meters = dbContext.Meters.AsNoTracking().Where(meter => meter.ZoneId == zoneId);
        var states = await meters.GroupBy(meter => meter.Status)
            .Select(group => new { Status = group.Key, Count = group.Count() }).ToArrayAsync(cancellationToken);
        var counts = states.ToDictionary(state => state.Status.ToString(), state => state.Count);
        if (query.Search?.Trim().ToLowerInvariant() is { Length: > 0 } term)
        {
            meters = meters.Where(meter => meter.MeterNumber.ToLower().Contains(term) ||
                meter.CustomerName.ToLower().Contains(term) || meter.CustomerEmail.ToLower().Contains(term) ||
                meter.ServiceAddress.ToLower().Contains(term));
        }
        if (Enum.TryParse<MeterStatus>(query.Status, true, out var status) && Enum.IsDefined(status))
        {
            meters = meters.Where(meter => meter.Status == status);
        }
        if (!string.IsNullOrWhiteSpace(query.Type))
        {
            meters = meters.Where(meter => meter.MeterType == query.Type);
        }

        var ordered = (query.Sort, query.Descending) switch
        {
            ("customer", false) => meters.OrderBy(meter => meter.CustomerName),
            ("customer", true) => meters.OrderByDescending(meter => meter.CustomerName),
            ("lastReading", false) => meters.OrderBy(meter => meter.LastReadingKwh),
            ("lastReading", true) => meters.OrderByDescending(meter => meter.LastReadingKwh),
            (_, true) => meters.OrderByDescending(meter => meter.MeterNumber),
            _ => meters.OrderBy(meter => meter.MeterNumber)
        };
        var total = await meters.CountAsync(cancellationToken);
        var page = Math.Min(query.Page, Math.Max(1, (int)Math.Ceiling((double)total / query.PageSize)));
        var rows = await ordered.ThenBy(meter => meter.Id)
            .Skip((page - 1) * query.PageSize).Take(query.PageSize).ToArrayAsync(cancellationToken);
        return new ZoneTablePage<ZoneMeterDto>(rows.Select(ToMeterDto).ToArray(), total, page, counts);
    }

    public async Task<ZoneTablePage<ZoneConsumerDto>?> GetConsumerPageAsync(
        Guid administratorUserId, ZoneTableQuery query, CancellationToken cancellationToken)
    {
        var zoneId = await GetZoneIdAsync(administratorUserId, cancellationToken);
        if (!zoneId.HasValue) return null;

        var consumers =
            from account in dbContext.CustomerAccounts.AsNoTracking()
            join user in dbContext.Users.AsNoTracking() on account.ApplicationUserId equals user.Id
            where account.ZoneId == zoneId
            select new
            {
                user.Id, user.DisplayName, Email = user.Email ?? "", Phone = user.PhoneNumber ?? "",
                Active = account.IsActive && user.IsActive,
                MeterCount = dbContext.Meters.Count(meter => meter.CustomerAccountId == account.Id)
            };
        var states = await consumers.GroupBy(consumer => consumer.Active)
            .Select(group => new { Active = group.Key, Count = group.Count() }).ToArrayAsync(cancellationToken);
        var counts = states.ToDictionary(state => state.Active ? "Active" : "Inactive", state => state.Count);
        if (query.Search?.Trim().ToLowerInvariant() is { Length: > 0 } term)
        {
            consumers = consumers.Where(consumer => consumer.DisplayName.ToLower().Contains(term) ||
                consumer.Email.ToLower().Contains(term) || consumer.Phone.ToLower().Contains(term));
        }
        if (query.Status is "Active" or "Inactive")
        {
            var active = query.Status == "Active";
            consumers = consumers.Where(consumer => consumer.Active == active);
        }
        var ordered = (query.Sort, query.Descending) switch
        {
            ("meterCount", false) => consumers.OrderBy(consumer => consumer.MeterCount),
            ("meterCount", true) => consumers.OrderByDescending(consumer => consumer.MeterCount),
            (_, true) => consumers.OrderByDescending(consumer => consumer.DisplayName),
            _ => consumers.OrderBy(consumer => consumer.DisplayName)
        };
        var total = await consumers.CountAsync(cancellationToken);
        var page = Math.Min(query.Page, Math.Max(1, (int)Math.Ceiling((double)total / query.PageSize)));
        var rows = await ordered.ThenBy(consumer => consumer.Id)
            .Skip((page - 1) * query.PageSize).Take(query.PageSize)
            .Select(consumer => new ZoneConsumerDto(
                consumer.Id.ToString(), consumer.DisplayName, consumer.Email, consumer.Phone,
                consumer.Active ? "Active" : "Inactive", consumer.MeterCount)).ToArrayAsync(cancellationToken);
        return new ZoneTablePage<ZoneConsumerDto>(rows, total, page, counts);
    }

    public async Task<ZoneMeterDto?> GetMeterAsync(
        Guid administratorUserId,
        Guid meterId,
        CancellationToken cancellationToken)
    {
        var meter = await GetZoneQuery(administratorUserId)
            .SelectMany(zone => zone.Meters)
            .AsNoTracking()
            .SingleOrDefaultAsync(item => item.Id == meterId, cancellationToken);
        return meter is null ? null : ToMeterDto(meter);
    }

    public async Task<ZoneMeterDto?> CreateMeterAsync(
        Guid administratorUserId,
        ZoneMeterCreateRequest request,
        CancellationToken cancellationToken)
    {
        return await SaveMeterAsync(administratorUserId, null, request, cancellationToken);
    }

    public async Task<IReadOnlyList<string>?> GetUnavailableMeterNumbersAsync(
        Guid administratorUserId, IReadOnlyList<string> meterNumbers, CancellationToken cancellationToken)
    {
        var zoneId = await GetZoneIdAsync(administratorUserId, cancellationToken);
        if (!zoneId.HasValue)
        {
            return null;
        }

        var numbers = meterNumbers.Select(number => number.Trim().ToLowerInvariant()).Distinct().ToArray();
        return await dbContext.Meters.AsNoTracking().Where(meter => meter.ZoneId == zoneId && numbers.Contains(meter.MeterNumber.ToLower()))
            .Select(meter => meter.MeterNumber.ToLower()).Distinct().ToArrayAsync(cancellationToken);
    }

    public Task<ZoneMeterDto?> UpdateMeterAsync(
        Guid administratorUserId, Guid meterId, ZoneMeterCreateRequest request, CancellationToken cancellationToken) =>
        SaveMeterAsync(administratorUserId, meterId, request, cancellationToken);

    private async Task<ZoneMeterDto?> SaveMeterAsync(
        Guid administratorUserId, Guid? meterId, ZoneMeterCreateRequest request, CancellationToken cancellationToken)
    {
        var zoneId = await GetZoneIdAsync(administratorUserId, cancellationToken);
        if (zoneId is null)
        {
            return null;
        }

        var meter = meterId is Guid id
            ? await dbContext.Meters.SingleOrDefaultAsync(item => item.Id == id && item.ZoneId == zoneId, cancellationToken)
            : new Meter
            {
                Id = Guid.NewGuid(),
                ZoneId = zoneId.Value,
                InstalledOn = DateOnly.FromDateTime(timeProvider.GetUtcNow().ToOffset(ZoneOffset).DateTime)
            };
        if (meter is null)
        {
            return null;
        }

        var normalizedEmail = userManager.NormalizeEmail(request.Email.Trim());
        var owner = await (
            from account in dbContext.CustomerAccounts
            join user in dbContext.Users on account.ApplicationUserId equals user.Id
            where account.ZoneId == zoneId && user.NormalizedEmail == normalizedEmail &&
                ((account.IsActive && user.IsActive) || account.Id == meter.CustomerAccountId)
            select new { account.Id, user.DisplayName, user.Email })
            .SingleOrDefaultAsync(cancellationToken);
        if (owner is null)
        {
            throw new System.ComponentModel.DataAnnotations.ValidationException("Select an active customer from your zone.");
        }

        meter.CustomerAccountId = owner.Id;
        meter.CustomerName = owner.DisplayName;
        meter.CustomerEmail = owner.Email ?? request.Email.Trim();
        meter.MeterNumber = request.MeterNumber.Trim();
        meter.ServiceAddress = request.Address.Trim();
        meter.Address = meter.ServiceAddress;
        meter.MeterType = request.MeterType;
        meter.TariffPlan = request.TariffPlan.Trim();
        meter.Tariff = meter.TariffPlan;

        if (meterId is null)
        {
            dbContext.Meters.Add(meter);
        }
        await dbContext.SaveChangesAsync(cancellationToken);
        return ToMeterDto(meter);
    }

    public async Task<IReadOnlyList<ZoneMeterDto>?> SetMeterStatusAsync(
        Guid administratorUserId, IReadOnlyList<Guid> meterIds, bool active, CancellationToken cancellationToken)
    {
        var ids = meterIds.Distinct().ToArray();
        var meters = await GetZoneQuery(administratorUserId).SelectMany(zone => zone.Meters)
            .Where(meter => ids.Contains(meter.Id)).ToListAsync(cancellationToken);
        if (meters.Count != ids.Length)
        {
            return null;
        }

        if (active && meters.Any(meter => !meter.CustomerAccountId.HasValue))
        {
            throw new System.ComponentModel.DataAnnotations.ValidationException("Assign a customer before activating the meter.");
        }

        foreach (var meter in meters)
        {
            meter.Status = active ? MeterStatus.Active : MeterStatus.Deactivated;
            meter.IsActive = active;
        }

        await dbContext.SaveChangesAsync(cancellationToken);
        return meters.Select(ToMeterDto).ToArray();
    }

    public async Task<IReadOnlyList<ZoneMeterReadingDto>?> GetMeterReadingsAsync(
        Guid administratorUserId,
        Guid? meterId,
        CancellationToken cancellationToken)
    {
        var zoneId = await GetZoneIdAsync(administratorUserId, cancellationToken);
        if (zoneId is null)
        {
            return null;
        }

        var query = dbContext.MeterReadings
            .AsNoTracking()
            .Where(reading => reading.Meter.ZoneId == zoneId);
        if (meterId.HasValue)
        {
            query = query.Where(reading => reading.MeterId == meterId.Value);
        }

        var readings = await query
            .OrderByDescending(reading => reading.RecordedAt)
            .Take(meterId.HasValue ? 30 : 500)
            .Select(reading => new
            {
                reading.Id,
                reading.MeterId,
                reading.RecordedAt,
                reading.ReadingKwh,
                reading.ConsumptionKwh,
                reading.Signal
            })
            .ToArrayAsync(cancellationToken);
        return readings.Select(reading => new ZoneMeterReadingDto(
            reading.Id.ToString(),
            reading.MeterId.ToString(),
            DateOnly.FromDateTime(reading.RecordedAt.ToOffset(ZoneOffset).DateTime).ToString("yyyy-MM-dd"),
            reading.ReadingKwh,
            reading.ConsumptionKwh,
            reading.Signal)).ToArray();
    }

    public Task<ZoneMeterOperationDto?> RequestMeterSyncAsync(
        Guid administratorUserId,
        Guid meterId,
        CancellationToken cancellationToken) =>
        CreateMeterOperationAsync(administratorUserId, meterId, "Sync", "Queued", cancellationToken);

    public Task<ZoneMeterOperationDto?> CreateMeterServiceRequestAsync(
        Guid administratorUserId,
        Guid meterId,
        CancellationToken cancellationToken) =>
        CreateMeterOperationAsync(administratorUserId, meterId, "ServiceRequest", "Open", cancellationToken);

    public async Task<IReadOnlyList<ZoneMeterConsumptionReportRow>?> GetMeterConsumptionReportAsync(
        Guid administratorUserId, DateOnly start, DateOnly end, IReadOnlyList<Guid> meterIds, CancellationToken cancellationToken)
    {
        var zoneId = await GetZoneIdAsync(administratorUserId, cancellationToken);
        if (zoneId is null)
        {
            return null;
        }

        var startUtc = ToZoneDayStart(start);
        var endUtc = ToZoneDayStart(end.AddDays(1));
        var ids = meterIds.Distinct().ToArray();
        var result = await dbContext.Meters.AsNoTracking()
            .Where(meter => meter.ZoneId == zoneId && (ids.Length == 0 || ids.Contains(meter.Id)))
            .OrderBy(meter => meter.MeterNumber)
            .Select(meter => new ZoneMeterConsumptionReportRow(
                meter.MeterNumber,
                meter.Readings.Count(reading => reading.RecordedAt >= startUtc && reading.RecordedAt < endUtc),
                meter.Readings.Where(reading => reading.RecordedAt >= startUtc && reading.RecordedAt < endUtc)
                    .Sum(reading => reading.ConsumptionKwh)))
            .ToArrayAsync(cancellationToken);
        return ids.Length > 0 && result.Length != ids.Length ? null : result;
    }

    public async Task<IReadOnlyList<ZoneConsumptionPointDto>?> GetConsumptionAsync(
        Guid administratorUserId,
        string period,
        CancellationToken cancellationToken)
    {
        var zoneId = await GetZoneIdAsync(administratorUserId, cancellationToken);
        if (zoneId is null)
        {
            return null;
        }

        var now = timeProvider.GetUtcNow().ToOffset(ZoneOffset);
        var today = DateOnly.FromDateTime(now.DateTime);
        var hourly = period.Equals("Day", StringComparison.OrdinalIgnoreCase);
        var (start, end, previousStart, previousEnd, labels, bucket) = period.ToLowerInvariant() switch
        {
            "day" => (today, today.AddDays(1), today.AddDays(-1), today,
                Enumerable.Range(0, 24).Select(hour => $"{hour:D2}:00").ToArray(), (Func<DateOnly, int>)(_ => 0)),
            "week" => CreateWeeklyBuckets(today),
            "year" => CreateYearlyBuckets(today),
            "month" => CreateMonthlyBuckets(today),
            _ => throw new ArgumentOutOfRangeException(nameof(period), "Period must be Day, Week, Month, or Year.")
        };

        var readings = await dbContext.MeterReadings
            .AsNoTracking()
            .Where(reading =>
                reading.Meter.ZoneId == zoneId &&
                reading.RecordedAt >= ToZoneDayStart(previousStart) &&
                reading.RecordedAt < ToZoneDayStart(end))
            .Select(reading => new { reading.RecordedAt, reading.ConsumptionKwh })
            .ToListAsync(cancellationToken);
        var current = new decimal[labels.Length];
        var previous = new decimal[labels.Length];
        foreach (var reading in readings)
        {
            var local = reading.RecordedAt.ToOffset(ZoneOffset);
            var day = DateOnly.FromDateTime(local.DateTime);
            var isCurrent = day >= start && day < end;
            var index = hourly ? local.Hour : bucket(day);
            if (index >= 0 && index < labels.Length)
            {
                if (isCurrent)
                {
                    current[index] += reading.ConsumptionKwh;
                }
                else if (day >= previousStart && day < previousEnd)
                {
                    previous[index] += reading.ConsumptionKwh;
                }
            }
        }
        return labels.Select((label, index) => new ZoneConsumptionPointDto(
            label,
            decimal.Round(current[index] / 1000m, 4),
            decimal.Round(previous[index] / 1000m, 4))).ToArray();
    }

    public async Task<IReadOnlyList<ZoneAreaUsageDto>?> GetAreaUsageAsync(
        Guid administratorUserId,
        CancellationToken cancellationToken)
    {
        var zone = await GetZoneQuery(administratorUserId)
            .Include(item => item.ServiceAreas)
            .SingleOrDefaultAsync(cancellationToken);
        if (zone is null)
        {
            return null;
        }

        var meters = await dbContext.Meters
            .AsNoTracking()
            .Where(meter => meter.ZoneId == zone.Id)
            .ToArrayAsync(cancellationToken);
        return zone.ServiceAreas
            .Select(area => new ZoneAreaUsageDto(
                area.Id.ToString(),
                area.Name,
                decimal.Round(meters
                    .Where(meter => meter.ServiceAddress.Contains(area.Name, StringComparison.OrdinalIgnoreCase))
                    .Sum(meter => meter.MonthlyUsageKwh) / 1000m, 2)))
            .ToArray();
    }

    public async Task<IReadOnlyList<ZoneReportDto>?> GetReportsAsync(
        Guid administratorUserId,
        CancellationToken cancellationToken)
    {
        var zoneId = await GetZoneIdAsync(administratorUserId, cancellationToken);
        return zoneId is null
            ? null
            :
            [
                new ZoneReportDto("consumption", "Monthly energy and billing summary", "Usage, billing, and collection performance", "Updated from live records", "consumption"),
                new ZoneReportDto("meters", "Meter health and connectivity", "Offline devices, signal health, and sync history", "Updated from live records", "meters"),
                new ZoneReportDto("users", "Zone team access summary", "Team roles and access status", "Updated from live records", "users")
            ];
    }

    public Task<IReadOnlyList<ZoneTariffPlanDto>> GetTariffPlansAsync(CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        return Task.FromResult<IReadOnlyList<ZoneTariffPlanDto>>(
            TariffPlans.Select((name, index) => new ZoneTariffPlanDto($"tariff-{index + 1}", name)).ToArray());
    }

    public async Task<IReadOnlyList<ZoneUserDto>?> GetUsersAsync(
        Guid administratorUserId,
        CancellationToken cancellationToken)
    {
        var zoneId = await GetZoneIdAsync(administratorUserId, cancellationToken);
        if (zoneId is null)
        {
            return null;
        }

        var members = await dbContext.ZoneTeamMembers
            .AsNoTracking()
            .Where(member => member.ZoneId == zoneId)
            .OrderBy(member => member.Name)
            .ToArrayAsync(cancellationToken);
        return members.Select(ToUserDto).ToArray();
    }

    public async Task<IReadOnlyList<ZoneConsumerDto>?> GetConsumersAsync(
        Guid administratorUserId,
        CancellationToken cancellationToken)
    {
        var zoneId = await GetZoneIdAsync(administratorUserId, cancellationToken);
        if (zoneId is null)
        {
            return null;
        }

        return await (
            from account in dbContext.CustomerAccounts.AsNoTracking()
            join user in dbContext.Users.AsNoTracking()
                on account.ApplicationUserId equals user.Id
            where account.ZoneId == zoneId
            orderby user.DisplayName
            select new ZoneConsumerDto(
                user.Id.ToString(),
                user.DisplayName,
                user.Email ?? string.Empty,
                user.PhoneNumber ?? string.Empty,
                account.IsActive && user.IsActive ? "Active" : "Inactive",
                dbContext.Meters.Count(meter => meter.CustomerAccountId == account.Id)))
            .ToArrayAsync(cancellationToken);
    }

    public async Task<ZoneConsumerCreateResult?> CreateConsumerAsync(
        Guid administratorUserId, string name, string email, string phone, CancellationToken cancellationToken)
    {
        var zone = await GetZoneQuery(administratorUserId).Select(item => new { item.Id, item.Name })
            .SingleOrDefaultAsync(cancellationToken);
        if (zone is null)
        {
            return null;
        }

        email = email.Trim();
        if (await userManager.FindByEmailAsync(email) is not null)
        {
            throw new ZoneUserAlreadyExistsException();
        }

        var user = new ApplicationUser
        {
            Id = Guid.NewGuid(),
            UserName = email,
            Email = email,
            DisplayName = name.Trim(),
            PhoneNumber = phone.Trim(),
            ZoneId = zone.Id
        };

        await using (var transaction = await dbContext.Database.BeginTransactionAsync(cancellationToken))
        {
            var result = await userManager.CreateAsync(user);
            if (result.Errors.Any(error => error.Code is "DuplicateEmail" or "DuplicateUserName"))
            {
                throw new ZoneUserAlreadyExistsException();
            }
            EnsureIdentitySucceeded(result, "create the consumer account");
            if (!await roleManager.RoleExistsAsync("End-user"))
            {
                EnsureIdentitySucceeded(await roleManager.CreateAsync(new IdentityRole<Guid>("End-user")), "create the consumer role");
            }
            EnsureIdentitySucceeded(await userManager.AddToRoleAsync(user, "End-user"), "assign the consumer role");

            dbContext.CustomerAccounts.Add(new CustomerAccount
            {
                Id = Guid.NewGuid(),
                ApplicationUserId = user.Id,
                ZoneId = zone.Id,
                ZoneName = zone.Name
            });
            await AddConsumerAuditAsync(administratorUserId, "Created consumer", user, cancellationToken);
            await dbContext.SaveChangesAsync(cancellationToken);
            await transaction.CommitAsync(cancellationToken);
        }

        var sent = true;
        try
        {
            var resetPageUrl = configuration["Auth:PasswordReset:ResetPageUrl"]?.TrimEnd('/');
            if (string.IsNullOrWhiteSpace(resetPageUrl))
            {
                throw new InvalidOperationException("Configure Auth:PasswordReset:ResetPageUrl to send MDMS account setup emails.");
            }
            var token = await userManager.GeneratePasswordResetTokenAsync(user);
            var encodedToken = WebEncoders.Base64UrlEncode(Encoding.UTF8.GetBytes(token));
            var setupLink = $"{resetPageUrl}/{Uri.EscapeDataString(encodedToken)}?email={Uri.EscapeDataString(email)}";
            await emailSender.SendAccountSetupLinkAsync(email, setupLink);
        }
        catch (Exception failure)
        {
            logger.LogWarning("MDMS account setup email failed for user {UserId} ({FailureType}).", user.Id, failure.GetType().Name);
            sent = false;
        }

        return new ZoneConsumerCreateResult(
            new ZoneConsumerDto(user.Id.ToString(), user.DisplayName, email, user.PhoneNumber ?? "", "Active", 0), sent);
    }

    public async Task<ZoneConsumerDto?> UpdateConsumerAsync(
        Guid administratorUserId, Guid consumerId, string? name, string? phone, bool? active, CancellationToken cancellationToken)
    {
        var zoneId = await GetZoneIdAsync(administratorUserId, cancellationToken);
        if (!zoneId.HasValue)
        {
            return null;
        }

        var record = await (
            from account in dbContext.CustomerAccounts
            join user in dbContext.Users on account.ApplicationUserId equals user.Id
            where account.ZoneId == zoneId && user.Id == consumerId
            select new { Account = account, User = user }).SingleOrDefaultAsync(cancellationToken);
        if (record is null)
        {
            return null;
        }

        var meterCount = await dbContext.Meters.CountAsync(meter => meter.CustomerAccountId == record.Account.Id, cancellationToken);
        if (active is bool requested && requested == record.Account.IsActive && requested == record.User.IsActive)
        {
            return new ZoneConsumerDto(consumerId.ToString(), record.User.DisplayName, record.User.Email ?? "",
                record.User.PhoneNumber ?? "", requested ? "Active" : "Inactive", meterCount);
        }

        var action = "Edited consumer";
        if (active is bool isActive)
        {
            action = isActive ? "Activated consumer" : "Deactivated consumer";
            record.Account.IsActive = isActive;
            record.User.IsActive = isActive;
            record.User.DeactivatedAt = isActive ? null : timeProvider.GetUtcNow();
            record.User.SecurityStamp = Guid.NewGuid().ToString();
        }
        else
        {
            record.User.DisplayName = name!.Trim();
            if (record.User.PhoneNumber != phone!.Trim())
            {
                record.User.PhoneNumber = phone.Trim();
                record.User.PhoneNumberConfirmed = false;
            }

            var meters = await dbContext.Meters.Where(meter => meter.CustomerAccountId == record.Account.Id)
                .ToListAsync(cancellationToken);
            foreach (var meter in meters)
            {
                meter.CustomerName = record.User.DisplayName;
            }
        }

        await AddConsumerAuditAsync(administratorUserId, action, record.User, cancellationToken);
        EnsureIdentitySucceeded(await userManager.UpdateAsync(record.User), "update the consumer account");
        return new ZoneConsumerDto(consumerId.ToString(), record.User.DisplayName, record.User.Email ?? "",
            record.User.PhoneNumber ?? "", record.Account.IsActive && record.User.IsActive ? "Active" : "Inactive", meterCount);
    }

    private async Task AddConsumerAuditAsync(Guid actorId, string action, ApplicationUser consumer, CancellationToken cancellationToken)
    {
        var actorName = await dbContext.Users.Where(user => user.Id == actorId)
            .Select(user => user.DisplayName).SingleAsync(cancellationToken);
        var id = Guid.NewGuid();
        dbContext.AuditLogs.Add(new AuditLog
        {
            Id = id,
            LogCode = $"LOG-{id:N}"[..20],
            Timestamp = timeProvider.GetUtcNow(),
            UserId = actorId,
            UserDisplayName = actorName,
            Action = action,
            Resource = consumer.DisplayName,
            Status = AuditLogStatus.Success
        });
    }

    public async Task<ZoneUserDto?> InviteUserAsync(
        Guid administratorUserId,
        ZoneUserInviteRequest request,
        CancellationToken cancellationToken)
    {
        var zone = await GetZoneQuery(administratorUserId)
            .SingleOrDefaultAsync(cancellationToken);
        if (zone is null)
        {
            return null;
        }

        var email = request.Email.Trim();
        var existingMember = await dbContext.ZoneTeamMembers
            .AnyAsync(member => member.ZoneId == zone.Id && member.Email == email, cancellationToken);
        if (existingMember || await userManager.FindByEmailAsync(email) is not null)
        {
            throw new ZoneUserAlreadyExistsException();
        }

        var user = new ApplicationUser
        {
            Id = Guid.NewGuid(),
            UserName = email,
            Email = email,
            PhoneNumber = request.Phone.Trim(),
            DisplayName = request.Name.Trim(),
            IsActive = true
        };
        var createResult = await userManager.CreateAsync(user);
        EnsureIdentitySucceeded(createResult, "create the invited account");

        try
        {
            var role = request.Role;
            var existingRole = await roleManager.FindByNameAsync(role);
            if (existingRole is null)
            {
                var roleResult = await roleManager.CreateAsync(new IdentityRole<Guid>(role));
                EnsureIdentitySucceeded(roleResult, "create the invited role");
            }

            var addRoleResult = await userManager.AddToRoleAsync(user, role);
            EnsureIdentitySucceeded(addRoleResult, "assign the invited role");

            var resetPageUrl = configuration["Auth:PasswordReset:ResetPageUrl"]?.TrimEnd('/');
            if (string.IsNullOrWhiteSpace(resetPageUrl))
            {
                throw new InvalidOperationException(
                    "Configure Auth:PasswordReset:ResetPageUrl before inviting zone team members.");
            }

            var identityToken = await userManager.GeneratePasswordResetTokenAsync(user);
            var encodedToken = WebEncoders.Base64UrlEncode(Encoding.UTF8.GetBytes(identityToken));
            var resetLink =
                $"{resetPageUrl}/{Uri.EscapeDataString(encodedToken)}?email={Uri.EscapeDataString(email)}";
            await emailSender.SendPasswordResetLinkAsync(email, resetLink, cancellationToken);

            var member = new ZoneTeamMember
            {
                Id = Guid.NewGuid(),
                ZoneId = zone.Id,
                ApplicationUserId = user.Id,
                Name = request.Name.Trim(),
                Email = email,
                Phone = request.Phone.Trim(),
                Role = role,
                Status = "Invited",
                JoinedOn = DateOnly.FromDateTime(timeProvider.GetUtcNow().ToOffset(ZoneOffset).DateTime)
            };
            dbContext.ZoneTeamMembers.Add(member);
            await dbContext.SaveChangesAsync(cancellationToken);
            return ToUserDto(member);
        }
        catch
        {
            foreach (var entry in dbContext.ChangeTracker.Entries<ZoneTeamMember>()
                         .Where(entry => entry.State == EntityState.Added))
            {
                entry.State = EntityState.Detached;
            }

            var deleteResult = await userManager.DeleteAsync(user);
            if (!deleteResult.Succeeded)
            {
                throw new InvalidOperationException(
                    "The invitation failed and the new account could not be removed. Contact an administrator.");
            }

            throw;
        }
    }

    public async Task<ZoneUserDto?> UpdateUserStatusAsync(
        Guid administratorUserId,
        Guid memberId,
        string status,
        CancellationToken cancellationToken)
    {
        var member = await GetZoneQuery(administratorUserId)
            .SelectMany(zone => zone.TeamMembers)
            .SingleOrDefaultAsync(item => item.Id == memberId, cancellationToken);
        if (member is null)
        {
            return null;
        }
        if (status == "Suspended" && member.ApplicationUserId == administratorUserId)
        {
            throw new ZoneAdminSelfSuspensionException();
        }

        member.Status = status;
        if (member.ApplicationUserId.HasValue)
        {
            var applicationUser = await userManager.FindByIdAsync(member.ApplicationUserId.Value.ToString());
            if (applicationUser is not null)
            {
                applicationUser.IsActive = status != "Suspended";
                applicationUser.DeactivatedAt = applicationUser.IsActive ? null : timeProvider.GetUtcNow();
                var updateResult = await userManager.UpdateAsync(applicationUser);
                EnsureIdentitySucceeded(updateResult, "update the team member account");
            }
        }

        await dbContext.SaveChangesAsync(cancellationToken);
        return ToUserDto(member);
    }

    public async Task<IReadOnlyList<ZoneAlertDto>?> GetAlertsAsync(
        Guid administratorUserId,
        CancellationToken cancellationToken)
    {
        var zoneId = await GetZoneIdAsync(administratorUserId, cancellationToken);
        if (zoneId is null)
        {
            return null;
        }

        var alerts = await dbContext.ZoneAlerts
            .AsNoTracking()
            .Where(alert => alert.ZoneId == zoneId)
            .OrderByDescending(alert => alert.CreatedAt)
            .ToArrayAsync(cancellationToken);
        return alerts.Select(ToAlertDto).ToArray();
    }

    public async Task<ZoneTablePage<ZoneAlertDto>?> GetAlertPageAsync(
        Guid administratorUserId, ZoneTableQuery query, CancellationToken cancellationToken)
    {
        var zoneId = await GetZoneIdAsync(administratorUserId, cancellationToken);
        if (!zoneId.HasValue) return null;

        var alerts = dbContext.ZoneAlerts.AsNoTracking().Where(alert => alert.ZoneId == zoneId);
        var states = await alerts.GroupBy(alert => alert.Status)
            .Select(group => new { Status = group.Key, Count = group.Count() }).ToArrayAsync(cancellationToken);
        if (query.Search?.Trim().ToLowerInvariant() is { Length: > 0 } term)
        {
            alerts = alerts.Where(alert => alert.Title.ToLower().Contains(term) ||
                alert.Detail.ToLower().Contains(term) || alert.MeterNumber.ToLower().Contains(term) ||
                alert.Location.ToLower().Contains(term));
        }

        if (!string.IsNullOrWhiteSpace(query.Status))
        {
            alerts = alerts.Where(alert => alert.Status == query.Status);
        }
        if (!string.IsNullOrWhiteSpace(query.Type))
        {
            alerts = alerts.Where(alert => alert.Severity == query.Type);
        }

        var ordered = (query.Sort, query.Descending) switch
        {
            ("title", false) => alerts.OrderBy(alert => alert.Title),
            ("title", true) => alerts.OrderByDescending(alert => alert.Title),
            (_, true) => alerts.OrderByDescending(alert => alert.CreatedAt),
            _ => alerts.OrderBy(alert => alert.CreatedAt)
        };
        var total = await alerts.CountAsync(cancellationToken);
        var page = Math.Min(query.Page, Math.Max(1, (int)Math.Ceiling((double)total / query.PageSize)));
        var rows = await ordered.ThenBy(alert => alert.Id)
            .Skip((page - 1) * query.PageSize).Take(query.PageSize).ToArrayAsync(cancellationToken);
        return new ZoneTablePage<ZoneAlertDto>(rows.Select(ToAlertDto).ToArray(), total, page,
            states.ToDictionary(state => state.Status, state => state.Count));
    }

    public async Task<ZoneAlertDto?> UpdateAlertStatusAsync(
        Guid administratorUserId,
        Guid alertId,
        string status,
        CancellationToken cancellationToken)
    {
        var alert = await GetZoneQuery(administratorUserId)
            .SelectMany(zone => zone.Alerts)
            .SingleOrDefaultAsync(item => item.Id == alertId, cancellationToken);
        if (alert is null)
        {
            return null;
        }

        alert.Status = status;
        await dbContext.SaveChangesAsync(cancellationToken);
        return ToAlertDto(alert);
    }

    public static bool IsValidMeterType(string value) =>
        value is "Smart meter" or "Prepaid meter";

    public static bool IsValidUserRole(string value) => TeamRoles.Contains(value, StringComparer.Ordinal);

    public static bool IsValidUserStatus(string value) => UserStatuses.Contains(value, StringComparer.Ordinal);

    public static bool IsValidAlertStatus(string value) => AlertStatuses.Contains(value, StringComparer.Ordinal);

    private IQueryable<Zone> GetZoneQuery(Guid administratorUserId) =>
        dbContext.Zones.Where(zone =>
            dbContext.Users.Any(user => user.Id == administratorUserId && user.IsActive) &&
            (zone.AdministratorUserId == administratorUserId ||
             zone.TeamMembers.Any(member =>
                 member.ApplicationUserId == administratorUserId &&
                 member.Role == "Zone Admin" &&
                 member.Status == "Active")));

    private Task<Guid?> GetZoneIdAsync(Guid administratorUserId, CancellationToken cancellationToken) =>
        GetZoneQuery(administratorUserId)
            .Select(zone => (Guid?)zone.Id)
            .SingleOrDefaultAsync(cancellationToken);

    private async Task<ZoneMeterOperationDto?> CreateMeterOperationAsync(
        Guid administratorUserId,
        Guid meterId,
        string type,
        string status,
        CancellationToken cancellationToken)
    {
        var meter = await GetZoneQuery(administratorUserId)
            .SelectMany(zone => zone.Meters)
            .SingleOrDefaultAsync(item => item.Id == meterId, cancellationToken);
        if (meter is null)
        {
            return null;
        }

        var operation = new ZoneMeterOperation
        {
            Id = Guid.NewGuid(),
            ZoneId = meter.ZoneId
                ?? throw new InvalidOperationException("The selected meter is not assigned to a zone."),
            MeterId = meter.Id,
            Type = type,
            Status = status,
            CreatedAt = timeProvider.GetUtcNow()
        };
        dbContext.ZoneMeterOperations.Add(operation);
        await dbContext.SaveChangesAsync(cancellationToken);
        return new ZoneMeterOperationDto(
            operation.Id.ToString(),
            meter.Id.ToString(),
            operation.Type,
            operation.Status,
            FormatTimestamp(operation.CreatedAt));
    }

    private async Task<ZoneProfileDto> ToProfileAsync(Zone zone, CancellationToken cancellationToken)
    {
        var administrator = await dbContext.Users
            .AsNoTracking()
            .Where(user => user.Id == zone.AdministratorUserId)
            .Select(user => user.DisplayName)
            .SingleOrDefaultAsync(cancellationToken) ?? string.Empty;
        return new ZoneProfileDto(
            zone.Id.ToString(),
            zone.Name,
            zone.Code,
            zone.Region,
            administrator,
            zone.ServiceAreas.Select(area => area.Name).ToArray(),
            zone.SyncInterval,
            zone.AlertThreshold.ToString(CultureInfo.InvariantCulture),
            zone.EmailAlerts,
            zone.SmsAlerts,
            zone.WeeklyReport,
            zone.MaintenanceWindow);
    }

    private static ZoneMeterDto ToMeterDto(Meter meter) =>
        new(
            meter.Id.ToString(),
            meter.MeterNumber,
            meter.CustomerName,
            meter.CustomerEmail,
            meter.ServiceAddress,
            meter.MeterType,
            meter.Status.ToString(),
            meter.LastReadingKwh,
            meter.LastSyncAt is null ? "Not synced yet" : FormatTimestamp(meter.LastSyncAt.Value),
            meter.MonthlyUsageKwh,
            meter.InstalledOn?.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture) ?? string.Empty,
            meter.TariffPlan);

    private static ZoneUserDto ToUserDto(ZoneTeamMember member) =>
        new(
            member.Id.ToString(),
            member.Name,
            member.Email,
            member.Phone,
            member.Role,
            member.Status,
            member.LastActiveAt is null
                ? member.Status == "Invited" ? "Invite pending" : "No activity recorded"
                : FormatTimestamp(member.LastActiveAt.Value),
            member.JoinedOn.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture));

    private static ZoneAlertDto ToAlertDto(ZoneAlert alert) =>
        new(
            alert.Id.ToString(),
            alert.Title,
            alert.Detail,
            alert.MeterNumber,
            alert.Location,
            alert.Severity,
            alert.Status,
            FormatTimestamp(alert.CreatedAt));

    private static string FormatTimestamp(DateTimeOffset value)
    {
        var local = value.ToLocalTime();
        var day = local.Date == DateTime.Today ? "Today" :
            local.Date == DateTime.Today.AddDays(-1) ? "Yesterday" :
            local.ToString("MMM d", CultureInfo.InvariantCulture);
        return $"{day}, {local.ToString("h:mm tt", CultureInfo.InvariantCulture)}";
    }

    private static (
        DateOnly Start,
        DateOnly End,
        DateOnly PreviousStart,
        DateOnly PreviousEnd,
        string[] Labels,
        Func<DateOnly, int> Bucket) CreateWeeklyBuckets(DateOnly today)
    {
        var start = today.AddDays(-(((int)today.DayOfWeek + 6) % 7));
        var previousStart = start.AddDays(-7);
        return (
            start,
            today.AddDays(1),
            previousStart,
            start,
            ["Mon", "Tue", "Wed", "Thu", "Fri", "Sat", "Sun"],
            date => ((int)date.DayOfWeek + 6) % 7);
    }

    private static (
        DateOnly Start,
        DateOnly End,
        DateOnly PreviousStart,
        DateOnly PreviousEnd,
        string[] Labels,
        Func<DateOnly, int> Bucket) CreateMonthlyBuckets(DateOnly today)
    {
        var start = new DateOnly(today.Year, today.Month, 1);
        return (
            start,
            start.AddMonths(1),
            start.AddMonths(-1),
            start,
            ["Week 1", "Week 2", "Week 3", "Week 4", "Week 5"],
            date => (date.Day - 1) / 7);
    }

    private static (
        DateOnly Start,
        DateOnly End,
        DateOnly PreviousStart,
        DateOnly PreviousEnd,
        string[] Labels,
        Func<DateOnly, int> Bucket) CreateYearlyBuckets(DateOnly today)
    {
        var start = new DateOnly(today.Year, 1, 1);
        var previousStart = start.AddYears(-1);
        return (
            start,
            today.AddDays(1),
            previousStart,
            start,
            Enumerable.Range(1, 12)
                .Select(month => CultureInfo.InvariantCulture.DateTimeFormat.GetAbbreviatedMonthName(month))
                .ToArray(),
            date => date.Month - 1);
    }

    private static void EnsureIdentitySucceeded(IdentityResult result, string operation)
    {
        if (result.Succeeded)
        {
            return;
        }

        var errors = string.Join("; ", result.Errors.Select(error => error.Description));
        throw new InvalidOperationException($"Could not {operation}: {errors}");
    }

    private static readonly TimeSpan ZoneOffset = TimeSpan.FromMinutes(330);

    private static DateTimeOffset ToZoneDayStart(DateOnly date) =>
        new DateTimeOffset(date.ToDateTime(TimeOnly.MinValue), ZoneOffset).ToUniversalTime();

}
