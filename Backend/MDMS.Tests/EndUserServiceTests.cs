using MDMS.Domain.Entities;
using MDMS.Domain.Enums;
using MDMS.API.Identity;
using MDMS.Infrastructure.Identity;
using MDMS.Infrastructure.Persistence;
using MDMS.Infrastructure.Services;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Memory;
using Xunit;

namespace MDMS.Tests;

public sealed class EndUserServiceTests
{
    private static readonly DateTimeOffset FixedNow =
        new(2026, 12, 3, 12, 0, 0, TimeSpan.Zero);

    [Fact]
    public async Task GetBills_FiltersAndPagesOnlyTheSignedInCustomersBills()
    {
        using var dbContext = CreateDbContext();
        var userId = Guid.NewGuid();
        var account = new CustomerAccount { Id = Guid.NewGuid(), ApplicationUserId = userId };
        var otherAccount = new CustomerAccount { Id = Guid.NewGuid(), ApplicationUserId = Guid.NewGuid() };
        account.Bills.Add(CreateBill(account.Id, new DateOnly(2026, 12, 1), BillStatus.Pending, "December 2026"));
        account.Bills.Add(CreateBill(account.Id, new DateOnly(2026, 11, 1), BillStatus.Paid, "November 2026"));
        otherAccount.Bills.Add(CreateBill(otherAccount.Id, new DateOnly(2026, 12, 1), BillStatus.Pending, "December 2026"));
        dbContext.CustomerAccounts.AddRange(account, otherAccount);
        await dbContext.SaveChangesAsync();

        var service = CreateService(dbContext);
        var result = await service.GetBillsAsync(
            userId,
            BillStatus.Pending,
            "december",
            page: 1,
            pageSize: 1,
            CancellationToken.None);

        Assert.NotNull(result);
        Assert.Equal(1, result.Items);
        Assert.Single(result.Data);
        Assert.Equal(account.Bills.First().Id, result.Data[0].Id);
        Assert.Equal("2026-12", result.Data[0].Month);
        Assert.Null(result.Next);
    }

    [Fact]
    public async Task GetBillsTreatsPastDuePendingBillsAsOverdueAndIncludesTheLateFee()
    {
        using var dbContext = CreateDbContext();
        var userId = Guid.NewGuid();
        var account = new CustomerAccount { Id = Guid.NewGuid(), ApplicationUserId = userId };
        var bill = CreateBill(account.Id, new DateOnly(2026, 11, 1), BillStatus.Pending, "November 2026");
        bill.DueDate = new DateOnly(2026, 11, 12);
        account.Bills.Add(bill);
        dbContext.CustomerAccounts.Add(account);
        await dbContext.SaveChangesAsync();

        var result = await CreateService(dbContext).GetBillsAsync(
            userId,
            BillStatus.Overdue,
            null,
            page: 1,
            pageSize: 10,
            CancellationToken.None);

        Assert.NotNull(result);
        var returnedBill = Assert.Single(result.Data);
        Assert.Equal("Overdue", returnedBill.Status);
        Assert.Equal(148.45m, returnedBill.Amount);
    }

    [Fact]
    public async Task GetBill_DoesNotRevealBillsOwnedByAnotherCustomer()
    {
        using var dbContext = CreateDbContext();
        var userId = Guid.NewGuid();
        var account = new CustomerAccount { Id = Guid.NewGuid(), ApplicationUserId = userId };
        var otherAccount = new CustomerAccount { Id = Guid.NewGuid(), ApplicationUserId = Guid.NewGuid() };
        var bill = CreateBill(otherAccount.Id, new DateOnly(2026, 12, 1), BillStatus.Pending, "December 2026");
        otherAccount.Bills.Add(bill);
        dbContext.CustomerAccounts.AddRange(account, otherAccount);
        await dbContext.SaveChangesAsync();

        var result = await CreateService(dbContext).GetBillAsync(userId, bill.Id, CancellationToken.None);

        Assert.Null(result);
    }

