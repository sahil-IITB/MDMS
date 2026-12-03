using System.Globalization;
using MDMS.Domain.Entities;
using MDMS.Domain.Enums;
using MDMS.Infrastructure.Identity;
using MDMS.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace MDMS.API.Identity;

internal static class DevelopmentEndUserSeeder
{
    public static async Task SeedAsync(ApplicationDbContext dbContext, ApplicationUser user)
    {
        var now = DateTimeOffset.UtcNow;
        var timeZone = TimeZoneInfo.FindSystemTimeZoneById("Asia/Kolkata");
        var today = DateOnly.FromDateTime(TimeZoneInfo.ConvertTime(now, timeZone).DateTime);
        var meterNumber = $"MNG-{user.Id.ToString("N")[..8].ToUpperInvariant()}";
        var account = await dbContext.CustomerAccounts
            .Include(item => item.Meters)
            .SingleOrDefaultAsync(item => item.ApplicationUserId == user.Id);
        Meter meter;

        if (account is null)
        {
            account = new CustomerAccount
            {
                Id = Guid.NewGuid(),
                ApplicationUserId = user.Id,
                ZoneName = "Mangalore",
                TimeZoneId = timeZone.Id
            };
            meter = new Meter
            {
                Id = Guid.NewGuid(),
                CustomerAccountId = account.Id,
                MeterNumber = meterNumber
            };
            account.Meters.Add(meter);
            dbContext.CustomerAccounts.Add(account);
        }
        else
        {
            var existingMeter = account.Meters.SingleOrDefault(item => item.MeterNumber == meterNumber);
            if (existingMeter is null)
            {
                return;
            }

            meter = existingMeter;
        }

        var existingReadingTimes = await dbContext.MeterReadings
            .Where(item => item.MeterId == meter.Id)
            .Select(item => item.RecordedAt)
            .ToHashSetAsync();
        var existingBills = await dbContext.Bills
            .Where(item => item.CustomerAccountId == account.Id)
            .Include(item => item.DailyReadings)
            .Include(item => item.Payments)
            .ToListAsync();
        var billsByMonth = existingBills.ToDictionary(item => item.BillingMonth);
        var currentMonth = new DateOnly(today.Year, today.Month, 1);
        var meterReading = 6200m;

        for (var monthOffset = 23; monthOffset >= 0; monthOffset--)
        {
            var billingMonth = currentMonth.AddMonths(-monthOffset);
            var daysInMonth = DateTime.DaysInMonth(billingMonth.Year, billingMonth.Month);
            var daysToSeed = monthOffset == 0 ? Math.Min(today.Day, daysInMonth) : daysInMonth;
            var hasBill = monthOffset < 12;
            var billStatus = GetBillStatus(monthOffset);
            var bill = hasBill && billsByMonth.TryGetValue(billingMonth, out var savedBill)
                ? savedBill
                : hasBill
                    ? CreateBill(account.Id, billingMonth, billStatus)
                    : null;
            var billAmount = 0m;

            for (var day = 1; day <= daysToSeed; day++)
            {
                var consumption = GetDailyConsumption(day, monthOffset);
                meterReading += consumption;
                var readingDate = billingMonth.AddDays(day - 1);
                var localRecordedAt = readingDate.ToDateTime(new TimeOnly(8, 0), DateTimeKind.Unspecified);
                var recordedAt = new DateTimeOffset(TimeZoneInfo.ConvertTimeToUtc(localRecordedAt, timeZone));

                if (existingReadingTimes.Add(recordedAt))
                {
                    var newReading = new MeterReading
                    {
                        Id = Guid.NewGuid(),
                        MeterId = meter.Id,
                        RecordedAt = recordedAt,
                        ReadingKwh = meterReading,
                        ConsumptionKwh = consumption,
                        Notes = "Daily smart meter reading"
                    };
                    meter.Readings.Add(newReading);
                    dbContext.MeterReadings.Add(newReading);
                }

                var cost = decimal.Round(consumption * 7.5m, 2);
                billAmount += cost;
                if (bill is not null && !billsByMonth.ContainsKey(billingMonth))
                {
                    var dailyReading = new BillDailyReading
                    {
                        Id = Guid.NewGuid(),
                        BillId = bill.Id,
                        ReadingDate = readingDate,
                        ReadingKwh = meterReading,
                        ConsumptionKwh = consumption,
                        Cost = cost
                    };
                    bill.DailyReadings.Add(dailyReading);
                    dbContext.BillDailyReadings.Add(dailyReading);
                }
            }

            if (bill is null)
            {
                continue;
            }

            if (!billsByMonth.ContainsKey(billingMonth))
            {
                bill.Amount = billAmount;
                account.Bills.Add(bill);
                dbContext.Bills.Add(bill);
                billsByMonth.Add(billingMonth, bill);
            }

            if (bill.Status == BillStatus.Paid && bill.Payments.Count == 0)
            {
                var payment = new Payment
                {
                    Id = Guid.NewGuid(),
                    BillId = bill.Id,
                    PaymentDate = ToUtcAtLocalNoon(bill.DueDate, timeZone),
                    Amount = bill.Amount,
                    Method = "UPI",
                    TransactionId = $"DEV-{user.Id:N}-{bill.Id:N}",
                    Status = PaymentStatus.Successful
                };
                bill.Payments.Add(payment);
                dbContext.Payments.Add(payment);
            }
        }

        var hasDemoNotifications = await dbContext.EndUserNotifications
            .AnyAsync(item =>
                item.CustomerAccountId == account.Id &&
                item.Title == "Your monthly bill is ready");
        if (!hasDemoNotifications)
        {
            AddNotifications(dbContext, account, now);
        }

        await dbContext.SaveChangesAsync();
    }

