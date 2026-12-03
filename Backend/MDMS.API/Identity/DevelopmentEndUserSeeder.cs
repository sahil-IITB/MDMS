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
        var alreadySeeded = await dbContext.CustomerAccounts
            .AnyAsync(account => account.ApplicationUserId == user.Id);
        if (alreadySeeded)
        {
            return;
        }

        var now = DateTimeOffset.UtcNow;
        var timeZone = TimeZoneInfo.FindSystemTimeZoneById("Asia/Kolkata");
        var today = DateOnly.FromDateTime(TimeZoneInfo.ConvertTime(now, timeZone).DateTime);
        var account = new CustomerAccount
        {
            Id = Guid.NewGuid(),
            ApplicationUserId = user.Id,
            ZoneName = "Mangalore",
            TimeZoneId = timeZone.Id
        };
        var meter = new Meter
        {
            Id = Guid.NewGuid(),
            CustomerAccountId = account.Id,
            MeterNumber = $"MNG-{user.Id.ToString("N")[..8].ToUpperInvariant()}"
        };

        var meterReading = 6200m;
        for (var daysAgo = 13; daysAgo >= 0; daysAgo--)
        {
            var localRecordedAt = today.AddDays(-daysAgo).ToDateTime(
                new TimeOnly(8, 0),
                DateTimeKind.Unspecified);
            var consumption = 7m + (daysAgo % 5) * 0.75m;
            meterReading += consumption;
            meter.Readings.Add(new MeterReading
            {
                Id = Guid.NewGuid(),
                MeterId = meter.Id,
                RecordedAt = new DateTimeOffset(TimeZoneInfo.ConvertTimeToUtc(localRecordedAt, timeZone)),
                ReadingKwh = meterReading,
                ConsumptionKwh = consumption,
                Notes = "Development smart meter reading"
            });
        }

        account.Meters.Add(meter);
        account.Bills.Add(CreateBill(account.Id, today, BillStatus.Pending, today));
        var previousMonth = new DateOnly(today.Year, today.Month, 1).AddMonths(-1);
        var paidBill = CreateBill(account.Id, previousMonth, BillStatus.Paid, today);
        account.Bills.Add(paidBill);
        account.Notifications.Add(new EndUserNotification
        {
            Id = Guid.NewGuid(),
            CustomerAccountId = account.Id,
            Type = "payment-due",
            Title = "Payment reminder",
            Message = "Your current monthly bill is ready for payment.",
            CreatedAt = now,
            IsRead = false,
            ActionLabel = "Review bills",
            ActionTo = "/user/bills"
        });
        account.Notifications.Add(new EndUserNotification
        {
            Id = Guid.NewGuid(),
            CustomerAccountId = account.Id,
            Type = "payment-received",
            Title = "Payment received",
            Message = "Your previous monthly bill has been paid.",
            CreatedAt = now.AddDays(-5),
            IsRead = true,
            ActionLabel = "View bills",
            ActionTo = "/user/bills"
        });
        paidBill.Payments.Add(new Payment
        {
            Id = Guid.NewGuid(),
            BillId = paidBill.Id,
            PaymentDate = now.AddDays(-5),
            Amount = paidBill.Amount,
            Method = "UPI",
            TransactionId = $"DEV-{user.Id:N}",
            Status = PaymentStatus.Successful
        });

        dbContext.CustomerAccounts.Add(account);
        await dbContext.SaveChangesAsync();
    }

    private static Bill CreateBill(
        Guid accountId,
        DateOnly billingMonth,
        BillStatus status,
        DateOnly today)
    {
        var firstOfMonth = new DateOnly(billingMonth.Year, billingMonth.Month, 1);
        var lastDay = status == BillStatus.Pending
            ? Math.Min(today.Day, DateTime.DaysInMonth(firstOfMonth.Year, firstOfMonth.Month))
            : DateTime.DaysInMonth(firstOfMonth.Year, firstOfMonth.Month);
        var bill = new Bill
        {
            Id = Guid.NewGuid(),
            CustomerAccountId = accountId,
            BillingMonth = firstOfMonth,
            BillingMonthLabel = firstOfMonth.ToString("MMMM yyyy", CultureInfo.InvariantCulture),
            DueDate = firstOfMonth.AddMonths(1).AddDays(9),
            Status = status
        };

        var reading = 6200m;
        var totalCost = 0m;
        for (var day = 1; day <= lastDay; day++)
        {
            var consumption = 7m + (day % 5) * 0.75m;
            reading += consumption;
            var cost = decimal.Round(consumption * 7.5m, 2);
            totalCost += cost;
            bill.DailyReadings.Add(new BillDailyReading
            {
                Id = Guid.NewGuid(),
                BillId = bill.Id,
                ReadingDate = firstOfMonth.AddDays(day - 1),
                ReadingKwh = reading,
                ConsumptionKwh = consumption,
                Cost = cost
            });
        }

        bill.Amount = totalCost;
        return bill;
    }
}