    [Fact]
    public async Task GetMeterReadings_AppliesInclusiveDateRangeAndPagination()
    {
        using var dbContext = CreateDbContext();
        var userId = Guid.NewGuid();
        var account = new CustomerAccount { Id = Guid.NewGuid(), ApplicationUserId = userId };
        var meter = new Meter
        {
            Id = Guid.NewGuid(),
            CustomerAccountId = account.Id,
            MeterNumber = "MTR-100"
        };
        meter.Readings.Add(CreateMeterReading(meter.Id, new DateTimeOffset(2026, 12, 1, 7, 0, 0, TimeSpan.Zero)));
        meter.Readings.Add(CreateMeterReading(meter.Id, new DateTimeOffset(2026, 12, 2, 20, 0, 0, TimeSpan.Zero)));
        meter.Readings.Add(CreateMeterReading(meter.Id, new DateTimeOffset(2026, 12, 3, 7, 0, 0, TimeSpan.Zero)));
        account.Meters.Add(meter);
        dbContext.CustomerAccounts.Add(account);
        await dbContext.SaveChangesAsync();

        var result = await CreateService(dbContext).GetMeterReadingsAsync(
            userId,
            new DateOnly(2026, 12, 3),
            new DateOnly(2026, 12, 3),
            page: 1,
            pageSize: 1,
            CancellationToken.None);

        Assert.NotNull(result);
        Assert.Equal(2, result.Items);
        Assert.Equal(2, result.Pages);
        Assert.Single(result.Data);
        Assert.Equal(new DateOnly(2026, 12, 3), result.Data[0].Date);
        Assert.Equal(2, result.Next);
    }

    [Fact]
    public async Task GetConsumption_AlignsCurrentAndPreviousDayIntoHourlyBuckets()
    {
        using var dbContext = CreateDbContext();
        var userId = Guid.NewGuid();
        var account = new CustomerAccount { Id = Guid.NewGuid(), ApplicationUserId = userId };
        var meter = new Meter
        {
            Id = Guid.NewGuid(),
            CustomerAccountId = account.Id,
            MeterNumber = "MTR-100"
        };
        meter.Readings.Add(CreateMeterReading(meter.Id, new DateTimeOffset(2026, 12, 2, 9, 0, 0, TimeSpan.Zero), 2m));
        meter.Readings.Add(CreateMeterReading(meter.Id, new DateTimeOffset(2026, 12, 3, 9, 0, 0, TimeSpan.Zero), 3m));
        account.Meters.Add(meter);
        dbContext.CustomerAccounts.Add(account);
        await dbContext.SaveChangesAsync();

        var result = await CreateService(dbContext).GetConsumptionAsync(
            userId,
            MDMS.Application.Features.EndUser.ConsumptionRange.Day,
            CancellationToken.None);

        Assert.NotNull(result);
        Assert.Equal(24, result.Count);
        var twoPm = result.Single(point => point.Label == "14:00");
        Assert.Equal(3m, twoPm.Current);
        Assert.Equal(2m, twoPm.Previous);
    }

