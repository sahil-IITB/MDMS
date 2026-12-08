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
    private const int ZoneCount = 4;
    private const int InitialConsumersPerZone = 2;
    private const int ConsumerCount = 48;
    private const int BillingYear = 2025;
    private const int MeterReadingHistoryDays = 365;
    private const string SeededHourlyReadingNotes = "Hourly development meter reading.";
    private const int HourlyHistoryDays = 90;
    private const int DefaultHourlyDays = 7;
    private const string SeededMeterReadingNotes = "Daily development meter reading.";

    public static async Task<IReadOnlyList<DevelopmentSeedCredential>> SeedAsync(
        IServiceProvider services,
        CancellationToken cancellationToken = default,
        bool hourlyReadings = false)
    {
        await using var scope = services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        var userManager = scope.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>();
        var roleManager = scope.ServiceProvider.GetRequiredService<RoleManager<IdentityRole<Guid>>>();
        var logger = scope.ServiceProvider
            .GetRequiredService<ILoggerFactory>()
            .CreateLogger("MDMS.API.DevelopmentDataSeeder");
        var plan = CreatePlan(hourlyReadings: hourlyReadings);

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
        var plannedZones = plan.Zones.ToDictionary(zone => zone.Id);
        var plannedZoneIds = plannedZones.Keys.ToArray();
        var existingZones = await db.Zones.Where(zone => plannedZoneIds.Contains(zone.Id))
            .ToListAsync(cancellationToken);
        foreach (var zone in existingZones.Where(zone => zone.Latitude is null && zone.Longitude is null))
        {
            var fixture = plannedZones[zone.Id];
            zone.Latitude = fixture.Latitude;
            zone.Longitude = fixture.Longitude;
        }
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
            if (existingMeter.Status == MeterStatus.Pending)
            {
                existingMeter.Status = MeterStatus.Active;
                existingMeter.IsActive = true;
            }
            existingMeter.MonthlyUsageKwh = seedMeter.MonthlyUsageKwh;
            existingMeter.LastReadingKwh = seedMeter.LastReadingKwh;
            existingMeter.LastSyncAt = seedMeter.LastSyncAt;
        }

        await RemoveObsoleteDevelopmentReadingsAsync(
            db,
            plan.Meters,
            plan.MeterReadings,
            cancellationToken);

        await db.SaveChangesAsync(cancellationToken);
        var seededMeterIds = plan.Meters.Select(meter => meter.Id).ToArray();
        var existingReadings = await db.MeterReadings.Where(reading => seededMeterIds.Contains(reading.MeterId) &&
            (reading.Notes == SeededMeterReadingNotes || reading.Notes == SeededHourlyReadingNotes))
            .ToDictionaryAsync(reading => reading.Id, cancellationToken);
        foreach (var reading in plan.MeterReadings)
        {
            if (existingReadings.TryGetValue(reading.Id, out var existing))
            {
                existing.ReadingKwh = reading.ReadingKwh;
                existing.ConsumptionKwh = reading.ConsumptionKwh;
            }
            else
            {
                db.MeterReadings.Add(reading);
            }
        }

        var seededAccountIds = plan.CustomerAccounts.Select(account => account.Id).ToArray();
        var existingBills = await db.Bills.Where(bill => seededAccountIds.Contains(bill.CustomerAccountId))
            .Select(bill => new { bill.CustomerAccountId, bill.BillingMonth }).ToListAsync(cancellationToken);
        var occupiedMonths = existingBills.Select(bill => (bill.CustomerAccountId, bill.BillingMonth)).ToHashSet();
        var newBills = plan.Bills.Where(bill => !occupiedMonths.Contains((bill.CustomerAccountId, bill.BillingMonth))).ToArray();
        var newBillIds = newBills.Select(bill => bill.Id).ToHashSet();
        db.Bills.AddRange(newBills);
        db.BillDailyReadings.AddRange(plan.BillDays.Where(day => newBillIds.Contains(day.BillId)));
        db.Payments.AddRange(plan.Payments.Where(payment => newBillIds.Contains(payment.BillId)));

        var endUserNotificationIds = await db.EndUserNotifications
            .Select(notification => notification.Id)
            .ToHashSetAsync(cancellationToken);
        db.EndUserNotifications.AddRange(
            plan.EndUserNotifications.Where(notification => !endUserNotificationIds.Contains(notification.Id)));

        var seedAlertIds = plan.Alerts.Select(alert => alert.Id).ToArray();
        var existingSeedAlerts = await db.Alerts
            .Where(alert => seedAlertIds.Contains(alert.Id))
            .ToDictionaryAsync(alert => alert.Id, cancellationToken);
        foreach (var seedAlert in plan.Alerts)
        {
            if (existingSeedAlerts.TryGetValue(seedAlert.Id, out var existingAlert))
            {
                existingAlert.ZoneId = seedAlert.ZoneId;
                existingAlert.MeterId = seedAlert.MeterId;
                existingAlert.Message = seedAlert.Message;
            }
            else
            {
                db.Alerts.Add(seedAlert);
            }
        }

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
        await RemoveLegacyDuplicateDevelopmentMetersAsync(db, cancellationToken);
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

    public static DevelopmentSeedPlan CreatePlan(DateOnly? readingsThroughDate = null, bool hourlyReadings = false)
    {
        var zones = Enumerable.Range(1, ZoneCount)
            .Select(index => new Zone
            {
                Id = CreateId($"zone-{index}"),
                ZoneCode = $"ZN-{index:000}",
                Code = $"ZN-{index:000}",
                Name = $"Development Zone {index}",
                Location = $"District {index}",
                Latitude = index switch { 1 => 12.9141, 2 => 13.3409, 3 => 13.0080, 4 => 13.0910, _ => null },
                Longitude = index switch { 1 => 74.8560, 2 => 74.7421, 3 => 74.7967, 4 => 74.7910, _ => null },
                Region = $"District {index}",
                Pincode = $"560{index:000}",
                Description = $"Deterministic development fixture for zone {index}.",
                AssignedAdminId = CreateId($"zone-admin-{index}"),
                AdministratorUserId = CreateId($"zone-admin-{index}"),
                Status = index == 3 ? ZoneStatus.Deactivated : ZoneStatus.Active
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
        var consumerZoneAssignments = CreateConsumerZoneAssignments(zones);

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

        for (var customerIndex = 1; customerIndex <= ConsumerCount; customerIndex++)
        {
            var zone = consumerZoneAssignments[customerIndex - 1];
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

        var consumerUsers = users.Where(user => user.Role == ConsumerRole).ToArray();
        var meters = new List<Meter>();
        var extraMeters = new List<Meter>();
        var serviceAreaCountsByZone = new Dictionary<Guid, int>();
        for (var customerIndex = 1; customerIndex <= ConsumerCount; customerIndex++)
        {
            var customer = consumerUsers[customerIndex - 1];
            var customerAccountId = customerAccountByUser[customer.Id].Id;
            var zone = consumerZoneAssignments[customerIndex - 1];
            var serviceAreaIndex = serviceAreaCountsByZone.GetValueOrDefault(zone.Id);
            var serviceArea = zoneServiceAreas
                .Where(area => area.ZoneId == zone.Id)
                .ElementAt(serviceAreaIndex % 2);
            serviceAreaCountsByZone[zone.Id] = serviceAreaIndex + 1;
            var status = MeterStatus.Active;

            meters.Add(CreateMeter(1));
            if (customerIndex % 12 == 0) extraMeters.Add(CreateMeter(3));

            Meter CreateMeter(int number) => new()
            {
                Id = CreateId($"meter-{customerIndex}-{number}"),
                CustomerAccountId = customerAccountId,
                ZoneId = zone.Id,
                MeterNumber = $"MTR-{customerIndex:000}-{number:00}",
                CustomerName = customer.DisplayName,
                CustomerEmail = customer.Email,
                ServiceAddress = $"{serviceArea.Name}, Development address {customerIndex}",
                Address = $"Development address {customerIndex}",
                MeterType = "Smart meter",
                IsActive = status == MeterStatus.Active,
                Status = status,
                InstalledOn = new DateOnly(2023, 1, 1).AddDays(customerIndex),
                Tariff = customerIndex % 2 == 0 ? "Residential" : "Commercial",
                TariffPlan = "Residential · Standard",
                MonthlyUsageKwh = 100m + customerIndex * 10m + 5m,
                LastReadingKwh = 10000m + customerIndex * 100m + 10m,
                LastSyncAt = new DateTimeOffset(2025, 12, 1, 8, 0, 0, TimeSpan.Zero)
                    .AddDays(customerIndex)
            };
        }

        meters.AddRange(extraMeters);

        var readingTimeZone = TimeZoneInfo.FindSystemTimeZoneById("Asia/Kolkata");
        var readingEndDate = readingsThroughDate ??
            DateOnly.FromDateTime(TimeZoneInfo.ConvertTime(DateTimeOffset.UtcNow, readingTimeZone).DateTime);
        var readingStartDate = readingEndDate.AddDays(-(MeterReadingHistoryDays - 1));
        var bills = new List<Bill>();
        var billDays = new List<BillDailyReading>();
        var payments = new List<Payment>();
        var endUserNotifications = new List<EndUserNotification>();
        var meterReadings = new List<MeterReading>();
        var firstBillingMonth = new DateOnly(readingEndDate.Year, readingEndDate.Month, 1).AddMonths(-12);

        for (var customerIndex = 1; customerIndex <= ConsumerCount; customerIndex++)
        {
            var customer = consumerUsers[customerIndex - 1];
            var customerAccountId = customerAccountByUser[customer.Id].Id;

            for (var monthIndex = 0; monthIndex < 12; monthIndex++)
            {
                var billingMonth = firstBillingMonth.AddMonths(monthIndex);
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
                    DueDate = billingMonth.AddMonths(1).AddDays(11),
                    Status = status
                };
                bills.Add(bill);

                var monthDays = DateTime.DaysInMonth(billingMonth.Year, billingMonth.Month);
                var dailyUsage = Enumerable.Range(0, monthDays)
                    .Select(day => DailyUsage(customerIndex, billingMonth.AddDays(day), 1) +
                        (customerIndex % 12 == 0 ? DailyUsage(customerIndex, billingMonth.AddDays(day), 3) : 0m))
                    .ToArray();
                var runningReading = customerIndex * 1000m + (billingMonth.DayNumber - firstBillingMonth.DayNumber) * 20m;
                var allocatedCost = 0m;
                var totalUsage = dailyUsage.Sum();
                for (var day = 0; day < monthDays; day++)
                {
                    runningReading += dailyUsage[day];
                    var cost = day == monthDays - 1 ? amount - allocatedCost
                        : decimal.Round(amount * dailyUsage[day] / totalUsage, 2);
                    allocatedCost += cost;
                    var seedKey = customerIndex == 1 ? "bill-day" : $"bill-day-{customerIndex}";
                    billDays.Add(new BillDailyReading
                    {
                        Id = CreateId($"{seedKey}-{billingMonth:yyyy-MM}-{day + 1:00}"),
                        BillId = bill.Id,
                        ReadingDate = billingMonth.AddDays(day),
                        ReadingKwh = runningReading,
                        ConsumptionKwh = dailyUsage[day],
                        Cost = cost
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
                        TransactionId = $"DEV-TXN-{customerIndex:000}-{billingMonth:yyyyMM}",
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
                var customerIndex = index;
                var meter = meters[customerIndex - 1];
                return new ZoneAlert
                {
                    Id = CreateId($"zone-alert-{index}"),
                    ZoneId = meter.ZoneId!.Value,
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

        foreach (var meter in meters)
        {
            var customerIndex = int.Parse(meter.MeterNumber.AsSpan(4, 3), CultureInfo.InvariantCulture);
            var meterNumber = meter.MeterNumber.EndsWith("-03", StringComparison.Ordinal) ? 3 : 1;
            var cumulativeReading = 10000m + customerIndex * 1000m;
            var currentMonthUsage = 0m;

            for (var dayOffset = 0; dayOffset < MeterReadingHistoryDays; dayOffset++)
            {
                var readingDate = readingStartDate.AddDays(dayOffset);
                var consumption = DailyUsage(customerIndex, readingDate, meterNumber);
                if (readingDate.Year == readingEndDate.Year &&
                    readingDate.Month == readingEndDate.Month)
                {
                    currentMonthUsage += consumption;
                }

                var hourlyDays = hourlyReadings && customerIndex <= 3 ? HourlyHistoryDays : DefaultHourlyDays;
                var hourly = dayOffset >= MeterReadingHistoryDays - hourlyDays;
                var sampleCount = hourly ? 24 : 1;
                var remainingUsage = consumption;
                for (var sample = 0; sample < sampleCount; sample++)
                {
                    var sampleUsage = sample == sampleCount - 1 ? remainingUsage
                        : decimal.Round(consumption * (sample + 1) / 300m, 4);
                    remainingUsage -= sampleUsage;
                    cumulativeReading += sampleUsage;
                    var localReadingTime = readingDate.ToDateTime(new TimeOnly(hourly ? sample : 8, 0), DateTimeKind.Unspecified);
                    var recordedAt = new DateTimeOffset(TimeZoneInfo.ConvertTimeToUtc(localReadingTime, readingTimeZone));
                    var readingKey = meterNumber == 1 ? $"{customerIndex}" : $"{customerIndex}-{meterNumber}";
                    meterReadings.Add(new MeterReading
                    {
                        Id = CreateId(hourly
                            ? $"demo-hourly-reading-{readingKey}-{readingDate:yyyy-MM-dd}-{sample:D2}"
                            : $"daily-reading-{readingKey}-{readingDate:yyyy-MM-dd}"),
                        MeterId = meter.Id,
                        ReadingKwh = cumulativeReading,
                        ConsumptionKwh = sampleUsage,
                        RecordedAt = recordedAt,
                        Notes = hourly ? SeededHourlyReadingNotes : SeededMeterReadingNotes
                    });
                    meter.LastSyncAt = recordedAt;
                }
            }

            meter.LastReadingKwh = cumulativeReading;
            meter.MonthlyUsageKwh = currentMonthUsage;
        }

        var alerts = Enumerable.Range(1, ConsumerCount)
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

        var notifications = Enumerable.Range(1, ConsumerCount)
            .Select(index => new Notification
            {
                Id = CreateId($"notification-{index}"),
                UserId = consumerUsers[index - 1].Id,
                Type = index % 2 == 0 ? "Bill due" : "Payment received",
                Message = $"Development notification {index}.",
                CreatedAt = new DateTimeOffset(2025, 12, 1, 10, 0, 0, TimeSpan.Zero)
                    .AddDays(index),
                IsRead = index % 3 == 0
            })
            .Concat(users.Where(user => user.Role != "End-user").Select(user => new Notification
            {
                Id = CreateId($"admin-notification-{user.Id:N}"),
                UserId = user.Id,
                Type = "Operations update",
                Message = "Review the alert center for seeded meter and service incidents.",
                CreatedAt = new DateTimeOffset(2025, 12, 8, 9, 0, 0, TimeSpan.Zero)
            }))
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
        else if (!string.Equals(user.Email, seedUser.Email, StringComparison.OrdinalIgnoreCase))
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
            user.DisplayName = seedUser.DisplayName;
            user.IsActive = true;
            user.DeactivatedAt = null;
            user.LockoutEnd = null;
            user.AccessFailedCount = 0;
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

    private static decimal DailyUsage(int customer, DateOnly date, int meter) =>
        2m + customer * 0.21m + meter * 0.9m +
        ((date.DayNumber * (customer % 13 + 3) + customer * 11) % 67) / 10m +
        (date.Month is >= 4 and <= 8 ? 1.5m : 0m);

    private static IReadOnlyList<Zone> CreateConsumerZoneAssignments(IReadOnlyList<Zone> zones)
    {
        const int legacyZones = 3;
        const int legacyConsumers = 20;
        var assignments = Enumerable.Range(0, legacyZones * InitialConsumersPerZone)
            .Select(index => zones[index / InitialConsumersPerZone])
            .ToList();
        var additionalAssignments = Enumerable.Range(0, legacyConsumers - assignments.Count)
            .Select(index => zones[index % legacyZones])
            .ToArray();
        var random = new Random(20_261_205);

        for (var index = additionalAssignments.Length - 1; index > 0; index--)
        {
            var otherIndex = random.Next(index + 1);
            (additionalAssignments[index], additionalAssignments[otherIndex]) =
                (additionalAssignments[otherIndex], additionalAssignments[index]);
        }

        assignments.AddRange(additionalAssignments);
        foreach (var zone in zones)
        {
            assignments.AddRange(Enumerable.Repeat(zone,
                ConsumerCount / ZoneCount - assignments.Count(assigned => assigned.Id == zone.Id)));
        }
        return assignments;
    }

    private static async Task RemoveLegacyDuplicateDevelopmentMetersAsync(
        ApplicationDbContext db,
        CancellationToken cancellationToken)
    {
        var duplicateMeterIndexes = Enumerable.Range(1, ConsumerCount)
            .ToDictionary(index => CreateId($"meter-{index}-2"), index => index);
        var duplicateMeterIds = duplicateMeterIndexes.Keys.ToArray();
        var duplicateMeters = await db.Meters
            .Where(meter => duplicateMeterIds.Contains(meter.Id))
            .ToListAsync(cancellationToken);

        foreach (var duplicateMeter in duplicateMeters)
        {
            var customerIndex = duplicateMeterIndexes[duplicateMeter.Id];
            var expectedAccountId = CreateId($"customer-account-{customerIndex:000}");
            var expectedMeterNumber = $"MTR-{customerIndex:000}-02";
            if (duplicateMeter.CustomerAccountId != expectedAccountId ||
                !string.Equals(
                    duplicateMeter.MeterNumber,
                    expectedMeterNumber,
                    StringComparison.Ordinal))
            {
                throw new InvalidOperationException(
                    $"A development duplicate meter ID conflicts with existing meter data ({duplicateMeter.MeterNumber}).");
            }
        }

        var foundDuplicateIds = duplicateMeters.Select(meter => meter.Id).ToArray();
        if (foundDuplicateIds.Length == 0)
        {
            return;
        }

        if (await db.Alerts.AnyAsync(
                alert => alert.MeterId.HasValue &&
                    foundDuplicateIds.Contains(alert.MeterId.Value),
                cancellationToken))
        {
            throw new InvalidOperationException(
                "Development duplicate meters are still referenced by non-seed alerts and cannot be removed safely.");
        }

        db.Meters.RemoveRange(duplicateMeters);
        await db.SaveChangesAsync(cancellationToken);
    }

    private static async Task RemoveObsoleteDevelopmentReadingsAsync(
        ApplicationDbContext db,
        IReadOnlyList<Meter> meters,
        IReadOnlyList<MeterReading> plannedReadings,
        CancellationToken cancellationToken)
    {
        var legacyReadingIds = Enumerable.Range(0, 12)
            .SelectMany(monthIndex =>
            {
                var billingMonth = new DateOnly(BillingYear, monthIndex + 1, 1);
                return Enumerable.Range(1, ConsumerCount)
                    .Select(customerIndex => customerIndex == 1
                        ? CreateId($"monthly-reading-{billingMonth:yyyy-MM}")
                        : CreateId($"monthly-reading-{customerIndex}-{billingMonth:yyyy-MM}"));
            })
            .Concat(Enumerable.Range(0, 24)
                .Select(hour => CreateId($"hourly-reading-2026-01-01-{hour:00}")))
            .ToArray();
        var legacyReadings = await db.MeterReadings
            .Where(reading => legacyReadingIds.Contains(reading.Id))
            .ToListAsync(cancellationToken);
        db.MeterReadings.RemoveRange(legacyReadings);

        var seededMeterIds = meters.Select(meter => meter.Id).ToArray();
        var plannedIds = plannedReadings.Select(reading => reading.Id).ToHashSet();
        var existingDailyReadings = await db.MeterReadings
            .Where(reading =>
                seededMeterIds.Contains(reading.MeterId) &&
                (reading.Notes == SeededMeterReadingNotes || reading.Notes == SeededHourlyReadingNotes))
            .ToListAsync(cancellationToken);
        var staleDailyReadings = existingDailyReadings
            .Where(reading =>
                !plannedIds.Contains(reading.Id))
            .ToArray();
        db.MeterReadings.RemoveRange(staleDailyReadings);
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
