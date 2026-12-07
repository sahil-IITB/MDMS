using MDMS.API.Development;
using MDMS.Application.Features.Alerts;
using MDMS.Application.Features.AuditLogs;
using MDMS.Application.Features.Analytics;
using MDMS.Application.Features.Meters;
using MDMS.Application.Features.Settings;
using MDMS.Application.Features.Users;
using MDMS.Application.Features.Zones;
using MDMS.Domain.Enums;
using MDMS.Infrastructure.Features.Meters;
using MDMS.Infrastructure.Features.Settings;
using MDMS.Infrastructure.Features.Analytics;
using MDMS.Infrastructure.Features.Alerts;
using MDMS.Infrastructure.Features.AuditLogs;
using MDMS.Infrastructure.Features.Users;
using MDMS.Infrastructure.Features.Zones;
using MDMS.Infrastructure.Identity;
using MDMS.Infrastructure.Persistence;
using Microsoft.AspNetCore.Identity;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace MDMS.Tests;

public sealed class DevelopmentDataSeederTests
{
    [Fact]
    public async Task SeedAsync_IsIdempotentAndPreservesRequiredRelationships()
    {
        await using var connection = new SqliteConnection("Data Source=:memory:");
        await connection.OpenAsync();

        var services = new ServiceCollection();
        services.AddLogging();
        services.AddDbContext<ApplicationDbContext>(options => options.UseSqlite(connection));
        services
            .AddIdentity<ApplicationUser, IdentityRole<Guid>>()
            .AddEntityFrameworkStores<ApplicationDbContext>()
            .AddDefaultTokenProviders();

        await using var provider = services.BuildServiceProvider();
        await using (var scope = provider.CreateAsyncScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
            await db.Database.EnsureCreatedAsync();
        }

        await DevelopmentDataSeeder.SeedAsync(provider);
        var firstRun = await GetCountsAsync(provider);

        await DevelopmentDataSeeder.SeedAsync(provider);
        var secondRun = await GetCountsAsync(provider);

        Assert.Equal(firstRun, secondRun);
        Assert.Equal(4, secondRun.Zones);
        Assert.Equal(53, secondRun.Users);
        Assert.Equal(3, secondRun.Roles);
        Assert.Equal(48, secondRun.CustomerAccounts);
        Assert.Equal(56, secondRun.Meters);
        Assert.Equal(36, secondRun.MeterReadings);
        Assert.Equal(576, secondRun.Bills);
        Assert.Equal(365, secondRun.BillDays);
        Assert.Equal(20, secondRun.Alerts);
        Assert.Equal(15, secondRun.Notifications);
        Assert.Equal(30, secondRun.AuditLogs);
        Assert.Equal(4, secondRun.ZoneSettings);
        Assert.Equal(1, secondRun.EnterpriseSettings);
        Assert.Equal(48, secondRun.UserNotificationPreferences);

        await using var verificationScope = provider.CreateAsyncScope();
        var verificationDb =
            verificationScope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        var userManager =
            verificationScope.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>();
        var zones = await verificationDb.Zones.AsNoTracking().ToListAsync();
        foreach (var zone in zones)
        {
            var admin = await verificationDb.Users
                .SingleAsync(user => user.Id == zone.AssignedAdminId);
            Assert.Equal(zone.Id, admin.ZoneId);
            Assert.Contains("Zone Admin", await userManager.GetRolesAsync(admin));
        }

        var invalidMeterRelationships = await verificationDb.Meters
            .Join(
                verificationDb.CustomerAccounts,
                meter => meter.CustomerAccountId,
                account => account.Id,
                (meter, account) => new { meter, account })
            .Join(
                verificationDb.Users,
                row => row.account.ApplicationUserId,
                user => user.Id,
                (row, user) => new { row.meter, row.account, user })
            .CountAsync(row => row.user.ZoneId != row.account.ZoneId);

        Assert.Equal(0, invalidMeterRelationships);

        var billsPerAccount = await verificationDb.Bills
            .GroupBy(bill => bill.CustomerAccountId)
            .Select(group => group.Count())
            .ToArrayAsync();
        Assert.All(billsPerAccount, count => Assert.Equal(12, count));

        var zoneQueryService = new ZoneQueryService(verificationDb);
        var filteredZones = await zoneQueryService.GetZonesAsync(
            new ZoneListQuery(
                Page: 1,
                PageSize: 1,
                Search: "zone 2",
                Status: ZoneStatus.Active,
                SortBy: ZoneSortField.Name,
                SortDescending: false));

        Assert.Equal(1, filteredZones.Total);
        Assert.Single(filteredZones.Items);
        Assert.Equal("ZN-002", filteredZones.Items[0].ZoneCode);

        var zoneDetails = await zoneQueryService.GetZoneByIdAsync(filteredZones.Items[0].Id);
        Assert.NotNull(zoneDetails);
        Assert.Equal(12, zoneDetails.TotalMeters);
        var zoneSummary = await zoneQueryService.GetZoneSummaryAsync(zoneDetails.Id);
        Assert.NotNull(zoneSummary);
        Assert.Equal(12, zoneSummary.TotalMeters);
        Assert.Equal(11, zoneSummary.ActiveMeters);
        Assert.Equal(12, zoneSummary.Consumers);
        Assert.Null(await zoneQueryService.GetZoneByIdAsync(Guid.Empty));
        Assert.Null(await zoneQueryService.GetZoneSummaryAsync(Guid.Empty));

        var meterQueryService = new MeterQueryService(verificationDb);
        var meters = await meterQueryService.GetMetersAsync(
            new MeterListQuery(
                zoneDetails.Id,
                Page: 1,
                PageSize: 2,
                Search: null,
                Status: MeterStatus.Active,
                SortBy: MeterSortField.MeterNo,
                SortDescending: false));
        Assert.Equal(11, meters.Total);
        Assert.Equal(2, meters.Items.Count);
        Assert.All(meters.Items, meter => Assert.Equal("Active", meter.Status));
        var allMeters = await meterQueryService.GetMetersAsync(
            new MeterListQuery(
                ZoneId: null,
                Page: 1,
                PageSize: 5,
                Search: null,
                Status: null,
                SortBy: MeterSortField.MeterNo,
                SortDescending: false));
        Assert.Equal(56, allMeters.Total);
        Assert.Equal(5, allMeters.Items.Count);

        var userQueryService = new UserQueryService(verificationDb);
        var users = await userQueryService.GetUsersAsync(
            new EnterpriseUserListQuery(
                zoneDetails.Id,
                Page: 1,
                PageSize: 2,
                Search: "consumer.013",
                IsActive: true,
                Category: EnterpriseUserCategory.All,
                SortBy: EnterpriseUserSortField.UserCode,
                SortDescending: false));
        Assert.Equal(1, users.Total);
        Assert.Single(users.Items);
        Assert.Equal("Consumer", users.Items[0].Role);
        var usersByCode = await userQueryService.GetUsersAsync(
            new EnterpriseUserListQuery(
                zoneDetails.Id,
                Page: 1,
                PageSize: 2,
                Search: users.Items[0].UserCode,
                IsActive: null,
                Category: EnterpriseUserCategory.All,
                SortBy: EnterpriseUserSortField.UserCode,
                SortDescending: false));
        Assert.Equal(1, usersByCode.Total);
        var allUsers = await userQueryService.GetUsersAsync(
            new EnterpriseUserListQuery(
                ZoneId: null,
                Page: 1,
                PageSize: 5,
                Search: null,
                IsActive: null,
                Category: EnterpriseUserCategory.All,
                SortBy: EnterpriseUserSortField.Name,
                SortDescending: false));
        var admins = await userQueryService.GetUsersAsync(
            new EnterpriseUserListQuery(
                ZoneId: null,
                Page: 1,
                PageSize: 5,
                Search: null,
                IsActive: null,
                Category: EnterpriseUserCategory.Admins,
                SortBy: EnterpriseUserSortField.Name,
                SortDescending: false));
        var consumers = await userQueryService.GetUsersAsync(
            new EnterpriseUserListQuery(
                ZoneId: null,
                Page: 1,
                PageSize: 5,
                Search: null,
                IsActive: null,
                Category: EnterpriseUserCategory.Consumers,
                SortBy: EnterpriseUserSortField.Name,
                SortDescending: false));
        Assert.Equal(53, allUsers.Total);
        Assert.Equal(5, admins.Total);
        Assert.Equal(48, consumers.Total);

        var analyticsQueryService = new EnterpriseAnalyticsQueryService(verificationDb);
        var dashboard = await analyticsQueryService.GetDashboardAsync();
        Assert.Equal(4, dashboard.TotalZones);
        Assert.Equal(56, dashboard.TotalMeters);
        Assert.Equal(5, dashboard.RecentCriticalAlerts.Count);

        var zoneAverages = await analyticsQueryService.GetZoneAveragesAsync();
        Assert.Equal(4, zoneAverages.Count);
        Assert.Contains(zoneAverages, average => average.TotalKwh > 0);

        var weeklyReport = await analyticsQueryService.GetZoneComparisonAsync(
            EnterpriseReportPeriod.Week);
        var monthlyReport = await analyticsQueryService.GetZoneComparisonAsync(
            EnterpriseReportPeriod.Month);
        var yearlyReport = await analyticsQueryService.GetZoneComparisonAsync(
            EnterpriseReportPeriod.Year);
        Assert.Equal(7, weeklyReport.Count);
        Assert.Equal(5, monthlyReport.Count);
        Assert.Equal(12, yearlyReport.Count);
        Assert.Contains(yearlyReport, row => row.ZoneTotals.Values.Any(total => total > 0));

        var userStatus = await analyticsQueryService.GetUserStatusByYearAsync();
        Assert.NotEmpty(userStatus);
        Assert.Equal(53, userStatus.Sum(row => row.Active + row.Deactivated));

        var alertQueryService = new AlertQueryService(verificationDb);
        var alerts = await alertQueryService.GetAlertsAsync(
            new AlertListQuery(
                ZoneId: null,
                Page: 1,
                PageSize: 3,
                Search: null,
                Severity: AlertSeverity.Critical,
                Status: null,
                ExcludeResolved: true,
                SortBy: AlertSortField.CreatedAt,
                SortDescending: true));
        Assert.Equal(7, alerts.Total);
        Assert.Equal(3, alerts.Items.Count);
        Assert.Equal("ALT-019", alerts.Items[0].AlertCode);

        var auditLogQueryService = new AuditLogQueryService(verificationDb);
        var auditLogs = await auditLogQueryService.GetAuditLogsAsync(
            new AuditLogListQuery(
                Page: 1,
                PageSize: 5,
                Search: "viewed zone",
                User: "Development Zone Admin 3",
                Status: AuditLogStatus.Failed,
                From: new DateTimeOffset(2025, 12, 1, 9, 0, 0, TimeSpan.Zero),
                To: new DateTimeOffset(2025, 12, 1, 10, 0, 0, TimeSpan.Zero),
                SortBy: AuditLogSortField.Timestamp,
                SortDescending: true));
        Assert.Equal(1, auditLogs.Total);
        Assert.Single(auditLogs.Items);
        Assert.Equal("LOG-007", auditLogs.Items[0].LogCode);

        var settingsService = new EnterpriseSettingsService(verificationDb);
        var savedSettings = await settingsService.GetAsync();
        Assert.NotNull(savedSettings);
        Assert.Equal("en-IN", savedSettings.Localisation.DefaultLanguage);
        var updatedSettings = await settingsService.UpdateAsync(
            new EnterpriseSettingsDto(
                new DataRetentionSettingsDto(24, 8),
                new EnterprisePolicySettingsDto(45, 180),
                new LocalisationSettingsDto("UTC", "en", "USD"),
                new NotificationSettingsDto(false, true, true, true)));
        Assert.NotNull(updatedSettings);
        Assert.Equal(24, updatedSettings.DataRetention.MeterReadingsMonths);
        Assert.Equal(8, updatedSettings.DataRetention.BillsYears);
        Assert.Equal("UTC", updatedSettings.Localisation.TimeZone);
        Assert.True(updatedSettings.Notifications.CriticalAlertsOnly);

        await Assert.ThrowsAsync<ArgumentOutOfRangeException>(() =>
            zoneQueryService.GetZonesAsync(
                new ZoneListQuery(
                    Page: 1,
                    PageSize: 101,
                    Search: null,
                    Status: null,
                    SortBy: ZoneSortField.Name,
                    SortDescending: false)));
    }