    [Fact]
    public async Task DevelopmentSeederCreatesYearOfDashboardFixturesAndCanRunMoreThanOnce()
    {
        using var dbContext = CreateDbContext();
        var userId = Guid.NewGuid();
        var user = new ApplicationUser
        {
            Id = userId,
            UserName = "demo@example.test",
            Email = "demo@example.test",
            DisplayName = "Demo Customer",
            IsActive = true
        };
        var timeZone = TimeZoneInfo.FindSystemTimeZoneById("Asia/Kolkata");
        var today = DateOnly.FromDateTime(TimeZoneInfo.ConvertTime(DateTimeOffset.UtcNow, timeZone).DateTime);
        var recordedAt = new DateTimeOffset(TimeZoneInfo.ConvertTimeToUtc(
            today.ToDateTime(new TimeOnly(8, 0), DateTimeKind.Unspecified),
            timeZone));
        var account = new CustomerAccount
        {
            Id = Guid.NewGuid(),
            ApplicationUserId = userId,
            TimeZoneId = timeZone.Id
        };
        var meter = new Meter
        {
            Id = Guid.NewGuid(),
            CustomerAccountId = account.Id,
            MeterNumber = $"MNG-{userId.ToString("N")[..8].ToUpperInvariant()}"
        };
        var existingReadingId = Guid.NewGuid();
        meter.Readings.Add(new MeterReading
        {
            Id = existingReadingId,
            MeterId = meter.Id,
            RecordedAt = recordedAt,
            ReadingKwh = 99m,
            ConsumptionKwh = 5m,
            Notes = "Development smart meter reading"
        });
        account.Meters.Add(meter);
        dbContext.Users.Add(user);
        dbContext.CustomerAccounts.Add(account);
        await dbContext.SaveChangesAsync();

        await DevelopmentEndUserSeeder.SeedAsync(dbContext, user);
        var billCount = await dbContext.Bills.CountAsync();
        var readingCount = await dbContext.MeterReadings.CountAsync();
        var billReadingCount = await dbContext.BillDailyReadings.CountAsync();
        var paymentCount = await dbContext.Payments.CountAsync();
        var notificationCount = await dbContext.EndUserNotifications.CountAsync();

        var service = new EndUserService(dbContext, TimeProvider.System);
        var dashboard = await service.GetDashboardAsync(user.Id, CancellationToken.None);
        var yearlyConsumption = await service.GetConsumptionAsync(
            user.Id,
            MDMS.Application.Features.EndUser.ConsumptionRange.Year,
            CancellationToken.None);

        await DevelopmentEndUserSeeder.SeedAsync(dbContext, user);

        Assert.Equal(12, billCount);
        Assert.InRange(readingCount, 600, 744);
        Assert.True(billReadingCount > 300);
        Assert.Equal(8, paymentCount);
        Assert.Equal(12, notificationCount);
        var preservedReading = await dbContext.MeterReadings.SingleAsync(reading => reading.Id == existingReadingId);
        Assert.Equal(99m, preservedReading.ReadingKwh);
        Assert.Equal("Development smart meter reading", preservedReading.Notes);
        Assert.Equal(billCount, await dbContext.Bills.CountAsync());
        Assert.Equal(readingCount, await dbContext.MeterReadings.CountAsync());
        Assert.Equal(billReadingCount, await dbContext.BillDailyReadings.CountAsync());
        Assert.Equal(paymentCount, await dbContext.Payments.CountAsync());
        Assert.Equal(notificationCount, await dbContext.EndUserNotifications.CountAsync());
        Assert.NotNull(dashboard);
        Assert.True(dashboard.CurrentMonthBill > 0);
        Assert.True(dashboard.OutstandingBalance > 0);
        Assert.True(dashboard.LastPaymentAmount > 0);
        Assert.NotNull(yearlyConsumption);
        Assert.Equal(12, yearlyConsumption.Count);
        Assert.True(yearlyConsumption.Sum(point => point.Current) > 0);
        Assert.True(yearlyConsumption.Sum(point => point.Previous) > 0);
    }

    [Fact]
    public async Task CachedEndUserServiceSeparatesCustomersAndKeepsNotificationsFresh()
    {
        using var dbContext = CreateDbContext();
        var userId = Guid.NewGuid();
        var otherUserId = Guid.NewGuid();
        var account = new CustomerAccount { Id = Guid.NewGuid(), ApplicationUserId = userId };
        var otherAccount = new CustomerAccount { Id = Guid.NewGuid(), ApplicationUserId = otherUserId };
        var originalBill = CreateBill(account.Id, new DateOnly(2026, 12, 1), BillStatus.Pending, "December 2026");
        var otherBill = CreateBill(otherAccount.Id, new DateOnly(2026, 12, 1), BillStatus.Pending, "December 2026");
        var notification = CreateNotification(account.Id);
        account.Bills.Add(originalBill);
        account.Notifications.Add(notification);
        otherAccount.Bills.Add(otherBill);
        dbContext.CustomerAccounts.AddRange(account, otherAccount);
        await dbContext.SaveChangesAsync();

        using var cache = new MemoryCache(new MemoryCacheOptions());
        var service = new CachedEndUserService(CreateService(dbContext), cache);
        var initialBills = await service.GetBillsAsync(userId, null, null, 1, 10, CancellationToken.None);

        var addedBill = CreateBill(account.Id, new DateOnly(2026, 11, 1), BillStatus.Paid, "November 2026");
        dbContext.Bills.Add(addedBill);
        await dbContext.SaveChangesAsync();

        var cachedBills = await service.GetBillsAsync(userId, null, null, 1, 10, CancellationToken.None);
        var otherCustomerBills = await service.GetBillsAsync(otherUserId, null, null, 1, 10, CancellationToken.None);
        var unreadNotifications = await service.GetNotificationsAsync(userId, true, 1, 10, CancellationToken.None);
        var markedRead = await service.MarkNotificationReadAsync(userId, notification.Id, CancellationToken.None);
        var refreshedUnreadNotifications = await service.GetNotificationsAsync(userId, true, 1, 10, CancellationToken.None);

        Assert.NotNull(initialBills);
        Assert.NotNull(cachedBills);
        Assert.Equal(1, initialBills.Items);
        Assert.Equal(1, cachedBills.Items);
        Assert.NotNull(otherCustomerBills);
        Assert.Single(otherCustomerBills.Data);
        Assert.Equal(otherBill.Id, otherCustomerBills.Data[0].Id);
        Assert.NotNull(unreadNotifications);
        Assert.Single(unreadNotifications.Data);
        Assert.True(markedRead);
        Assert.NotNull(refreshedUnreadNotifications);
        Assert.Empty(refreshedUnreadNotifications.Data);
    }

