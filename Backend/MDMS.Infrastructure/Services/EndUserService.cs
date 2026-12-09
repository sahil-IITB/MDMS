using System.Globalization;
using MDMS.Application.Features.EndUser;
using MDMS.Domain.Billing;
using MDMS.Domain.Entities;
using MDMS.Domain.Enums;
using MDMS.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace MDMS.Infrastructure.Services;

public sealed class EndUserService(
    ApplicationDbContext dbContext,
    TimeProvider timeProvider) : IEndUserService
{
    public async Task<DashboardSummaryDto?> GetDashboardAsync(
        Guid applicationUserId,
        CancellationToken cancellationToken)
    {
        var account = await GetAccountAsync(applicationUserId, cancellationToken);
        if (account is null)
        {
            return null;
        }

        // Dashboard date boundaries follow the customer's local calendar day, then convert to UTC for querying readings.
        var timeZone = TimeZoneInfo.FindSystemTimeZoneById(account.TimeZoneId);
        var today = ToLocalDate(timeProvider.GetUtcNow(), timeZone);
        var todayStart = ToUtcStart(today, timeZone);
        var tomorrowStart = ToUtcStart(today.AddDays(1), timeZone);
        var monthStart = new DateOnly(today.Year, today.Month, 1);
        var nextMonthStart = monthStart.AddMonths(1);

        var userName = await dbContext.Users
            .AsNoTracking()
            .Where(user => user.Id == applicationUserId)
            .Select(user => user.DisplayName)
            .SingleOrDefaultAsync(cancellationToken) ?? string.Empty;

        var meter = await dbContext.Meters
            .AsNoTracking()
            .Where(item => item.CustomerAccountId == account.Id && item.IsActive)
            .OrderBy(item => item.MeterNumber)
            .Select(item => new { item.Id, item.MeterNumber })
            .FirstOrDefaultAsync(cancellationToken);

        var currentConsumption = await dbContext.MeterReadings
            .Where(reading =>
                reading.Meter.CustomerAccountId == account.Id &&
                reading.Meter.IsActive &&
                reading.RecordedAt >= todayStart &&
                reading.RecordedAt < tomorrowStart)
            .SumAsync(reading => (decimal?)reading.ConsumptionKwh, cancellationToken) ?? 0m;

        var currentBill = await dbContext.Bills
            .AsNoTracking()
            .Where(bill =>
                bill.CustomerAccountId == account.Id &&
                bill.BillingMonth >= monthStart &&
                bill.BillingMonth < nextMonthStart)
            .Select(bill => new { bill.Amount, bill.DueDate, bill.Status, bill.MeterId })
            .ToListAsync(cancellationToken);

        var outstandingBalance = await dbContext.Bills
            .AsNoTracking()
            .Where(bill =>
                bill.CustomerAccountId == account.Id &&
                bill.Status != BillStatus.Paid)
            .SumAsync(
                bill => (decimal?)(bill.Amount +
                    (bill.MeterId == null && bill.Status == BillStatus.Pending && bill.DueDate < today
                        ? TariffCalculator.LateFee
                        : 0m)),
                cancellationToken) ?? 0m;
        var currentBillAmount = currentBill.Sum(bill => bill.MeterId is null
            ? GetEffectiveBillAmount(bill.Amount, bill.DueDate, bill.Status, today)
            : bill.Amount);

        var lastPayment = await dbContext.Payments
            .AsNoTracking()
            .Where(payment =>
                payment.Bill.CustomerAccountId == account.Id &&
                payment.Status == PaymentStatus.Successful)
            .OrderByDescending(payment => payment.PaymentDate)
            .Select(payment => new { payment.Amount, payment.PaymentDate })
            .FirstOrDefaultAsync(cancellationToken);

        var lastSynced = meter is null
            ? null
            : await dbContext.MeterReadings
                .AsNoTracking()
                .Where(reading => reading.MeterId == meter.Id)
                .OrderByDescending(reading => reading.RecordedAt)
                .Select(reading => (DateTimeOffset?)reading.RecordedAt)
                .FirstOrDefaultAsync(cancellationToken);

        return new DashboardSummaryDto(
            userName,
            account.ZoneName,
            meter?.MeterNumber ?? string.Empty,
            lastSynced,
            currentConsumption,
            currentBillAmount,
            currentBill.Select(bill => (DateOnly?)bill.DueDate).Min(),
            outstandingBalance,
            lastPayment?.Amount ?? 0m,
            lastPayment is null
                ? null
                : ToLocalDate(lastPayment.PaymentDate, timeZone));
    }

    public async Task<IReadOnlyList<ConsumptionPointDto>?> GetConsumptionAsync(
        Guid applicationUserId,
        ConsumptionRange range,
        CancellationToken cancellationToken)
    {
        var account = await GetAccountAsync(applicationUserId, cancellationToken);
        if (account is null)
        {
            return null;
        }

        var timeZone = TimeZoneInfo.FindSystemTimeZoneById(account.TimeZoneId);
        var today = ToLocalDate(timeProvider.GetUtcNow(), timeZone);
        var period = CreatePeriod(range, today, timeZone);
        var readings = await dbContext.MeterReadings
            .AsNoTracking()
            .Where(reading =>
                reading.Meter.CustomerAccountId == account.Id &&
                reading.Meter.IsActive &&
                reading.RecordedAt >= ToUtcStart(period.PreviousStart, timeZone) &&
                reading.RecordedAt < ToUtcStart(period.CurrentEnd, timeZone))
            .Select(reading => new ReadingSample(reading.RecordedAt, reading.ConsumptionKwh))
            .ToListAsync(cancellationToken);

        if (readings.Count == 0)
        {
            return Array.Empty<ConsumptionPointDto>();
        }

        var current = new decimal[period.Labels.Count];
        var previous = new decimal[period.Labels.Count];

        foreach (var reading in readings)
        {
            var readingDate = ToLocalDate(reading.RecordedAt, timeZone);
            if (readingDate >= period.CurrentStart && readingDate < period.CurrentEnd)
            {
                var index = period.GetBucketIndex(reading.RecordedAt);
                if (index >= 0 && index < current.Length)
                {
                    current[index] += reading.ConsumptionKwh;
                }
            }
            else if (readingDate >= period.PreviousStart && readingDate < period.CurrentStart)
            {
                var index = period.GetBucketIndex(reading.RecordedAt);
                if (index >= 0 && index < previous.Length)
                {
                    previous[index] += reading.ConsumptionKwh;
                }
            }
        }

        return period.Labels
            .Select((label, index) => new ConsumptionPointDto(label, current[index], previous[index]))
            .ToArray();
    }

    public async Task<PagedResult<MeterReadingDto>?> GetMeterReadingsAsync(
        Guid applicationUserId,
        DateOnly? startDate,
        DateOnly? endDate,
        int page,
        int pageSize,
        CancellationToken cancellationToken,
        string? sort = null,
        bool descending = true)
    {
        var account = await GetAccountAsync(applicationUserId, cancellationToken);
        if (account is null)
        {
            return null;
        }

        var query = dbContext.MeterReadings
            .AsNoTracking()
            .Where(reading => reading.Meter.CustomerAccountId == account.Id && reading.Meter.IsActive);
        var timeZone = TimeZoneInfo.FindSystemTimeZoneById(account.TimeZoneId);

        if (startDate.HasValue)
        {
            query = query.Where(reading => reading.RecordedAt >= ToUtcStart(startDate.Value, timeZone));
        }

        if (endDate.HasValue)
        {
            query = query.Where(reading =>
                reading.RecordedAt < ToUtcStart(endDate.Value.AddDays(1), timeZone));
        }

        var totalItems = await query.CountAsync(cancellationToken);
        var ordered = (sort, descending) switch
        {
            ("reading", true) => query.OrderByDescending(reading => reading.ReadingKwh),
            ("reading", false) => query.OrderBy(reading => reading.ReadingKwh),
            ("difference", true) => query.OrderByDescending(reading => reading.ConsumptionKwh),
            ("difference", false) => query.OrderBy(reading => reading.ConsumptionKwh),
            (_, false) => query.OrderBy(reading => reading.RecordedAt),
            _ => query.OrderByDescending(reading => reading.RecordedAt)
        };
        var readings = await ordered.ThenByDescending(reading => reading.Id)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .Select(reading => new ReadingDetailsProjection(
                reading.Id,
                reading.Meter.MeterNumber,
                reading.RecordedAt,
                reading.ReadingKwh,
                reading.ConsumptionKwh,
                reading.Notes))
            .ToListAsync(cancellationToken);
        var data = readings
            .Select(reading => new MeterReadingDto(
                reading.Id,
                reading.MeterNumber,
                ToLocalDate(reading.RecordedAt, timeZone),
                reading.ReadingKwh,
                reading.ConsumptionKwh,
                reading.Notes))
            .ToArray();

        return CreatePage(page, pageSize, totalItems, data);
    }

    public async Task<PagedResult<BillDto>?> GetBillsAsync(
        Guid applicationUserId,
        BillStatus? status,
        string? search,
        int page,
        int pageSize,
        CancellationToken cancellationToken,
        string? sort = null,
        bool descending = true)
    {
        var account = await GetAccountAsync(applicationUserId, cancellationToken);
        if (account is null)
        {
            return null;
        }

        var query = dbContext.Bills
            .AsNoTracking()
            .Where(bill => bill.CustomerAccountId == account.Id);

        var timeZone = TimeZoneInfo.FindSystemTimeZoneById(account.TimeZoneId);
        var today = ToLocalDate(timeProvider.GetUtcNow(), timeZone);
        if (status == BillStatus.Overdue)
        {
            query = query.Where(bill =>
                bill.Status == BillStatus.Overdue ||
                (bill.Status == BillStatus.Pending && bill.DueDate < today));
        }
        else if (status == BillStatus.Pending)
        {
            query = query.Where(bill =>
                bill.Status == BillStatus.Pending && bill.DueDate >= today);
        }
        else if (status.HasValue)
        {
            query = query.Where(bill => bill.Status == status.Value);
        }

        if (!string.IsNullOrWhiteSpace(search))
        {
            var searchTerm = search.Trim().ToLowerInvariant();
            query = query.Where(bill => bill.BillingMonthLabel.ToLower().Contains(searchTerm));
        }

        var totalItems = await query.CountAsync(cancellationToken);
        var ordered = (sort, descending) switch
        {
            ("amount", true) => query.OrderByDescending(bill => bill.Amount),
            ("amount", false) => query.OrderBy(bill => bill.Amount),
            ("dueDate", true) => query.OrderByDescending(bill => bill.DueDate),
            ("dueDate", false) => query.OrderBy(bill => bill.DueDate),
            ("status", true) => query.OrderByDescending(bill => bill.Status == BillStatus.Pending && bill.DueDate < today
                ? BillStatus.Overdue : bill.Status),
            ("status", false) => query.OrderBy(bill => bill.Status == BillStatus.Pending && bill.DueDate < today
                ? BillStatus.Overdue : bill.Status),
            (_, false) => query.OrderBy(bill => bill.BillingMonth),
            _ => query.OrderByDescending(bill => bill.BillingMonth)
        };
        var bills = await ordered.ThenBy(bill => bill.Id)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .Select(bill => new BillProjection(
                bill.Id,
                bill.BillingMonth,
                bill.BillingMonthLabel,
                bill.Amount,
                bill.DueDate,
                bill.Status,
                bill.MeterId,
                bill.MeterNumber,
                bill.ConsumptionKwh))
            .ToListAsync(cancellationToken);
        var data = bills.Select(bill => ToBillDto(bill, today)).ToArray();

        return CreatePage(page, pageSize, totalItems, data);
    }

    public async Task<BillDto?> GetBillAsync(
        Guid applicationUserId,
        Guid billId,
        CancellationToken cancellationToken)
    {
        var account = await GetAccountAsync(applicationUserId, cancellationToken);
        if (account is null)
        {
            return null;
        }

        var timeZone = TimeZoneInfo.FindSystemTimeZoneById(account.TimeZoneId);
        var today = ToLocalDate(timeProvider.GetUtcNow(), timeZone);
        var bill = await dbContext.Bills
            .AsNoTracking()
            .Where(bill => bill.CustomerAccountId == account.Id && bill.Id == billId)
            .Select(bill => new BillProjection(
                bill.Id,
                bill.BillingMonth,
                bill.BillingMonthLabel,
                bill.Amount,
                bill.DueDate,
                bill.Status,
                bill.MeterId,
                bill.MeterNumber,
                bill.ConsumptionKwh))
            .SingleOrDefaultAsync(cancellationToken);
        return bill is null ? null : ToBillDto(bill, today);
    }

    public async Task<IReadOnlyList<BillDailyReadingDto>?> GetBillReadingsAsync(
        Guid applicationUserId,
        Guid billId,
        CancellationToken cancellationToken)
    {
        var accountId = await GetAccountIdAsync(applicationUserId, cancellationToken);
        if (!accountId.HasValue)
        {
            return null;
        }

        var billExists = await dbContext.Bills
            .AsNoTracking()
            .AnyAsync(
                bill => bill.CustomerAccountId == accountId.Value && bill.Id == billId,
                cancellationToken);

        if (!billExists)
        {
            return null;
        }

        return await dbContext.BillDailyReadings
            .AsNoTracking()
            .Where(reading => reading.BillId == billId)
            .OrderBy(reading => reading.ReadingDate)
            .Select(reading => new BillDailyReadingDto(
                reading.Id,
                reading.ReadingDate,
                reading.ReadingKwh,
                reading.ConsumptionKwh,
                reading.Cost))
            .ToListAsync(cancellationToken);
    }

    public async Task<PagedResult<PaymentDto>?> GetPaymentsAsync(
        Guid applicationUserId,
        int page,
        int pageSize,
        CancellationToken cancellationToken)
    {
        var account = await GetAccountAsync(applicationUserId, cancellationToken);
        if (account is null)
        {
            return null;
        }

        var query = dbContext.Payments
            .AsNoTracking()
            .Where(payment => payment.Bill.CustomerAccountId == account.Id);
        var totalItems = await query.CountAsync(cancellationToken);
        var data = await query
            .OrderByDescending(payment => payment.PaymentDate)
            .ThenByDescending(payment => payment.Id)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .Select(payment => new PaymentDto(
                payment.Id,
                payment.BillId,
                payment.Bill.BillingMonthLabel,
                payment.Bill.BillingMonth,
                payment.PaymentDate,
                payment.Amount,
                payment.Method,
                payment.TransactionId,
                payment.Status.ToString()))
            .ToListAsync(cancellationToken);

        return CreatePage(page, pageSize, totalItems, data);
    }

    public async Task<PagedResult<EndUserNotificationDto>?> GetNotificationsAsync(
        Guid applicationUserId,
        bool unreadOnly,
        int page,
        int pageSize,
        CancellationToken cancellationToken,
        string? search = null,
        bool descending = true)
    {
        var account = await GetAccountAsync(applicationUserId, cancellationToken);
        if (account is null)
        {
            return null;
        }

        var query = dbContext.EndUserNotifications
            .AsNoTracking()
            .Where(notification => notification.CustomerAccountId == account.Id);
        if (unreadOnly)
        {
            query = query.Where(notification => !notification.IsRead);
        }

        if (!string.IsNullOrWhiteSpace(search))
        {
            var term = search.Trim().ToLowerInvariant();
            query = query.Where(notification => notification.Title.ToLower().Contains(term) ||
                notification.Message.ToLower().Contains(term));
        }

        var totalItems = await query.CountAsync(cancellationToken);
        var ordered = descending ? query.OrderByDescending(notification => notification.CreatedAt)
            : query.OrderBy(notification => notification.CreatedAt);
        var data = await ordered.ThenByDescending(notification => notification.Id)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .Select(notification => new EndUserNotificationDto(
                notification.Id,
                notification.Type,
                notification.Title,
                notification.Message,
                notification.CreatedAt,
                notification.IsRead,
                notification.ActionLabel,
                notification.ActionTo))
            .ToListAsync(cancellationToken);

        return CreatePage(page, pageSize, totalItems, data);
    }

    public async Task<bool?> MarkNotificationReadAsync(
        Guid applicationUserId,
        Guid notificationId,
        CancellationToken cancellationToken)
    {
        var accountId = await GetAccountIdAsync(applicationUserId, cancellationToken);
        if (!accountId.HasValue)
        {
            return null;
        }

        var notification = await dbContext.EndUserNotifications
            .SingleOrDefaultAsync(
                item => item.CustomerAccountId == accountId.Value && item.Id == notificationId,
                cancellationToken);
        if (notification is null)
        {
            return false;
        }

        if (!notification.IsRead)
        {
            notification.IsRead = true;
            await dbContext.SaveChangesAsync(cancellationToken);
        }

        return true;
    }

    public async Task<int?> MarkAllNotificationsReadAsync(
        Guid applicationUserId,
        CancellationToken cancellationToken)
    {
        var accountId = await GetAccountIdAsync(applicationUserId, cancellationToken);
        if (!accountId.HasValue)
        {
            return null;
        }

        var unreadNotifications = await dbContext.EndUserNotifications
            .Where(item => item.CustomerAccountId == accountId.Value && !item.IsRead)
            .ToListAsync(cancellationToken);

        foreach (var notification in unreadNotifications)
        {
            notification.IsRead = true;
        }

        if (unreadNotifications.Count > 0)
        {
            await dbContext.SaveChangesAsync(cancellationToken);
        }

        return unreadNotifications.Count;
    }

    private async Task<CustomerAccount?> GetAccountAsync(
        Guid applicationUserId,
        CancellationToken cancellationToken) =>
        await dbContext.CustomerAccounts
            .AsNoTracking()
            .SingleOrDefaultAsync(
                account => account.ApplicationUserId == applicationUserId && account.IsActive,
                cancellationToken);

    private async Task<Guid?> GetAccountIdAsync(
        Guid applicationUserId,
        CancellationToken cancellationToken) =>
        await dbContext.CustomerAccounts
            .AsNoTracking()
            .Where(account => account.ApplicationUserId == applicationUserId && account.IsActive)
            .Select(account => (Guid?)account.Id)
            .SingleOrDefaultAsync(cancellationToken);

    private static DateOnly ToLocalDate(DateTimeOffset dateTime, TimeZoneInfo timeZone) =>
        DateOnly.FromDateTime(TimeZoneInfo.ConvertTime(dateTime, timeZone).DateTime);

    private static DateTimeOffset ToUtcStart(DateOnly date, TimeZoneInfo timeZone)
    {
        var localMidnight = date.ToDateTime(TimeOnly.MinValue, DateTimeKind.Unspecified);
        return new DateTimeOffset(TimeZoneInfo.ConvertTimeToUtc(localMidnight, timeZone));
    }

    private static PagedResult<T> CreatePage<T>(
        int page,
        int pageSize,
        int totalItems,
        IReadOnlyList<T> data)
    {
        var pages = totalItems == 0 ? 0 : (int)Math.Ceiling((double)totalItems / pageSize);
        return new PagedResult<T>(
            totalItems == 0 ? 0 : 1,
            page > 1 && page <= pages ? page - 1 : null,
            page < pages ? page + 1 : null,
            pages,
            pages,
            totalItems,
            data);
    }

    private static BillDto ToBillDto(BillProjection bill, DateOnly today)
    {
        var isOverdue = bill.Status == BillStatus.Overdue ||
            (bill.Status == BillStatus.Pending && today > bill.DueDate);
        return new BillDto(
            bill.Id,
            bill.BillingMonth.ToString("yyyy-MM", CultureInfo.InvariantCulture),
            bill.BillingMonthLabel,
            bill.MeterId is null ? GetEffectiveBillAmount(bill.Amount, bill.DueDate, bill.Status, today) : bill.Amount,
            bill.DueDate,
            isOverdue ? BillStatus.Overdue.ToString() : bill.Status.ToString(), bill.MeterNumber, bill.ConsumptionKwh);
    }

    private static decimal GetEffectiveBillAmount(
        decimal amount,
        DateOnly dueDate,
        BillStatus status,
        DateOnly today) =>
        status == BillStatus.Pending && today > dueDate
            ? amount + TariffCalculator.LateFee
            : amount;

    private sealed record BillProjection(
        Guid Id,
        DateOnly BillingMonth,
        string BillingMonthLabel,
        decimal Amount,
        DateOnly DueDate,
        BillStatus Status,
        Guid? MeterId,
        string? MeterNumber,
        decimal? ConsumptionKwh);

    private static ConsumptionPeriod CreatePeriod(
        ConsumptionRange range,
        DateOnly today,
        TimeZoneInfo timeZone)
    {
        switch (range)
        {
            case ConsumptionRange.Day:
                return ConsumptionPeriod.ForDay(today, timeZone);
            case ConsumptionRange.Week:
                var monday = today.AddDays(-(((int)today.DayOfWeek + 6) % 7));
                return ConsumptionPeriod.ForWeek(monday, timeZone);
            case ConsumptionRange.Month:
                return ConsumptionPeriod.ForMonth(new DateOnly(today.Year, today.Month, 1), timeZone);
            case ConsumptionRange.Year:
                return ConsumptionPeriod.ForYear(new DateOnly(today.Year, 1, 1), timeZone);
            default:
                throw new ArgumentOutOfRangeException(nameof(range), range, "Unsupported consumption range.");
        }
    }

    private sealed record ReadingSample(DateTimeOffset RecordedAt, decimal ConsumptionKwh);

    private sealed class ConsumptionPeriod(
        DateOnly currentStart,
        DateOnly currentEnd,
        DateOnly previousStart,
        IReadOnlyList<string> labels,
        Func<DateTimeOffset, int> getBucketIndex)
    {
        public DateOnly CurrentStart { get; } = currentStart;

        public DateOnly CurrentEnd { get; } = currentEnd;

        public DateOnly PreviousStart { get; } = previousStart;

        public IReadOnlyList<string> Labels { get; } = labels;

        public int GetBucketIndex(DateTimeOffset recordedAt) => getBucketIndex(recordedAt);

        public static ConsumptionPeriod ForDay(DateOnly currentStart, TimeZoneInfo timeZone)
        {
            var labels = Enumerable.Range(0, 24)
                .Select(hour => $"{hour:D2}:00")
                .ToArray();
            return new ConsumptionPeriod(
                currentStart,
                currentStart.AddDays(1),
                currentStart.AddDays(-1),
                labels,
                recordedAt => TimeZoneInfo.ConvertTime(recordedAt, timeZone).Hour);
        }

        public static ConsumptionPeriod ForWeek(DateOnly currentStart, TimeZoneInfo timeZone)
        {
            var labels = Enumerable.Range(0, 7)
                .Select(offset => currentStart.AddDays(offset).ToString("ddd", CultureInfo.InvariantCulture))
                .ToArray();
            return new ConsumptionPeriod(
                currentStart,
                currentStart.AddDays(7),
                currentStart.AddDays(-7),
                labels,
                recordedAt =>
                {
                    var readingDay = ToLocalDate(recordedAt, timeZone);
                    return (readingDay.DayNumber - currentStart.DayNumber + 7) % 7;
                });
        }

        public static ConsumptionPeriod ForMonth(DateOnly currentStart, TimeZoneInfo timeZone)
        {
            var labels = Enumerable.Range(1, 5)
                .Select(week => $"Week {week}")
                .ToArray();
            var previousStart = currentStart.AddMonths(-1);
            return new ConsumptionPeriod(
                currentStart,
                currentStart.AddMonths(1),
                previousStart,
                labels,
                recordedAt => (ToLocalDate(recordedAt, timeZone).Day - 1) / 7);
        }

        public static ConsumptionPeriod ForYear(DateOnly currentStart, TimeZoneInfo timeZone)
        {
            var labels = Enumerable.Range(1, 12)
                .Select(month => CultureInfo.InvariantCulture.DateTimeFormat.GetAbbreviatedMonthName(month))
                .ToArray();
            var previousStart = currentStart.AddYears(-1);
            return new ConsumptionPeriod(
                currentStart,
                currentStart.AddYears(1),
                previousStart,
                labels,
                recordedAt => TimeZoneInfo.ConvertTime(recordedAt, timeZone).Month - 1);
        }
    }

    private sealed record ReadingDetailsProjection(
        Guid Id,
        string MeterNumber,
        DateTimeOffset RecordedAt,
        decimal ReadingKwh,
        decimal ConsumptionKwh,
        string Notes);
}
