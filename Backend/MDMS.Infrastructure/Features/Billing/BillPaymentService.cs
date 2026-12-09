using System.Data;
using MDMS.Application.Features.Billing;
using MDMS.Domain.Billing;
using MDMS.Domain.Entities;
using MDMS.Domain.Enums;
using MDMS.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace MDMS.Infrastructure.Features.Billing;

public sealed class BillPaymentService(
    ApplicationDbContext db,
    IPaymentGateway paymentGateway,
    TimeProvider timeProvider) : IBillPaymentService
{
    private static readonly string[] SupportedMethods = ["UPI", "Card", "Net banking"];

    public async Task<BillPaymentResult> PayAsync(
        Guid applicationUserId,
        Guid billId,
        string method,
        CancellationToken cancellationToken,
        bool simulateFailure = false)
    {
        var normalizedMethod = SupportedMethods.FirstOrDefault(
            supported => string.Equals(supported, method?.Trim(), StringComparison.OrdinalIgnoreCase));
        if (normalizedMethod is null)
        {
            return new BillPaymentResult(null, BillPaymentError.InvalidMethod);
        }

        await using var transaction =
            await db.Database.BeginTransactionAsync(IsolationLevel.Serializable, cancellationToken);
        // Keep the paid-status check and payment record atomic when requests for the same bill overlap.
        var bill = await db.Bills
            .Include(item => item.CustomerAccount)
            .SingleOrDefaultAsync(
                item => item.Id == billId &&
                    item.CustomerAccount.IsActive &&
                    item.CustomerAccount.ApplicationUserId == applicationUserId,
                cancellationToken);
        if (bill is null)
        {
            return new BillPaymentResult(null, BillPaymentError.BillNotFound);
        }

        if (bill.Status == BillStatus.Paid)
        {
            return new BillPaymentResult(null, BillPaymentError.AlreadyPaid);
        }

        var now = timeProvider.GetUtcNow();
        var timeZone = TimeZoneInfo.FindSystemTimeZoneById(bill.CustomerAccount.TimeZoneId);
        var today = DateOnly.FromDateTime(TimeZoneInfo.ConvertTime(now, timeZone).DateTime);
        if (bill.Status == BillStatus.Pending && today > bill.DueDate)
        {
            if (bill.MeterId is null) bill.Amount += TariffCalculator.LateFee;
            bill.Status = BillStatus.Overdue;
        }

        var gatewayResult = await paymentGateway.ProcessAsync(
            bill.Amount,
            normalizedMethod,
            cancellationToken,
            simulateFailure);
        var payment = new Payment
        {
            Id = Guid.NewGuid(),
            BillId = bill.Id,
            PaymentDate = now,
            Amount = bill.Amount,
            Method = normalizedMethod,
            TransactionId = gatewayResult.TransactionId,
            Status = gatewayResult.Succeeded ? PaymentStatus.Successful : PaymentStatus.Failed
        };
        db.Payments.Add(payment);

        if (gatewayResult.Succeeded)
        {
            bill.Status = BillStatus.Paid;
            db.EndUserNotifications.Add(new EndUserNotification
            {
                Id = Guid.NewGuid(),
                CustomerAccountId = bill.CustomerAccountId,
                Type = "payment-confirmation",
                Title = "Payment received",
                Message = $"Payment of Rs {payment.Amount:F2} received for {bill.BillingMonthLabel}.",
                CreatedAt = now,
                IsRead = false,
                ActionLabel = "View bill",
                ActionTo = $"/user/bills/{bill.Id}"
            });
        }

        var actor = await db.Users
            .Where(user => user.Id == applicationUserId)
            .Select(user => new { user.DisplayName })
            .SingleOrDefaultAsync(cancellationToken);
        if (actor is null)
        {
            throw new InvalidOperationException("The authenticated payment actor no longer exists.");
        }

        db.AuditLogs.Add(new AuditLog
        {
            Id = Guid.NewGuid(),
            LogCode = $"LOG-{Guid.NewGuid():N}",
            Timestamp = now,
            UserId = applicationUserId,
            UserDisplayName = actor.DisplayName[..Math.Min(actor.DisplayName.Length, 150)],
            Action = gatewayResult.Succeeded ? "Paid bill" : "Bill payment failed",
            Resource = $"{bill.BillingMonthLabel} ({payment.TransactionId})",
            Status = gatewayResult.Succeeded ? AuditLogStatus.Success : AuditLogStatus.Failed
        });

        await db.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);

        return new BillPaymentResult(
            new BillPaymentDto(
                payment.Id,
                payment.BillId,
                payment.PaymentDate,
                payment.Amount,
                payment.Method,
                payment.TransactionId,
                payment.Status.ToString(),
                gatewayResult.FailureReason),
            BillPaymentError.None);
    }
}