    [Fact]
    public async Task NotificationsCanOnlyBeReadByTheirOwningCustomer()
    {
        using var dbContext = CreateDbContext();
        var userId = Guid.NewGuid();
        var account = new CustomerAccount { Id = Guid.NewGuid(), ApplicationUserId = userId };
        var otherAccount = new CustomerAccount { Id = Guid.NewGuid(), ApplicationUserId = Guid.NewGuid() };
        var privateNotification = CreateNotification(otherAccount.Id);
        var ownedNotification = CreateNotification(account.Id);
        otherAccount.Notifications.Add(privateNotification);
        account.Notifications.Add(ownedNotification);
        dbContext.CustomerAccounts.AddRange(account, otherAccount);
        await dbContext.SaveChangesAsync();

        var service = CreateService(dbContext);
        var attemptedUpdate = await service.MarkNotificationReadAsync(
            userId,
            privateNotification.Id,
            CancellationToken.None);
        var unread = await service.GetNotificationsAsync(
            userId,
            unreadOnly: true,
            page: 1,
            pageSize: 10,
            CancellationToken.None);

        Assert.False(attemptedUpdate);
        Assert.NotNull(unread);
        Assert.Single(unread.Data);
        Assert.All(unread.Data, notification => Assert.False(notification.IsRead));
        Assert.False(privateNotification.IsRead);

        var markedOwned = await service.MarkNotificationReadAsync(
            userId,
            ownedNotification.Id,
            CancellationToken.None);
        var remainingUnread = await service.GetNotificationsAsync(
            userId,
            unreadOnly: true,
            page: 1,
            pageSize: 10,
            CancellationToken.None);

        Assert.True(markedOwned);
        Assert.NotNull(remainingUnread);
        Assert.Empty(remainingUnread.Data);
        Assert.False(privateNotification.IsRead);
    }

    private static ApplicationDbContext CreateDbContext()
    {
        var options = new DbContextOptionsBuilder<ApplicationDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options;
        return new ApplicationDbContext(options);
    }

    private static EndUserService CreateService(ApplicationDbContext dbContext) =>
        new(dbContext, new FixedTimeProvider(FixedNow));

    private static Bill CreateBill(Guid accountId, DateOnly month, BillStatus status, string label) =>
        new()
        {
            Id = Guid.NewGuid(),
            CustomerAccountId = accountId,
            BillingMonth = month,
            BillingMonthLabel = label,
            Amount = 123.45m,
            DueDate = month.AddDays(10),
            Status = status
        };

    private static MeterReading CreateMeterReading(
        Guid meterId,
        DateTimeOffset recordedAt,
        decimal consumption = 1m) =>
        new()
        {
            Id = Guid.NewGuid(),
            MeterId = meterId,
            RecordedAt = recordedAt,
            ReadingKwh = 100m + consumption,
            ConsumptionKwh = consumption,
            Notes = "test reading"
        };

    private static EndUserNotification CreateNotification(Guid accountId) =>
        new()
        {
            Id = Guid.NewGuid(),
            CustomerAccountId = accountId,
            Type = "payment-due",
            Title = "Payment reminder",
            Message = "A payment is due.",
            CreatedAt = FixedNow,
            IsRead = false
        };

    private sealed class FixedTimeProvider(DateTimeOffset utcNow) : TimeProvider
    {
        public override DateTimeOffset GetUtcNow() => utcNow;
    }
}
