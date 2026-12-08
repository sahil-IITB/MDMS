using System.Security.Cryptography;
using System.Text;
using MDMS.API.Development;
using MDMS.Domain.Entities;
using MDMS.Infrastructure.Identity;
using MDMS.Infrastructure.Persistence;
using Microsoft.AspNetCore.Identity;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Xunit;

namespace MDMS.Tests;

public sealed class DevelopmentDataSeederTests
{
    [Fact]
    public void CreatePlanIncludesTwelveCustomersPerZoneWithDistinctYearlyUsage()
    {
        var readingsThroughDate = new DateOnly(2026, 12, 6);
        var plan = DevelopmentDataSeeder.CreatePlan(readingsThroughDate);
        var readingTimeZone = TimeZoneInfo.FindSystemTimeZoneById("Asia/Kolkata");

        Assert.Equal(54, plan.Users.Count);
        Assert.Equal(2, plan.Users.Count(user => user.Role == "Enterprise Admin"));
        Assert.Equal(4, plan.Users.Count(user => user.Role == "Zone Admin"));
        Assert.Equal(48, plan.Users.Count(user => user.Role == "End-user"));
        Assert.Equal(4, plan.Zones.Count);
        Assert.Equal(8, plan.ZoneServiceAreas.Count);
        Assert.Equal(4, plan.ZoneTeamMembers.Count);
        Assert.Equal(8, plan.ZoneAlerts.Count);
        Assert.Equal(48, plan.CustomerAccounts.Count);
        Assert.Equal(52, plan.Meters.Count);
        Assert.Equal(52 * DefaultReadingCount, plan.MeterReadings.Count);
        Assert.Equal(576, plan.Bills.Count);
        Assert.Equal(480, plan.Payments.Count);
        Assert.Equal(54, plan.Notifications.Count);
        Assert.Equal(96, plan.EndUserNotifications.Count);
        Assert.Equal(48, plan.Alerts.Count);
        Assert.Equal(
            new[] { 12, 12, 12, 12 },
            plan.CustomerAccounts
                .GroupBy(account => account.ZoneId)
                .Select(group => group.Count())
                .Order()
                .ToArray());
        Assert.All(
            plan.Users.Where(user => user.Role == "Zone Admin"),
            admin => Assert.Contains(
                plan.Zones,
                zone => zone.Id == admin.ZoneId && zone.AssignedAdminId == admin.Id));
        Assert.All(
            plan.Users.Where(user => user.Role == "Zone Admin"),
            admin => Assert.Contains(
                plan.ZoneTeamMembers,
                member => member.ApplicationUserId == admin.Id &&
                          member.ZoneId == admin.ZoneId &&
                          member.Status == "Active"));
        Assert.All(
            plan.CustomerAccounts,
            account => Assert.Contains(
                plan.Users,
                user => user.Id == account.ApplicationUserId && user.Role == "End-user"));
        Assert.All(
            plan.Meters,
            meter => Assert.Contains(
                plan.CustomerAccounts,
                account => account.Id == meter.CustomerAccountId &&
                           account.ZoneId == meter.ZoneId));
        Assert.Equal(
            plan.CustomerAccounts.Count,
            plan.Meters.Select(meter => meter.CustomerAccountId).Distinct().Count());
        Assert.Equal(4, plan.Meters.Count(meter => meter.MeterNumber.EndsWith("-03")));
        var totalsByMeter = plan.MeterReadings.GroupBy(reading => reading.MeterId)
            .ToDictionary(group => group.Key, group => group.Sum(reading => reading.ConsumptionKwh));
        var totalsByCustomer = plan.Meters.GroupBy(meter => meter.CustomerAccountId)
            .Select(group => group.Sum(meter => totalsByMeter[meter.Id])).ToArray();
        Assert.Equal(48, totalsByCustomer.Distinct().Count());
        Assert.All(plan.Bills, bill =>
        {
            var days = plan.BillDays.Where(day => day.BillId == bill.Id).ToArray();
            Assert.Equal(DateTime.DaysInMonth(bill.BillingMonth.Year, bill.BillingMonth.Month), days.Length);
            Assert.Equal(bill.Amount, days.Sum(day => day.Cost));
        });
        Assert.All(
            plan.Meters,
            meter =>
            {
                var readings = plan.MeterReadings
                    .Where(reading => reading.MeterId == meter.Id)
                    .OrderBy(reading => reading.RecordedAt)
                    .ToArray();
                Assert.Equal(DefaultReadingCount, readings.Length);
                Assert.Equal(
                    MeterReadingHistoryDays - 1,
                    (TimeZoneInfo.ConvertTime(readings[^1].RecordedAt, readingTimeZone).Date -
                     TimeZoneInfo.ConvertTime(readings[0].RecordedAt, readingTimeZone).Date).Days);
                Assert.Equal(
                    readingsThroughDate,
                    DateOnly.FromDateTime(TimeZoneInfo.ConvertTime(
                        readings[^1].RecordedAt,
                        readingTimeZone).DateTime));
                Assert.Equal(meter.LastReadingKwh, readings[^1].ReadingKwh);
                Assert.Equal(readings[^1].RecordedAt, meter.LastSyncAt);
                Assert.Equal(
                    readings
                        .Where(reading =>
                        {
                            var localDate = DateOnly.FromDateTime(TimeZoneInfo.ConvertTime(
                                reading.RecordedAt,
                                readingTimeZone).DateTime);
                            return localDate.Year == readingsThroughDate.Year &&
                                localDate.Month == readingsThroughDate.Month;
                        })
                        .Sum(reading => reading.ConsumptionKwh),
                    meter.MonthlyUsageKwh);
            });
        Assert.All(
            plan.Payments,
            payment => Assert.Contains(
                plan.Bills,
                bill => bill.Id == payment.BillId &&
                        bill.Status == MDMS.Domain.Enums.BillStatus.Paid &&
                        bill.Amount == payment.Amount));
        Assert.All(
            plan.EndUserNotifications,
            notification => Assert.Contains(
                plan.CustomerAccounts,
                account => account.Id == notification.CustomerAccountId));
    }

