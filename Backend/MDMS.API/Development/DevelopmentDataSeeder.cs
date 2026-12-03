using System.Security.Cryptography;
using System.Text;
using System.Globalization;
using MDMS.Domain.Entities;
using MDMS.Domain.Enums;
using MDMS.Infrastructure.Identity;
using MDMS.Infrastructure.Persistence;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace MDMS.API.Development;

public sealed record DevelopmentSeedUser(
    Guid Id,
    string Email,
    string DisplayName,
    string Role,
    Guid? ZoneId);

public sealed record DevelopmentSeedPlan(
    IReadOnlyList<DevelopmentSeedUser> Users,
    IReadOnlyList<CustomerAccount> CustomerAccounts,
    IReadOnlyList<Zone> Zones,
    IReadOnlyList<Meter> Meters,
    IReadOnlyList<MeterReading> MeterReadings,
    IReadOnlyList<Bill> Bills,
    IReadOnlyList<BillDailyReading> BillDays,
    IReadOnlyList<Alert> Alerts,
    IReadOnlyList<Notification> Notifications,
    IReadOnlyList<AuditLog> AuditLogs,
    IReadOnlyList<ZoneSettings> ZoneSettings,
    IReadOnlyList<EnterpriseSettings> EnterpriseSettings,
    IReadOnlyList<UserNotificationPreference> UserNotificationPreferences);

public static class DevelopmentDataSeeder
{
    private const string EnterpriseAdminRole = "Enterprise Admin";
    private const string ZoneAdminRole = "Zone Admin";
    private const string ConsumerRole = "End-user";
    private const int ZoneCount = 4;
    private const int ConsumersPerZone = 12;
    private const int BillingYear = 2025;

    public static async Task SeedAsync(
        IServiceProvider services,
        CancellationToken cancellationToken = default)
    {
        await using var scope = services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        var userManager = scope.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>();
        var roleManager = scope.ServiceProvider.GetRequiredService<RoleManager<IdentityRole<Guid>>>();
        var logger = scope.ServiceProvider
            .GetRequiredService<ILoggerFactory>()
            .CreateLogger("MDMS.API.DevelopmentDataSeeder");
        var plan = CreatePlan();

        await using var transaction = await db.Database.BeginTransactionAsync(cancellationToken);

        foreach (var role in new[] { EnterpriseAdminRole, ZoneAdminRole, ConsumerRole })
        {
            if (await roleManager.RoleExistsAsync(role))
            {
                continue;
            }

            var result = await roleManager.CreateAsync(new IdentityRole<Guid>(role));
            EnsureSucceeded(result, $"create the {role} role");
        }

        foreach (var seedUser in plan.Users)
        {
            await EnsureUserAsync(userManager, seedUser);
        }

        var zoneIds = await db.Zones.Select(zone => zone.Id).ToHashSetAsync(cancellationToken);
        db.Zones.AddRange(plan.Zones.Where(zone => !zoneIds.Contains(zone.Id)));
        await db.SaveChangesAsync(cancellationToken);

        foreach (var seedUser in plan.Users)
        {
            await EnsureUserZoneAsync(userManager, seedUser);
        }

        var customerAccountIds = await db.CustomerAccounts
            .Select(account => account.Id)
            .ToHashSetAsync(cancellationToken);
        db.CustomerAccounts.AddRange(
            plan.CustomerAccounts.Where(account => !customerAccountIds.Contains(account.Id)));
        await db.SaveChangesAsync(cancellationToken);

        var meterIds = await db.Meters.Select(meter => meter.Id).ToHashSetAsync(cancellationToken);
        db.Meters.AddRange(plan.Meters.Where(meter => !meterIds.Contains(meter.Id)));

        var readingIds = await db.MeterReadings
            .Select(reading => reading.Id)
            .ToHashSetAsync(cancellationToken);
        db.MeterReadings.AddRange(
            plan.MeterReadings.Where(reading => !readingIds.Contains(reading.Id)));

        var billIds = await db.Bills.Select(bill => bill.Id).ToHashSetAsync(cancellationToken);
        db.Bills.AddRange(plan.Bills.Where(bill => !billIds.Contains(bill.Id)));

        var billDayIds = await db.BillDailyReadings
            .Select(day => day.Id)
            .ToHashSetAsync(cancellationToken);
        db.BillDailyReadings.AddRange(
            plan.BillDays.Where(day => !billDayIds.Contains(day.Id)));

        var alertIds = await db.Alerts.Select(alert => alert.Id).ToHashSetAsync(cancellationToken);
        db.Alerts.AddRange(plan.Alerts.Where(alert => !alertIds.Contains(alert.Id)));

        var notificationIds = await db.Notifications
            .Select(notification => notification.Id)
            .ToHashSetAsync(cancellationToken);
        db.Notifications.AddRange(
            plan.Notifications.Where(notification => !notificationIds.Contains(notification.Id)));

        var auditLogIds = await db.AuditLogs.Select(log => log.Id).ToHashSetAsync(cancellationToken);
        db.AuditLogs.AddRange(plan.AuditLogs.Where(log => !auditLogIds.Contains(log.Id)));

        var zoneSettingIds = await db.ZoneSettings
            .Select(settings => settings.ZoneId)
            .ToHashSetAsync(cancellationToken);
        db.ZoneSettings.AddRange(
            plan.ZoneSettings.Where(settings => !zoneSettingIds.Contains(settings.ZoneId)));

        var enterpriseSettingIds = await db.EnterpriseSettings
            .Select(settings => settings.Id)
            .ToHashSetAsync(cancellationToken);
        db.EnterpriseSettings.AddRange(
            plan.EnterpriseSettings.Where(settings => !enterpriseSettingIds.Contains(settings.Id)));

        var preferenceUserIds = await db.UserNotificationPreferences
            .Select(preference => preference.UserId)
            .ToHashSetAsync(cancellationToken);
        db.UserNotificationPreferences.AddRange(
            plan.UserNotificationPreferences
                .Where(preference => !preferenceUserIds.Contains(preference.UserId)));

        await db.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);