    [Fact]
    public void CreatePlan_UsesStableIdsAndRequiredMinimums()
    {
        var first = DevelopmentDataSeeder.CreatePlan();
        var second = DevelopmentDataSeeder.CreatePlan();

        Assert.Equal(first.Users.Select(user => user.Id), second.Users.Select(user => user.Id));
        Assert.Equal(
            first.CustomerAccounts.Select(account => account.Id),
            second.CustomerAccounts.Select(account => account.Id));
        Assert.Equal(first.Zones.Select(zone => zone.Id), second.Zones.Select(zone => zone.Id));
        Assert.Equal(first.Meters.Select(meter => meter.Id), second.Meters.Select(meter => meter.Id));
        Assert.Equal(4, first.Zones.Count);
        Assert.Equal(48, first.Users.Count(user => user.Role == "End-user"));
        Assert.Equal(20, first.Alerts.Count);
        Assert.Equal(15, first.Notifications.Count);
        Assert.Equal(30, first.AuditLogs.Count);
    }

    private static async Task<SeedCounts> GetCountsAsync(IServiceProvider services)
    {
        await using var scope = services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();

        return new SeedCounts(
            await db.Users.CountAsync(),
            await db.Roles.CountAsync(),
            await db.Zones.CountAsync(),
            await db.CustomerAccounts.CountAsync(),
            await db.Meters.CountAsync(),
            await db.MeterReadings.CountAsync(),
            await db.Bills.CountAsync(),
            await db.BillDailyReadings.CountAsync(),
            await db.Alerts.CountAsync(),
            await db.Notifications.CountAsync(),
            await db.AuditLogs.CountAsync(),
            await db.ZoneSettings.CountAsync(),
            await db.EnterpriseSettings.CountAsync(),
            await db.UserNotificationPreferences.CountAsync());
    }

    private sealed record SeedCounts(
        int Users,
        int Roles,
        int Zones,
        int CustomerAccounts,
        int Meters,
        int MeterReadings,
        int Bills,
        int BillDays,
        int Alerts,
        int Notifications,
        int AuditLogs,
        int ZoneSettings,
        int EnterpriseSettings,
        int UserNotificationPreferences);
}