    [Fact]
    public async Task SeedAsyncRemovesLegacySecondMetersAndRepointsSeededAlerts()
    {
        await using var connection = new SqliteConnection("Data Source=:memory:");
        await connection.OpenAsync();

        var services = new ServiceCollection();
        services.AddLogging();
        services.AddDataProtection();
        services.AddDbContext<ApplicationDbContext>(options => options.UseSqlite(connection));
        services.AddIdentityCore<ApplicationUser>()
            .AddRoles<IdentityRole<Guid>>()
            .AddEntityFrameworkStores<ApplicationDbContext>()
            .AddDefaultTokenProviders();
        await using var provider = services.BuildServiceProvider();

        Guid firstConsumerAccountId;
        var legacyDuplicateMeterId = DevelopmentId("meter-1-2");
        var legacyMonthlyReadingId = DevelopmentId("monthly-reading-2025-12");
        await using (var scope = provider.CreateAsyncScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
            await db.Database.EnsureCreatedAsync();
            await DevelopmentDataSeeder.SeedAsync(provider);

            var firstConsumerId = DevelopmentId("consumer-1");
            firstConsumerAccountId = await db.CustomerAccounts
                .Where(account => account.ApplicationUserId == firstConsumerId)
                .Select(account => account.Id)
                .SingleAsync();
            db.Meters.Add(new Meter
            {
                Id = legacyDuplicateMeterId,
                CustomerAccountId = firstConsumerAccountId,
                ZoneId = await db.CustomerAccounts
                    .Where(account => account.Id == firstConsumerAccountId)
                    .Select(account => account.ZoneId)
                    .SingleAsync(),
                MeterNumber = "MTR-001-02"
            });
            db.MeterReadings.Add(new MeterReading
            {
                Id = Guid.NewGuid(),
                MeterId = legacyDuplicateMeterId,
                RecordedAt = new DateTimeOffset(2025, 12, 1, 8, 0, 0, TimeSpan.Zero),
                ReadingKwh = 100m,
                ConsumptionKwh = 10m
            });
            db.MeterReadings.Add(new MeterReading
            {
                Id = legacyMonthlyReadingId,
                MeterId = DevelopmentId("meter-1-1"),
                RecordedAt = new DateTimeOffset(2025, 12, 15, 8, 0, 0, TimeSpan.Zero),
                ReadingKwh = 101m,
                ConsumptionKwh = 1m,
                Notes = "Monthly development sample."
            });
            var alert = await db.Alerts.SingleAsync(
                item => item.Id == DevelopmentId("alert-1"));
            alert.MeterId = legacyDuplicateMeterId;
            await db.SaveChangesAsync();
        }

        await DevelopmentDataSeeder.SeedAsync(provider);

        await using var verifyScope = provider.CreateAsyncScope();
        var verifyDb = verifyScope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        Assert.False(await verifyDb.Meters.AnyAsync(meter => meter.Id == legacyDuplicateMeterId));
        Assert.Single(await verifyDb.Meters
            .Where(meter => meter.CustomerAccountId == firstConsumerAccountId)
            .ToListAsync());
        Assert.False(await verifyDb.MeterReadings
            .AnyAsync(reading => reading.MeterId == legacyDuplicateMeterId));
        Assert.False(await verifyDb.MeterReadings
            .AnyAsync(reading => reading.Id == legacyMonthlyReadingId));
        var verifiedAlert = await verifyDb.Alerts.SingleAsync(
            item => item.Id == DevelopmentId("alert-1"));
        Assert.Equal(DevelopmentId("meter-1-1"), verifiedAlert.MeterId);
        foreach (var meterIndex in Enumerable.Range(1, 48))
        {
            var meterId = DevelopmentId($"meter-{meterIndex}-1");
            Assert.Equal(
                DefaultReadingCount,
                await verifyDb.MeterReadings.CountAsync(reading => reading.MeterId == meterId));
        }
    }

    [Fact]
    public void OptionalHourlyFixturesPreserveTheDailyUsageTotals()
    {
        var date = new DateOnly(2026, 12, 7);
        var daily = DevelopmentDataSeeder.CreatePlan(date);
        var hourly = DevelopmentDataSeeder.CreatePlan(date, hourlyReadings: true);
        var meter = hourly.Meters[0];
        var hourlyRows = hourly.MeterReadings.Where(row => row.MeterId == meter.Id).ToArray();
        var dailyRows = daily.MeterReadings.Where(row => row.MeterId == meter.Id).ToArray();
        Assert.Equal(275 + 90 * 24, hourlyRows.Length);
        Assert.Equal(dailyRows.Sum(row => row.ConsumptionKwh), hourlyRows.Sum(row => row.ConsumptionKwh));
        Assert.Equal(hourlyRows.Length, hourlyRows.Select(row => row.Id).Distinct().Count());
    }

    private const int DefaultReadingCount = 358 + 7 * 24;
    private const int MeterReadingHistoryDays = 365;

    private static Guid DevelopmentId(string key)
    {
        var hash = SHA256.HashData(Encoding.UTF8.GetBytes($"MDMS-development-seed-v1:{key}"));
        return new Guid(hash.AsSpan(0, 16));
    }
}