        logger.LogInformation(
            "Development seed verified: {ZoneCount} zones, {ConsumerCount} consumers, {MeterCount} meters, {BillCount} bills, {AlertCount} alerts, {NotificationCount} notifications, and {AuditLogCount} audit logs.",
            plan.Zones.Count,
            plan.Users.Count(user => user.Role == ConsumerRole),
            plan.Meters.Count,
            plan.Bills.Count,
            plan.Alerts.Count,
            plan.Notifications.Count,
            plan.AuditLogs.Count);
    }

    public static DevelopmentSeedPlan CreatePlan()
    {
        var zones = Enumerable.Range(1, ZoneCount)
            .Select(index => new Zone
            {
                Id = CreateId($"zone-{index}"),
                ZoneCode = $"ZN-{index:000}",
                Code = $"ZN-{index:000}",
                Name = $"Development Zone {index}",
                Location = $"District {index}",
                Region = $"District {index}",
                Pincode = $"560{index:000}",
                Description = $"Deterministic development fixture for zone {index}.",
                AssignedAdminId = CreateId($"zone-admin-{index}"),
                AdministratorUserId = CreateId($"zone-admin-{index}"),
                Status = index == ZoneCount ? ZoneStatus.Deactivated : ZoneStatus.Active
            })
            .ToArray();

        var users = new List<DevelopmentSeedUser>
        {
            new(
                CreateId("enterprise-admin"),
                "enterprise.admin@mdms.invalid",
                "Development Enterprise Admin",
                EnterpriseAdminRole,
                null)
        };

        for (var zoneIndex = 1; zoneIndex <= ZoneCount; zoneIndex++)
        {
            users.Add(new DevelopmentSeedUser(
                CreateId($"zone-admin-{zoneIndex}"),
                $"zone.admin.{zoneIndex:00}@mdms.invalid",
                $"Development Zone Admin {zoneIndex}",
                ZoneAdminRole,
                zones[zoneIndex - 1].Id));
        }

        for (var customerIndex = 1; customerIndex <= ZoneCount * ConsumersPerZone; customerIndex++)
        {
            var zone = zones[(customerIndex - 1) / ConsumersPerZone];
            users.Add(new DevelopmentSeedUser(
                CreateId($"consumer-{customerIndex}"),
                $"consumer.{customerIndex:000}@mdms.invalid",
                $"Development Consumer {customerIndex:000}",
                ConsumerRole,
                zone.Id));
        }

        var customerAccounts = users
            .Where(user => user.Role == ConsumerRole)
            .Select((user, index) =>
            {
                var zone = zones.Single(item => item.Id == user.ZoneId);
                var customerIndex = index + 1;
                return new CustomerAccount
                {
                    Id = CreateId($"customer-account-{customerIndex:000}"),
                    ApplicationUserId = user.Id,
                    ZoneName = zone.Name,
                    IsActive = true,
                    TimeZoneId = "Asia/Kolkata",
                    ZoneId = zone.Id
                };
            })
            .ToArray();
        var customerAccountByUser = customerAccounts.ToDictionary(
            account => account.ApplicationUserId);

        var meters = new List<Meter>();
        for (var customerIndex = 1; customerIndex <= ZoneCount * ConsumersPerZone; customerIndex++)
        {
            var customer = users[ZoneCount + customerIndex];
            var customerAccountId = customerAccountByUser[customer.Id].Id;
            var meterCount = customerIndex <= 8 ? 2 : 1;
            var status = customerIndex % 11 == 0
                ? MeterStatus.Pending
                : MeterStatus.Active;

            for (var meterIndex = 1; meterIndex <= meterCount; meterIndex++)
            {
                var meterId = CreateId($"meter-{customerIndex}-{meterIndex}");
                meters.Add(new Meter
                {
                    Id = meterId,
                    CustomerAccountId = customerAccountId,
                    MeterNumber = $"MTR-{customerIndex:000}-{meterIndex:00}",
                    Address = $"Development address {customerIndex}, {meterIndex}",
                    IsActive = status == MeterStatus.Active,
                    Status = status,
                    InstalledOn = new DateOnly(2023, 1, 1).AddDays(customerIndex),
                    Tariff = customerIndex % 2 == 0 ? "Residential" : "Commercial"
                });
            }
        }

        var firstMeterId = CreateId("meter-1-1");
        var bills = new List<Bill>();
        var billDays = new List<BillDailyReading>();
        var meterReadings = new List<MeterReading>();
        var cumulativeReading = 10000m;

        for (var customerIndex = 1; customerIndex <= ZoneCount * ConsumersPerZone; customerIndex++)
        {
            var customer = users[ZoneCount + customerIndex];
            var customerAccountId = customerAccountByUser[customer.Id].Id;

            for (var monthIndex = 0; monthIndex < 12; monthIndex++)
            {
                var billingMonth = new DateOnly(BillingYear, monthIndex + 1, 1);
                var amount = 900m + customerIndex * 7m + monthIndex * 25m;
                var status = monthIndex == 10
                    ? BillStatus.Overdue
                    : monthIndex == 11
                        ? BillStatus.Pending
                        : BillStatus.Paid;
                var bill = new Bill
                {
                    Id = CreateId($"bill-{customerIndex}-{billingMonth:yyyy-MM}"),
                    CustomerAccountId = customerAccountId,
                    BillingMonthLabel = billingMonth.ToString("MMMM yyyy", CultureInfo.InvariantCulture),
                    BillingMonth = billingMonth,
                    Amount = amount,
                    DueDate = billingMonth.AddMonths(1).AddDays(4),
                    Status = status
                };
                bills.Add(bill);

                if (customerIndex == 1)
                {
                    var monthDays = DateTime.DaysInMonth(billingMonth.Year, billingMonth.Month);
                    var dailyReadings = Enumerable.Range(1, monthDays)
                        .Select(day => (Day: day, Consumption: 8m + day % 6))
                        .ToArray();
                    var totalConsumption = dailyReadings.Sum(reading => reading.Consumption);
                    var allocatedCost = 0m;

                    foreach (var dailyReading in dailyReadings)
                    {
                        cumulativeReading += dailyReading.Consumption;
                        var cost = dailyReading.Day == monthDays
                            ? amount - allocatedCost
                            : decimal.Round(
                                amount * dailyReading.Consumption / totalConsumption,
                                2);
                        allocatedCost += cost;

                        billDays.Add(new BillDailyReading
                        {
                            Id = CreateId(
                                $"bill-day-{billingMonth:yyyy-MM}-{dailyReading.Day:00}"),
                            BillId = bill.Id,
                            ReadingDate = new DateOnly(
                                billingMonth.Year,
                                billingMonth.Month,
                                dailyReading.Day),
                            ReadingKwh = cumulativeReading,
                            ConsumptionKwh = dailyReading.Consumption,
                            Cost = cost
                        });

                        if (dailyReading.Day == 15)
                        {
                            meterReadings.Add(new MeterReading
                            {
                                Id = CreateId($"monthly-reading-{billingMonth:yyyy-MM}"),
                                MeterId = firstMeterId,
                                ReadingKwh = cumulativeReading,
                                ConsumptionKwh = dailyReading.Consumption,
                                RecordedAt = new DateTimeOffset(
                                    billingMonth.Year,
                                    billingMonth.Month,
                                    15,
                                    8,
                                    0,
                                    0,
                                    TimeSpan.Zero),
                                Notes = "Monthly development sample."
                            });
                        }
                    }
                }
            }
        }

        for (var hour = 0; hour < 24; hour++)
        {
            cumulativeReading += 0.5m;
            meterReadings.Add(new MeterReading
            {
                Id = CreateId($"hourly-reading-2026-01-01-{hour:00}"),
                MeterId = firstMeterId,
                ReadingKwh = cumulativeReading,
                ConsumptionKwh = 0.5m,
                RecordedAt = new DateTimeOffset(2026, 1, 1, hour, 0, 0, TimeSpan.Zero),
                Notes = "Hourly development sample."
            });
        }

        var alerts = Enumerable.Range(1, 20)
            .Select(index =>
            {
                var meter = meters[(index - 1) % meters.Count];
                var zoneId = customerAccounts.Single(
                    account => account.Id == meter.CustomerAccountId).ZoneId;
                return new Alert
                {
                    Id = CreateId($"alert-{index}"),
                    AlertCode = $"ALT-{index:000}",
                    ZoneId = zoneId!.Value,
                    MeterId = meter.Id,
                    Type = index % 2 == 0 ? "High consumption" : "Reading anomaly",
                    Message = $"Development alert {index} for meter {meter.MeterNumber}.",
                    Severity = (AlertSeverity)((index - 1) % 3),
                    Status = (AlertStatus)((index - 1) % 3),
                    CreatedAt = new DateTimeOffset(2025, 12, 1, 9, 0, 0, TimeSpan.Zero)
                        .AddHours(index)
                };
            })
            .ToArray();

        var notifications = Enumerable.Range(1, 15)
            .Select(index => new Notification
            {
                Id = CreateId($"notification-{index}"),
                UserId = users[ZoneCount + index].Id,
                Type = index % 2 == 0 ? "Bill due" : "Payment received",
                Message = $"Development notification {index}.",
                CreatedAt = new DateTimeOffset(2025, 12, 1, 10, 0, 0, TimeSpan.Zero)
                    .AddDays(index),
                IsRead = index % 3 == 0
            })
            .ToArray();

        var auditLogs = Enumerable.Range(1, 30)
            .Select(index =>
            {
                var actor = users[1 + (index - 1) % ZoneCount];
                return new AuditLog
                {
                    Id = CreateId($"audit-log-{index}"),
                    LogCode = $"LOG-{index:000}",
                    Timestamp = new DateTimeOffset(2025, 12, 1, 8, 0, 0, TimeSpan.Zero)
                        .AddMinutes(index * 17),
                    UserId = actor.Id,
                    UserDisplayName = actor.DisplayName,
                    Action = index % 2 == 0 ? "Viewed report" : "Viewed zone",
                    Resource = index % 2 == 0 ? "Reports" : $"Zone {1 + index % ZoneCount}",
                    Status = index % 7 == 0 ? AuditLogStatus.Failed : AuditLogStatus.Success
                };
            })
            .ToArray();

        var zoneSettings = zones.Select(zone => new ZoneSettings
        {
            ZoneId = zone.Id,
            HighConsumptionThresholdKwh = 500m,
            LowConsumptionThresholdKwh = 5m,
            AbnormalReadingFrequencyMinutes = 60,
            InactiveMeterDurationHours = 24,
            EmailNotificationsEnabled = true,
            SmsNotificationsEnabled = zone.Id != zones[ZoneCount - 1].Id
        }).ToArray();

        var enterpriseSettings =
            new[]
            {
                new EnterpriseSettings
                {
                    Id = CreateId("enterprise-settings"),
                    MeterReadingsRetentionMonths = 24,
                    BillsRetentionYears = 7,
                    AutoLogoutMinutes = 30,
                    AuditLogRetentionDays = 365,
                    TimeZone = "Asia/Kolkata",
                    DefaultLanguage = "en-IN",
                    Currency = "INR",
                    EmailNotificationsEnabled = true,
                    SmsNotificationsEnabled = true,
                    PushNotificationsEnabled = false,
                    CriticalAlertsOnly = false
                }
            };

        var preferences = users
            .Where(user => user.Role == ConsumerRole)
            .Select((user, index) => new UserNotificationPreference
            {
                UserId = user.Id,
                EmailEnabled = true,
                SmsEnabled = index % 2 == 0,
                PushEnabled = false,
                CriticalAlertsOnly = false
            })
            .ToArray();

        return new DevelopmentSeedPlan(
            users,
            customerAccounts,
            zones,
            meters,
            meterReadings,
            bills,
            billDays,
            alerts,
            notifications,
            auditLogs,
            zoneSettings,
            enterpriseSettings,
            preferences);
    }

    private static async Task EnsureUserAsync(
        UserManager<ApplicationUser> userManager,
        DevelopmentSeedUser seedUser)
    {
        var user = await userManager.FindByIdAsync(seedUser.Id.ToString());
        if (user is null)
        {
            var emailMatch = await userManager.FindByEmailAsync(seedUser.Email);
            if (emailMatch is not null)
            {
                throw new InvalidOperationException(
                    $"Development seed email {seedUser.Email} is already assigned to another user.");
            }

            user = new ApplicationUser
            {
                Id = seedUser.Id,
                UserName = seedUser.Email,
                Email = seedUser.Email,
                DisplayName = seedUser.DisplayName,
                IsActive = true,
                ZoneId = null
            };

            var createResult = await userManager.CreateAsync(user);
            EnsureSucceeded(createResult, $"create development user {seedUser.Email}");
        }
        else if (!string.Equals(user.Email, seedUser.Email, StringComparison.OrdinalIgnoreCase) ||
                 !string.Equals(user.DisplayName, seedUser.DisplayName, StringComparison.Ordinal) ||
                 !user.IsActive)
        {
            throw new InvalidOperationException(
                $"Existing user {seedUser.Id} conflicts with the deterministic development seed.");
        }

        var roles = await userManager.GetRolesAsync(user);
        if (roles.Count == 0)
        {
            var roleResult = await userManager.AddToRoleAsync(user, seedUser.Role);
            EnsureSucceeded(roleResult, $"assign the {seedUser.Role} role to {seedUser.Email}");
        }
        else if (roles.Count != 1 ||
                 !string.Equals(roles[0], seedUser.Role, StringComparison.Ordinal))
        {
            throw new InvalidOperationException(
                $"Existing user {seedUser.Email} has roles that conflict with the development seed.");
        }
    }

    private static async Task EnsureUserZoneAsync(
        UserManager<ApplicationUser> userManager,
        DevelopmentSeedUser seedUser)
    {
        var user = await userManager.FindByIdAsync(seedUser.Id.ToString())
            ?? throw new InvalidOperationException(
                $"Development user {seedUser.Id} was not created.");

        if (user.ZoneId == seedUser.ZoneId)
        {
            return;
        }

        if (user.ZoneId is not null)
        {
            throw new InvalidOperationException(
                $"Existing user {seedUser.Email} has a zone that conflicts with the development seed.");
        }

        user.ZoneId = seedUser.ZoneId;
        var result = await userManager.UpdateAsync(user);
        EnsureSucceeded(result, $"assign a zone to {seedUser.Email}");
    }

    private static void EnsureSucceeded(IdentityResult result, string operation)
    {
        if (result.Succeeded)
        {
            return;
        }

        var errors = string.Join("; ", result.Errors.Select(error => error.Description));
        throw new InvalidOperationException($"Could not {operation}: {errors}");
    }

    private static Guid CreateId(string key)
    {
        var hash = SHA256.HashData(Encoding.UTF8.GetBytes($"MDMS-development-seed-v1:{key}"));
        return new Guid(hash.AsSpan(0, 16));
    }
}
