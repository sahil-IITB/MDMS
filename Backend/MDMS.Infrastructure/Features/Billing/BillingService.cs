using System.Data;
using System.Globalization;
using MDMS.Application.Features.Billing;
using MDMS.Domain.Billing;
using MDMS.Domain.Entities;
using MDMS.Domain.Enums;
using MDMS.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace MDMS.Infrastructure.Features.Billing;

public sealed class BillingService(
    ApplicationDbContext db,
    TimeProvider timeProvider) : IBillingService
{
    public async Task<MonthlyBillGenerationResult> GenerateMonthlyBillsAsync(
        DateOnly billingMonth,
        Guid actorId,
        CancellationToken cancellationToken)
    {
        if (billingMonth.Day != 1)
        {
            throw new ArgumentException("Billing month must be the first day of a month.", nameof(billingMonth));
        }

        await using var transaction =
            await db.Database.BeginTransactionAsync(IsolationLevel.Serializable, cancellationToken);

        // Serialize the existing-bill check with inserts so concurrent runs cannot bill an account twice.
        var existingAccountIds = await db.Bills
            .Where(bill => bill.BillingMonth == billingMonth)
            .Select(bill => bill.CustomerAccountId)
            .ToHashSetAsync(cancellationToken);
        var accounts = await db.CustomerAccounts
            .Where(account => account.IsActive && account.Meters.Any(meter => meter.IsActive))
            .Include(account => account.Meters.Where(meter => meter.IsActive))
            .ToListAsync(cancellationToken);

        var todayUtc = timeProvider.GetUtcNow();
        var generatedCount = 0;
        var skippedCount = 0;
        var monthEnd = billingMonth.AddMonths(1);

        foreach (var account in accounts)
        {
            if (existingAccountIds.Contains(account.Id))
            {
                skippedCount++;
                continue;
            }

            var timeZone = TimeZoneInfo.FindSystemTimeZoneById(account.TimeZoneId);
            var startUtc = ToUtcStart(billingMonth, timeZone);
            var endUtc = ToUtcStart(monthEnd, timeZone);
            var meterIds = account.Meters.Select(meter => meter.Id).ToArray();
            var readings = await db.MeterReadings
                .Where(reading =>
                    meterIds.Contains(reading.MeterId) &&
                    reading.RecordedAt >= startUtc &&
                    reading.RecordedAt < endUtc)
                .OrderBy(reading => reading.RecordedAt)
                .ThenBy(reading => reading.Id)
                .Select(reading => new
                {
                    reading.RecordedAt,
                    reading.ReadingKwh,
                    reading.ConsumptionKwh
                })
                .ToListAsync(cancellationToken);

            if (readings.Count == 0)
            {
                continue;
            }

            var dueDate = monthEnd.AddDays(11);
            var today = ToLocalDate(todayUtc, timeZone);
            var dailyReadings = readings
                .GroupBy(reading => ToLocalDate(reading.RecordedAt, timeZone))
                .OrderBy(group => group.Key)
                .Select(group => new
                {
                    Date = group.Key,
                    Reading = group.Sum(reading => reading.ReadingKwh),
                    Consumption = group.Sum(reading => reading.ConsumptionKwh)
                })
                .ToArray();
            var totalUnits = dailyReadings.Sum(reading => reading.Consumption);
            var charges = TariffCalculator.Calculate(totalUnits, dueDate, today);
            var bill = new Bill
            {
                Id = Guid.NewGuid(),
                CustomerAccountId = account.Id,
                BillingMonth = billingMonth,
                BillingMonthLabel = billingMonth.ToString("MMMM yyyy", CultureInfo.InvariantCulture),
                Amount = charges.Total,
                DueDate = dueDate,
                Status = charges.LateFee > 0 ? BillStatus.Overdue : BillStatus.Pending
            };

            var previousUnits = 0m;
            var previousEnergyCharge = 0m;
            foreach (var dailyReading in dailyReadings)
            {
                var cumulativeUnits = previousUnits + dailyReading.Consumption;
                var cumulativeEnergyCharge = TariffCalculator.CalculateEnergyCharge(cumulativeUnits);
                bill.DailyReadings.Add(new BillDailyReading
                {
                    Id = Guid.NewGuid(),
                    ReadingDate = dailyReading.Date,
                    ReadingKwh = dailyReading.Reading,
                    ConsumptionKwh = dailyReading.Consumption,
                    Cost = cumulativeEnergyCharge - previousEnergyCharge
                });
                previousUnits = cumulativeUnits;
                previousEnergyCharge = cumulativeEnergyCharge;
            }

            bill.DailyReadings.Last().Cost += charges.EnergyCharge - previousEnergyCharge;
            db.Bills.Add(bill);
            db.EndUserNotifications.Add(new EndUserNotification
            {
                Id = Guid.NewGuid(),
                CustomerAccountId = account.Id,
                Type = "bill-generated",
                Title = "Your monthly bill is ready",
                Message = $"{bill.BillingMonthLabel} bill: Rs {bill.Amount:F2}, due {bill.DueDate:dd MMM yyyy}.",
                CreatedAt = todayUtc,
                IsRead = false,
                ActionLabel = "View bill",
                ActionTo = $"/user/bills/{bill.Id}"
            });
            generatedCount++;
        }

        if (generatedCount > 0)
        {
            var actorName = await db.Users
                .Where(user => user.Id == actorId)
                .Select(user => user.DisplayName)
                .SingleOrDefaultAsync(cancellationToken);
            if (actorName is null)
            {
                throw new InvalidOperationException("The authenticated bill-generation actor no longer exists.");
            }

            db.AuditLogs.Add(new AuditLog
            {
                Id = Guid.NewGuid(),
                LogCode = $"LOG-{Guid.NewGuid():N}",
                Timestamp = todayUtc,
                UserId = actorId,
                UserDisplayName = actorName[..Math.Min(actorName.Length, 150)],
                Action = "Generated monthly bills",
                Resource = billingMonth.ToString("MMMM yyyy", CultureInfo.InvariantCulture),
                Status = AuditLogStatus.Success
            });
            await db.SaveChangesAsync(cancellationToken);
        }

        await transaction.CommitAsync(cancellationToken);
        return new MonthlyBillGenerationResult(billingMonth, generatedCount, skippedCount);
    }

    private static DateOnly ToLocalDate(DateTimeOffset value, TimeZoneInfo timeZone) =>
        DateOnly.FromDateTime(TimeZoneInfo.ConvertTime(value, timeZone).DateTime);

    private static DateTimeOffset ToUtcStart(DateOnly date, TimeZoneInfo timeZone)
    {
        var localMidnight = DateTime.SpecifyKind(date.ToDateTime(TimeOnly.MinValue), DateTimeKind.Unspecified);
        return new DateTimeOffset(TimeZoneInfo.ConvertTimeToUtc(localMidnight, timeZone));
    }
}
