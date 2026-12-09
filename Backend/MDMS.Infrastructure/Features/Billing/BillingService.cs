using System.Data;
using System.Globalization;
using MDMS.Application.Features.Billing;
using MDMS.Domain.Entities;
using MDMS.Domain.Enums;
using MDMS.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;

namespace MDMS.Infrastructure.Features.Billing;

public sealed class BillingService(
    ApplicationDbContext db, TimeProvider timeProvider, IConfiguration? configuration = null) : IBillingService
{
    public async Task<MonthlyBillGenerationResult> GenerateMonthlyBillsAsync(
        DateOnly billingMonth, Guid actorId, CancellationToken cancellationToken, Guid? meterId = null)
    {
        if (billingMonth.Day != 1) throw new ArgumentException("Select the first day of a month.", nameof(billingMonth));

        var tariff = configuration?.GetValue<decimal?>("Billing:FixedTariffPerKwh") ?? 5m;
        var threshold = configuration?.GetValue<decimal?>("Billing:HighConsumptionThresholdKwh") ?? 200m;
        if (tariff <= 0 || threshold <= 0) throw new InvalidOperationException("Billing tariff and threshold must be positive.");

        await using var transaction = await db.Database.BeginTransactionAsync(IsolationLevel.Serializable, cancellationToken);
        var existingMeterIds = await db.Bills.Where(bill => bill.BillingMonth == billingMonth && bill.MeterId != null)
            .Select(bill => bill.MeterId!.Value).ToHashSetAsync(cancellationToken);
        var legacyAccountIds = await db.Bills.Where(bill => bill.BillingMonth == billingMonth && bill.MeterId == null)
            .Select(bill => bill.CustomerAccountId).ToHashSetAsync(cancellationToken);
        var meters = db.Meters.Where(meter => meter.IsActive && meter.CustomerAccount != null && meter.CustomerAccount.IsActive);
        if (meterId is Guid selected) meters = meters.Where(meter => meter.Id == selected);
        var candidates = await meters.Include(meter => meter.CustomerAccount).ToListAsync(cancellationToken);
        var now = timeProvider.GetUtcNow();
        var monthEnd = billingMonth.AddMonths(1);
        var generated = 0;
        var skipped = 0;

        foreach (var meter in candidates)
        {
            if (existingMeterIds.Contains(meter.Id) || legacyAccountIds.Contains(meter.CustomerAccountId!.Value))
            {
                skipped++;
                continue;
            }

            var account = meter.CustomerAccount!;
            var timeZone = TimeZoneInfo.FindSystemTimeZoneById(account.TimeZoneId);
            var start = ToUtcStart(billingMonth, timeZone);
            var end = ToUtcStart(monthEnd, timeZone);
            var readings = await db.MeterReadings.Where(reading => reading.MeterId == meter.Id &&
                    reading.RecordedAt >= start && reading.RecordedAt < end)
                .OrderBy(reading => reading.RecordedAt).ThenBy(reading => reading.Id)
                .Select(reading => new { reading.RecordedAt, reading.ReadingKwh }).ToListAsync(cancellationToken);
            if (readings.Count < 2 || readings[^1].ReadingKwh < readings[0].ReadingKwh) continue;

            var consumption = readings[^1].ReadingKwh - readings[0].ReadingKwh;
            var bill = new Bill
            {
                Id = Guid.NewGuid(),
                CustomerAccountId = account.Id,
                MeterId = meter.Id,
                MeterNumber = meter.MeterNumber,
                ConsumptionKwh = consumption,
                BillingMonth = billingMonth,
                BillingMonthLabel = billingMonth.ToString("MMMM yyyy", CultureInfo.InvariantCulture),
                Amount = Cost(consumption, tariff),
                DueDate = monthEnd.AddDays(11),
                Status = BillStatus.Pending
            };

            var opening = readings[0].ReadingKwh;
            var previous = opening;
            foreach (var group in readings.GroupBy(reading => ToLocalDate(reading.RecordedAt, timeZone)))
            {
                var closing = group.Last().ReadingKwh;
                bill.DailyReadings.Add(new BillDailyReading
                {
                    Id = Guid.NewGuid(),
                    ReadingDate = group.Key,
                    ReadingKwh = closing,
                    ConsumptionKwh = closing - previous,
                    Cost = Cost(closing - opening, tariff) - Cost(previous - opening, tariff)
                });
                previous = closing;
            }

            db.Bills.Add(bill);
            AddNotification(account.Id, "bill-generated", "Your monthly bill is ready",
                $"{meter.MeterNumber} · {bill.BillingMonthLabel} · INR {bill.Amount:F2}", now,
                "View bill", $"/user/bills/{bill.Id}");
            if (consumption > threshold) AddThresholdAlert(meter, account, bill, threshold, now);
            generated++;
        }

        if (generated > 0)
        {
            var actorName = await db.Users.Where(user => user.Id == actorId).Select(user => user.DisplayName)
                .SingleOrDefaultAsync(cancellationToken) ?? throw new InvalidOperationException("Billing actor no longer exists.");
            db.AuditLogs.Add(new AuditLog
            {
                Id = Guid.NewGuid(), LogCode = $"LOG-{Guid.NewGuid():N}", Timestamp = now, UserId = actorId,
                UserDisplayName = actorName[..Math.Min(actorName.Length, 150)], Action = "Generated monthly bills",
                Resource = billingMonth.ToString("MMMM yyyy", CultureInfo.InvariantCulture), Status = AuditLogStatus.Success
            });
            await db.SaveChangesAsync(cancellationToken);
        }

        await transaction.CommitAsync(cancellationToken);
        return new(billingMonth, generated, skipped);
    }

    private void AddThresholdAlert(Meter meter, CustomerAccount account, Bill bill, decimal threshold, DateTimeOffset now)
    {
        var title = "High consumption";
        var message = $"{meter.MeterNumber} used {bill.ConsumptionKwh:0.##} kWh in {bill.BillingMonthLabel}, above the {threshold:0.##} kWh threshold.";
        var alert = new ConsumptionAlert
        {
            Id = Guid.NewGuid(), CustomerAccountId = account.Id, ZoneId = meter.ZoneId ?? account.ZoneId,
            MeterNumber = meter.MeterNumber, ConsumptionKwh = bill.ConsumptionKwh!.Value,
            ThresholdKwh = threshold, Period = bill.BillingMonth, CreatedAt = now
        };
        db.ConsumptionAlerts.Add(alert);
        if (alert.ZoneId is Guid zoneId)
        {
            db.Alerts.Add(new Alert
            {
                Id = alert.Id, AlertCode = $"ALT-{alert.Id:N}", ZoneId = zoneId, MeterId = meter.Id,
                Type = title, Message = message, Severity = AlertSeverity.Warning, CreatedAt = now
            });
            db.ZoneAlerts.Add(new ZoneAlert
            {
                Id = alert.Id, ZoneId = zoneId, Title = title, Detail = message, MeterNumber = meter.MeterNumber,
                Location = meter.ServiceAddress, Severity = "Warning", CreatedAt = now
            });
        }
        AddNotification(account.Id, "high-consumption", title, message, now,
            "View high consumption alerts", "/user/consumption-alerts");
    }

    private void AddNotification(Guid accountId, string type, string title, string message,
        DateTimeOffset now, string actionLabel, string actionTo) => db.EndUserNotifications.Add(new EndUserNotification
    {
        Id = Guid.NewGuid(), CustomerAccountId = accountId, Type = type, Title = title, Message = message,
        CreatedAt = now, ActionLabel = actionLabel, ActionTo = actionTo
    });

    private static decimal Cost(decimal consumption, decimal tariff) =>
        decimal.Round(consumption * tariff, 2, MidpointRounding.AwayFromZero);

    private static DateOnly ToLocalDate(DateTimeOffset value, TimeZoneInfo timeZone) =>
        DateOnly.FromDateTime(TimeZoneInfo.ConvertTime(value, timeZone).DateTime);

    private static DateTimeOffset ToUtcStart(DateOnly date, TimeZoneInfo timeZone) =>
        new(TimeZoneInfo.ConvertTimeToUtc(date.ToDateTime(TimeOnly.MinValue), timeZone));
}
