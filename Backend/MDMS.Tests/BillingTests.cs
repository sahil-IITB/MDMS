using MDMS.Application.Features.Billing;
using MDMS.Domain.Billing;
using MDMS.Domain.Entities;
using MDMS.Domain.Enums;
using MDMS.Infrastructure.Features.Billing;
using MDMS.Infrastructure.Identity;
using MDMS.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.EntityFrameworkCore.Diagnostics;
using Xunit;

namespace MDMS.Tests;

public sealed class BillingTests
{
    [Fact]
    public void TariffCalculatorAppliesProgressiveTiersTaxAndLateFee()
    {
        var dueDate = new DateOnly(2026, 1, 12);

        var bill = TariffCalculator.Calculate(256m, dueDate, dueDate.AddDays(1));

        Assert.Equal(1166m, bill.EnergyCharge);
        Assert.Equal(50m, bill.FixedCharge);
        Assert.Equal(60.80m, bill.Tax);
        Assert.Equal(25m, bill.LateFee);
        Assert.Equal(1301.80m, bill.Total);
    }

    [Fact]
    public void TariffCalculatorDoesNotChargeLateFeeOnTheDueDate()
    {
        var dueDate = new DateOnly(2026, 1, 12);

        var bill = TariffCalculator.Calculate(100m, dueDate, dueDate);

        Assert.Equal(0m, bill.LateFee);
        Assert.Equal(420m, bill.Total);
    }

    [Theory]
    [InlineData(0, 0)]
    [InlineData(100, 350)]
    [InlineData(200, 830)]
    [InlineData(256, 1166)]
    public void TariffCalculatorUsesTheConfiguredUsageTiers(decimal units, decimal expectedCharge)
    {
        Assert.Equal(expectedCharge, TariffCalculator.CalculateEnergyCharge(units));
    }

    [Theory]
    [InlineData(200, true)]
    [InlineData(256, false)]
    [InlineData(300, false)]
    public async Task MonthlyBillGenerationUsesFixedTariffAndAlertsOnlyAboveThreshold(int threshold, bool expectedAlert)
    {
        await using var db = CreateDbContext();
        var actor = CreateUser("enterprise@example.test", "Enterprise Admin");
        var customer = CreateUser("customer@example.test", "Customer");
        var account = new CustomerAccount
        {
            Id = Guid.NewGuid(),
            ApplicationUserId = customer.Id,
            TimeZoneId = "UTC"
        };
        var meter = new Meter
        {
            Id = Guid.NewGuid(),
            CustomerAccountId = account.Id,
            MeterNumber = "MTR-1"
        };
        meter.Readings.Add(new MeterReading
        {
            Id = Guid.NewGuid(),
            MeterId = meter.Id,
            RecordedAt = new DateTimeOffset(2025, 12, 10, 8, 0, 0, TimeSpan.Zero),
            ReadingKwh = 1256m,
            ConsumptionKwh = 256m
        });
        meter.Readings.Add(new MeterReading
        {
            Id = Guid.NewGuid(), MeterId = meter.Id,
            RecordedAt = new DateTimeOffset(2025, 12, 1, 8, 0, 0, TimeSpan.Zero),
            ReadingKwh = 1000m
        });
        account.Meters.Add(meter);
        db.Users.AddRange(actor, customer);
        db.CustomerAccounts.Add(account);
        await db.SaveChangesAsync();

        var configuration = new ConfigurationBuilder().AddInMemoryCollection(new Dictionary<string, string?>
        {
            ["Billing:FixedTariffPerKwh"] = "5",
            ["Billing:HighConsumptionThresholdKwh"] = threshold.ToString(System.Globalization.CultureInfo.InvariantCulture)
        }).Build();
        var service = new BillingService(db, new FixedTimeProvider(
            new DateTimeOffset(2026, 1, 20, 12, 0, 0, TimeSpan.Zero)), configuration);
        var month = new DateOnly(2025, 12, 1);
        var firstRun = await service.GenerateMonthlyBillsAsync(month, actor.Id, CancellationToken.None);
        var secondRun = await service.GenerateMonthlyBillsAsync(month, actor.Id, CancellationToken.None);
        var bill = await db.Bills.Include(item => item.DailyReadings).SingleAsync();

        Assert.Equal(new MonthlyBillGenerationResult(month, 1, 0), firstRun);
        Assert.Equal(new MonthlyBillGenerationResult(month, 0, 1), secondRun);
        Assert.Equal(1280m, bill.Amount);
        Assert.Equal(256m, bill.ConsumptionKwh);
        var alerts = await db.ConsumptionAlerts.ToListAsync();
        if (expectedAlert)
        {
            Assert.Equal((decimal)threshold, Assert.Single(alerts).ThresholdKwh);
        }
        else
        {
            Assert.Empty(alerts);
        }
        Assert.Equal(new DateOnly(2026, 1, 12), bill.DueDate);
        Assert.Equal(BillStatus.Pending, bill.Status);
        Assert.Equal(1280m, bill.DailyReadings.Sum(reading => reading.Cost));
        Assert.Equal(expectedAlert ? 2 : 1, await db.EndUserNotifications.CountAsync());
        Assert.Single(await db.AuditLogs.ToListAsync());
    }