    private static Bill CreateBill(Guid accountId, DateOnly billingMonth, BillStatus status)
    {
        var bill = new Bill
        {
            Id = Guid.NewGuid(),
            CustomerAccountId = accountId,
            BillingMonth = billingMonth,
            BillingMonthLabel = billingMonth.ToString("MMMM yyyy", CultureInfo.InvariantCulture),
            DueDate = billingMonth.AddMonths(1).AddDays(9),
            Status = status
        };
        return bill;
    }

    private static BillStatus GetBillStatus(int monthOffset)
    {
        if (monthOffset == 0)
        {
            return BillStatus.Pending;
        }

        return monthOffset == 1 || monthOffset % 4 == 0
            ? BillStatus.Overdue
            : BillStatus.Paid;
    }

    private static decimal GetDailyConsumption(int day, int monthOffset) =>
        7m + ((day * 17 + monthOffset * 11) % 170) / 10m;

    private static DateTimeOffset ToUtcAtLocalNoon(DateOnly date, TimeZoneInfo timeZone)
    {
        var localNoon = date.ToDateTime(new TimeOnly(12, 0), DateTimeKind.Unspecified);
        return new DateTimeOffset(TimeZoneInfo.ConvertTimeToUtc(localNoon, timeZone));
    }

    private static void AddNotifications(
        ApplicationDbContext dbContext,
        CustomerAccount account,
        DateTimeOffset now)
    {
        var examples = new (string Type, string Title, string Message, string ActionLabel)[]
        {
            ("bill-generated", "Your monthly bill is ready", "View the latest bill details.", "View bill"),
            ("payment-due", "Payment reminder", "A bill is awaiting payment.", "Review bills"),
            ("payment-received", "Payment received", "Your recent payment has been recorded.", "View bills"),
            ("high-consumption", "Usage update", "Your electricity usage is higher than usual.", "View meter data"),
            ("maintenance", "Service update", "Scheduled maintenance information is available.", "View alerts")
        };

        for (var index = 0; index < 12; index++)
        {
            var example = examples[index % examples.Length];
            var notification = new EndUserNotification
            {
                Id = Guid.NewGuid(),
                CustomerAccountId = account.Id,
                Type = example.Type,
                Title = example.Title,
                Message = example.Message,
                CreatedAt = now.AddDays(-index * 2),
                IsRead = index % 3 == 0,
                ActionLabel = example.ActionLabel,
                ActionTo = example.Type == "high-consumption" ? "/user/meter-data" : "/user/bills"
            };
            account.Notifications.Add(notification);
            dbContext.EndUserNotifications.Add(notification);
        }
    }
}
