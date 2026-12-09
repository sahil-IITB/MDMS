using System.ComponentModel.DataAnnotations;

namespace MDMS.Application.Features.Billing;

public sealed record MonthlyBillGenerationResult(
    DateOnly BillingMonth,
    int GeneratedCount,
    int SkippedExistingCount);

public sealed record BillPaymentRequest(
    [Required]
    [StringLength(40)]
    string Method,
    bool SimulateFailure = false);

public sealed record BillPaymentDto(
    Guid Id,
    Guid BillId,
    DateTimeOffset PaymentDate,
    decimal Amount,
    string Method,
    string TransactionId,
    string Status,
    string? FailureReason);

public enum BillPaymentError
{
    None,
    BillNotFound,
    AlreadyPaid,
    InvalidMethod
}

public sealed record BillPaymentResult(BillPaymentDto? Payment, BillPaymentError Error);

public sealed record PaymentGatewayResult(bool Succeeded, string TransactionId, string? FailureReason);

public interface IBillingService
{
    Task<MonthlyBillGenerationResult> GenerateMonthlyBillsAsync(
        DateOnly billingMonth,
        Guid actorId,
        CancellationToken cancellationToken,
        Guid? meterId = null);
}

public interface IBillPaymentService
{
    Task<BillPaymentResult> PayAsync(
        Guid applicationUserId,
        Guid billId,
        string method,
        CancellationToken cancellationToken,
        bool simulateFailure = false);
}

public interface IPaymentGateway
{
    Task<PaymentGatewayResult> ProcessAsync(
        decimal amount,
        string method,
        CancellationToken cancellationToken,
        bool simulateFailure = false);
}