    [Fact]
    public async Task FailedPaymentCanBeRetriedButSuccessfulPaymentCannotBeRepeated()
    {
        await using var db = CreateDbContext();
        var customer = CreateUser("customer@example.test", "Customer");
        var account = new CustomerAccount
        {
            Id = Guid.NewGuid(),
            ApplicationUserId = customer.Id,
            TimeZoneId = "UTC"
        };
        var bill = new Bill
        {
            Id = Guid.NewGuid(),
            CustomerAccountId = account.Id,
            BillingMonth = new DateOnly(2026, 1, 1),
            BillingMonthLabel = "January 2026",
            Amount = 100m,
            DueDate = new DateOnly(2026, 2, 12),
            Status = BillStatus.Pending
        };
        account.Bills.Add(bill);
        db.Users.Add(customer);
        db.CustomerAccounts.Add(account);
        await db.SaveChangesAsync();

        var gateway = new QueuedPaymentGateway(
            new PaymentGatewayResult(false, "FAILED-1", "Payment was declined."),
            new PaymentGatewayResult(true, "SUCCESS-1", null));
        var service = new BillPaymentService(
            db,
            gateway,
            new FixedTimeProvider(new DateTimeOffset(2026, 2, 1, 12, 0, 0, TimeSpan.Zero)));

        var failedAttempt = await service.PayAsync(customer.Id, bill.Id, "UPI", CancellationToken.None);
        var successfulAttempt = await service.PayAsync(customer.Id, bill.Id, "UPI", CancellationToken.None);
        var repeatedAttempt = await service.PayAsync(customer.Id, bill.Id, "UPI", CancellationToken.None);

        Assert.Equal(BillPaymentError.None, failedAttempt.Error);
        Assert.Equal("Failed", failedAttempt.Payment?.Status);
        Assert.Equal("Payment was declined.", failedAttempt.Payment?.FailureReason);
        Assert.Equal(BillPaymentError.None, successfulAttempt.Error);
        Assert.Equal("Successful", successfulAttempt.Payment?.Status);
        Assert.Equal(BillPaymentError.AlreadyPaid, repeatedAttempt.Error);
        Assert.Equal(BillStatus.Paid, bill.Status);
        Assert.Equal(2, await db.Payments.CountAsync());
        Assert.Single(await db.EndUserNotifications.ToListAsync());
    }

    [Fact]
    public async Task ConfiguredMockGatewaySupportsBothOutcomes()
    {
        var gateway = new MockPaymentGateway();
        var success = await gateway.ProcessAsync(100m, "UPI", CancellationToken.None);
        var failure = await gateway.ProcessAsync(100m, "UPI", CancellationToken.None, simulateFailure: true);
        Assert.True(success.Succeeded);
        Assert.False(failure.Succeeded);
        Assert.NotEqual(success.TransactionId, failure.TransactionId);
        Assert.NotNull(failure.FailureReason);
    }

    [Fact]
    public async Task PaymentAfterDueDateAddsTheLateFeeBeforeProcessing()
    {
        await using var db = CreateDbContext();
        var customer = CreateUser("customer@example.test", "Customer");
        var account = new CustomerAccount
        {
            Id = Guid.NewGuid(),
            ApplicationUserId = customer.Id,
            TimeZoneId = "UTC"
        };
        var bill = new Bill
        {
            Id = Guid.NewGuid(),
            CustomerAccountId = account.Id,
            BillingMonth = new DateOnly(2026, 1, 1),
            BillingMonthLabel = "January 2026",
            Amount = 100m,
            DueDate = new DateOnly(2026, 2, 12),
            Status = BillStatus.Pending
        };
        account.Bills.Add(bill);
        db.Users.Add(customer);
        db.CustomerAccounts.Add(account);
        await db.SaveChangesAsync();

        var service = new BillPaymentService(
            db,
            new QueuedPaymentGateway(new PaymentGatewayResult(true, "SUCCESS-LATE", null)),
            new FixedTimeProvider(new DateTimeOffset(2026, 2, 13, 12, 0, 0, TimeSpan.Zero)));

        var result = await service.PayAsync(customer.Id, bill.Id, "Card", CancellationToken.None);

        Assert.Equal(BillPaymentError.None, result.Error);
        Assert.Equal(125m, result.Payment?.Amount);
        Assert.Equal(125m, bill.Amount);
        Assert.Equal(BillStatus.Paid, bill.Status);
    }

    private static ApplicationDbContext CreateDbContext()
    {
        var options = new DbContextOptionsBuilder<ApplicationDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .ConfigureWarnings(warnings => warnings.Ignore(InMemoryEventId.TransactionIgnoredWarning))
            .Options;
        return new ApplicationDbContext(options);
    }

    private static ApplicationUser CreateUser(string email, string displayName) =>
        new()
        {
            Id = Guid.NewGuid(),
            UserName = email,
            Email = email,
            DisplayName = displayName,
            IsActive = true
        };

    private sealed class FixedTimeProvider(DateTimeOffset utcNow) : TimeProvider
    {
        public override DateTimeOffset GetUtcNow() => utcNow;
    }

    private sealed class QueuedPaymentGateway(params PaymentGatewayResult[] results) : IPaymentGateway
    {
        private readonly Queue<PaymentGatewayResult> _results = new(results);

        public Task<PaymentGatewayResult> ProcessAsync(
            decimal amount,
            string method,
            CancellationToken cancellationToken,
            bool simulateFailure = false) =>
            Task.FromResult(_results.Dequeue());
    }
}
