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

public sealed record DevelopmentSeedCredential(
    string Email,
    string Password,
    string Role);

public sealed record DevelopmentSeedPlan(
    IReadOnlyList<DevelopmentSeedUser> Users,
    IReadOnlyList<CustomerAccount> CustomerAccounts,
    IReadOnlyList<Zone> Zones,
    IReadOnlyList<ZoneServiceArea> ZoneServiceAreas,
    IReadOnlyList<ZoneTeamMember> ZoneTeamMembers,
    IReadOnlyList<ZoneAlert> ZoneAlerts,
    IReadOnlyList<Meter> Meters,
    IReadOnlyList<MeterReading> MeterReadings,
    IReadOnlyList<Bill> Bills,
    IReadOnlyList<BillDailyReading> BillDays,
    IReadOnlyList<Payment> Payments,
    IReadOnlyList<EndUserNotification> EndUserNotifications,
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
    private const int EnterpriseAdminCount = 2;
    private const int ZoneCount = 3;
    private const int ConsumersPerZone = 2;
    private const int BillingYear = 2025;

    public static async Task<IReadOnlyList<DevelopmentSeedCredential>> SeedAsync(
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

        var credentials = new List<DevelopmentSeedCredential>(plan.Users.Count);
        foreach (var seedUser in plan.Users)
        {
            var password = GeneratePassword();
            await EnsureUserAsync(userManager, seedUser, password);
            credentials.Add(new DevelopmentSeedCredential(
                seedUser.Email,
                password,
                seedUser.Role));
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

        var seedMeterIds = plan.Meters.Select(meter => meter.Id).ToArray();
        var existingSeedMeters = await db.Meters
            .Where(meter => seedMeterIds.Contains(meter.Id))
            .ToDictionaryAsync(meter => meter.Id, cancellationToken);
        foreach (var seedMeter in plan.Meters)
        {
            if (!existingSeedMeters.TryGetValue(seedMeter.Id, out var existingMeter))
            {
                db.Meters.Add(seedMeter);
                continue;
            }

            if (existingMeter.ZoneId is not null && existingMeter.ZoneId != seedMeter.ZoneId)
            {
                throw new InvalidOperationException(
                    $"Development meter {seedMeter.MeterNumber} is assigned to a conflicting zone.");
            }

            existingMeter.ZoneId = seedMeter.ZoneId;
            existingMeter.CustomerAccountId ??= seedMeter.CustomerAccountId;
            existingMeter.CustomerName = string.IsNullOrWhiteSpace(existingMeter.CustomerName)
                ? seedMeter.CustomerName
                : existingMeter.CustomerName;
            existingMeter.CustomerEmail = string.IsNullOrWhiteSpace(existingMeter.CustomerEmail)
                ? seedMeter.CustomerEmail
                : existingMeter.CustomerEmail;
            existingMeter.ServiceAddress = string.IsNullOrWhiteSpace(existingMeter.ServiceAddress)
                ? seedMeter.ServiceAddress
                : existingMeter.ServiceAddress;
            existingMeter.Address ??= seedMeter.Address;
            existingMeter.MeterType = string.IsNullOrWhiteSpace(existingMeter.MeterType)
                ? seedMeter.MeterType
                : existingMeter.MeterType;
            existingMeter.TariffPlan = string.IsNullOrWhiteSpace(existingMeter.TariffPlan)
                ? seedMeter.TariffPlan
                : existingMeter.TariffPlan;
            existingMeter.MonthlyUsageKwh = existingMeter.MonthlyUsageKwh == 0
                ? seedMeter.MonthlyUsageKwh
                : existingMeter.MonthlyUsageKwh;
            existingMeter.LastReadingKwh = existingMeter.LastReadingKwh == 0
                ? seedMeter.LastReadingKwh
                : existingMeter.LastReadingKwh;
            existingMeter.LastSyncAt ??= seedMeter.LastSyncAt;
        }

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

        var paymentIds = await db.Payments.Select(payment => payment.Id).ToHashSetAsync(cancellationToken);
        db.Payments.AddRange(plan.Payments.Where(payment => !paymentIds.Contains(payment.Id)));

        var endUserNotificationIds = await db.EndUserNotifications
            .Select(notification => notification.Id)
            .ToHashSetAsync(cancellationToken);
        db.EndUserNotifications.AddRange(
            plan.EndUserNotifications.Where(notification => !endUserNotificationIds.Contains(notification.Id)));

        var alertIds = await db.Alerts.Select(alert => alert.Id).ToHashSetAsync(cancellationToken);
        db.Alerts.AddRange(plan.Alerts.Where(alert => !alertIds.Contains(alert.Id)));

        var zoneServiceAreaIds = await db.ZoneServiceAreas
            .Select(area => area.Id)
            .ToHashSetAsync(cancellationToken);
        db.ZoneServiceAreas.AddRange(
            plan.ZoneServiceAreas.Where(area => !zoneServiceAreaIds.Contains(area.Id)));

        var zoneTeamMemberIds = await db.ZoneTeamMembers
            .Select(member => member.Id)
            .ToHashSetAsync(cancellationToken);
        db.ZoneTeamMembers.AddRange(
            plan.ZoneTeamMembers.Where(member => !zoneTeamMemberIds.Contains(member.Id)));

        var zoneAlertIds = await db.ZoneAlerts
            .Select(alert => alert.Id)
            .ToHashSetAsync(cancellationToken);
        db.ZoneAlerts.AddRange(
            plan.ZoneAlerts.Where(alert => !zoneAlertIds.Contains(alert.Id)));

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
            "Development seed verified: {ZoneCount} zones, {ConsumerCount} consumers, {EnterpriseAdminCount} enterprise admins, {ZoneAdminCount} zone admins, {MeterCount} meters, {BillCount} bills, {PaymentCount} payments, {ZoneAlertCount} zone alerts, {NotificationCount} end-user notifications, and {AuditLogCount} audit logs.",
            plan.Zones.Count,
            plan.Users.Count(user => user.Role == ConsumerRole),
            plan.Users.Count(user => user.Role == EnterpriseAdminRole),
            plan.Users.Count(user => user.Role == ZoneAdminRole),
            plan.Meters.Count,
            plan.Bills.Count,
            plan.Payments.Count,
            plan.ZoneAlerts.Count,
            plan.EndUserNotifications.Count,
            plan.AuditLogs.Count);
        return credentials;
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

        var zoneServiceAreas = zones
            .SelectMany((zone, zoneIndex) => new[] { "North", "South" }
                .Select((direction, areaIndex) => new ZoneServiceArea
                {
                    Id = CreateId($"zone-service-area-{zoneIndex + 1}-{areaIndex + 1}"),
                    ZoneId = zone.Id,
                    Name = $"Zone {zoneIndex + 1} {direction}"
                }))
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

        for (var index = 2; index <= EnterpriseAdminCount; index++)
        {
            users.Add(new DevelopmentSeedUser(
                CreateId($"enterprise-admin-{index}"),
                $"enterprise.admin.{index:00}@mdms.invalid",
                $"Development Enterprise Admin {index:00}",
                EnterpriseAdminRole,
                null));
        }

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

        var zoneTeamMembers = users
            .Where(user => user.Role == ZoneAdminRole)
            .Select((user, index) => new ZoneTeamMember
            {
                Id = CreateId($"zone-team-member-{index + 1}"),
                ZoneId = user.ZoneId!.Value,
                ApplicationUserId = user.Id,
                Name = user.DisplayName,
                Email = user.Email,
                Phone = $"+91 90000 000{index + 1:00}",
                Role = ZoneAdminRole,
                Status = "Active",
                LastActiveAt = new DateTimeOffset(2025, 12, 1, 9, 0, 0, TimeSpan.Zero)
                    .AddDays(index),
                JoinedOn = new DateOnly(2024, 1, 1).AddDays(index)
            })
            .ToArray();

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
            var customer = users[EnterpriseAdminCount + ZoneCount + customerIndex - 1];
            var customerAccountId = customerAccountByUser[customer.Id].Id;
            var zone = zones[(customerIndex - 1) / ConsumersPerZone];
            var serviceArea = zoneServiceAreas
                .Where(area => area.ZoneId == zone.Id)
                .ElementAt((customerIndex - 1) % ConsumersPerZone);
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
                    ZoneId = zone.Id,
                    MeterNumber = $"MTR-{customerIndex:000}-{meterIndex:00}",
                    CustomerName = customer.DisplayName,
                    CustomerEmail = customer.Email,
                    ServiceAddress = $"{serviceArea.Name}, Development address {customerIndex}",
                    Address = $"Development address {customerIndex}, {meterIndex}",
                    MeterType = meterIndex == 1 ? "Smart meter" : "Prepaid meter",
                    IsActive = status == MeterStatus.Active,
                    Status = status,
                    InstalledOn = new DateOnly(2023, 1, 1).AddDays(customerIndex),
                    Tariff = customerIndex % 2 == 0 ? "Residential" : "Commercial",
                    TariffPlan = "Residential · Standard",
                    MonthlyUsageKwh = 100m + customerIndex * 10m + meterIndex * 5m,
                    LastReadingKwh = 10000m + customerIndex * 100m + meterIndex * 10m,
                    LastSyncAt = new DateTimeOffset(2025, 12, 1, 8, 0, 0, TimeSpan.Zero)
                        .AddDays(customerIndex)
                });
            }
        }

        var firstMeterId = CreateId("meter-1-1");
        var bills = new List<Bill>();
        var billDays = new List<BillDailyReading>();
        var payments = new List<Payment>();
        var endUserNotifications = new List<EndUserNotification>();
        var meterReadings = new List<MeterReading>();
        var cumulativeReading = 10000m;

        for (var customerIndex = 1; customerIndex <= ZoneCount * ConsumersPerZone; customerIndex++)
        {
            var customer = users[EnterpriseAdminCount + ZoneCount + customerIndex - 1];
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
                else
                {
                    var monthDays = DateTime.DaysInMonth(billingMonth.Year, billingMonth.Month);
                    var readingDays = new[] { 1, (monthDays + 1) / 2, monthDays }.Distinct().ToArray();
                    var consumptionValues = new[] { 10m, 14m, 12m };
                    var totalConsumption = consumptionValues.Take(readingDays.Length).Sum();
                    var allocatedCost = 0m;
                    var runningReading = 10000m + customerIndex * 1000m + monthIndex * 100m;

                    for (var readingIndex = 0; readingIndex < readingDays.Length; readingIndex++)
                    {
                        var day = readingDays[readingIndex];
                        var consumption = consumptionValues[readingIndex];
                        runningReading += consumption;
                        var cost = readingIndex == readingDays.Length - 1
                            ? amount - allocatedCost
                            : decimal.Round(amount * consumption / totalConsumption, 2);
                        allocatedCost += cost;
                        billDays.Add(new BillDailyReading
                        {
                            Id = CreateId(
                                $"bill-day-{customerIndex}-{billingMonth:yyyy-MM}-{day:00}"),
                            BillId = bill.Id,
                            ReadingDate = new DateOnly(billingMonth.Year, billingMonth.Month, day),
                            ReadingKwh = runningReading,
                            ConsumptionKwh = consumption,
                            Cost = cost
                        });
                    }
                }

                if (customerIndex > 1)
                {
                    var monthlyConsumption = 100m + customerIndex * 10m + monthIndex;
                    meterReadings.Add(new MeterReading
                    {
                        Id = CreateId($"monthly-reading-{customerIndex}-{billingMonth:yyyy-MM}"),
                        MeterId = CreateId($"meter-{customerIndex}-1"),
                        ReadingKwh = 10000m + customerIndex * 1000m + monthIndex * 100m,
                        ConsumptionKwh = monthlyConsumption,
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

                if (status == BillStatus.Paid)
                {
                    payments.Add(new Payment
                    {
                        Id = CreateId($"payment-{customerIndex}-{billingMonth:yyyy-MM}"),
                        BillId = bill.Id,
                        PaymentDate = new DateTimeOffset(
                            billingMonth.Year,
                            billingMonth.Month,
                            DateTime.DaysInMonth(billingMonth.Year, billingMonth.Month),
                            12,
                            0,
                            0,
                            TimeSpan.Zero),
                        Amount = amount,
                        Method = customerIndex % 2 == 0 ? "UPI" : "Card",
                        TransactionId = $"DEV-TXN-{customerIndex:000}-{monthIndex + 1:00}",
                        Status = PaymentStatus.Successful
                    });
                }
                }

            endUserNotifications.AddRange(
                [
                    new EndUserNotification
                    {
                        Id = CreateId($"end-user-notification-{customerIndex}-payment"),
                        CustomerAccountId = customerAccountId,
                        Type = "Payment",
                        Title = "Payment received",
                        Message = "Your development sample payment was received.",
                        CreatedAt = new DateTimeOffset(2025, 12, 1, 10, 0, 0, TimeSpan.Zero)
                            .AddDays(customerIndex),
                        IsRead = customerIndex % 2 == 0,
                        ActionLabel = "View bills",
                        ActionTo = "/user/bills"
                    },
                    new EndUserNotification
                    {
                        Id = CreateId($"end-user-notification-{customerIndex}-reading"),
                        CustomerAccountId = customerAccountId,
                        Type = "Reading",
                        Title = "Meter reading updated",
                        Message = "A new development sample meter reading is available.",
                        CreatedAt = new DateTimeOffset(2025, 12, 2, 10, 0, 0, TimeSpan.Zero)
                            .AddDays(customerIndex),
                        IsRead = false,
                        ActionLabel = "View readings",
                        ActionTo = "/user/readings"
                    }
                ]);
            }

        var zoneAlerts = Enumerable.Range(1, ZoneCount * 2)
            .Select(index =>
            {
                var zoneIndex = (index - 1) / 2;
                var customerIndex = index;
                var meter = meters.Single(item => item.Id == CreateId($"meter-{customerIndex}-1"));
                return new ZoneAlert
                {
                    Id = CreateId($"zone-alert-{index}"),
                    ZoneId = zones[zoneIndex].Id,
                    Title = index % 2 == 0 ? "Unusual consumption detected" : "Meter communication delayed",
                    Detail = $"Development alert for meter {meter.MeterNumber}.",
                    MeterNumber = meter.MeterNumber,
                    Location = meter.ServiceAddress,
                    Severity = index % 2 == 0 ? "High" : "Medium",
                    Status = index % 2 == 0 ? "Open" : "Acknowledged",
                    CreatedAt = new DateTimeOffset(2025, 12, 1, 9, 0, 0, TimeSpan.Zero)
                        .AddHours(index)
                };
            })
            .ToArray();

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

        var notifications = Enumerable.Range(1, ZoneCount * ConsumersPerZone)
            .Select(index => new Notification
            {
                Id = CreateId($"notification-{index}"),
                UserId = users[EnterpriseAdminCount + ZoneCount + index - 1].Id,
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
                var actor = users[EnterpriseAdminCount + (index - 1) % ZoneCount];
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
            zoneServiceAreas,
            zoneTeamMembers,
            zoneAlerts,
            meters,
            meterReadings,
            bills,
            billDays,
            payments,
            endUserNotifications,
            alerts,
            notifications,
            auditLogs,
            zoneSettings,
            enterpriseSettings,
            preferences);
    }

    private static async Task EnsureUserAsync(
        UserManager<ApplicationUser> userManager,
        DevelopmentSeedUser seedUser,
        string password)
    {
        var user = await userManager.FindByIdAsync(seedUser.Id.ToString());
        var isNewUser = user is null;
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

            var createResult = await userManager.CreateAsync(user, password);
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

        if (!isNewUser)
        {
            var passwordResult = await userManager.HasPasswordAsync(user)
                ? await ResetPasswordAsync(userManager, user, password)
                : await userManager.AddPasswordAsync(user, password);
            EnsureSucceeded(passwordResult, $"set the development password for {seedUser.Email}");
        }
    }

    private static async Task<IdentityResult> ResetPasswordAsync(
        UserManager<ApplicationUser> userManager,
        ApplicationUser user,
        string password)
    {
        var token = await userManager.GeneratePasswordResetTokenAsync(user);
        return await userManager.ResetPasswordAsync(user, token, password);
    }

    private static string GeneratePassword()
    {
        var randomPart = Convert.ToBase64String(RandomNumberGenerator.GetBytes(24))
            .Replace('+', 'A')
            .Replace('/', 'b');
        return $"{randomPart}A7a!";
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
