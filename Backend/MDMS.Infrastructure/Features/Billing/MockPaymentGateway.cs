using MDMS.Application.Features.Billing;

namespace MDMS.Infrastructure.Features.Billing;

public sealed class MockPaymentGateway : IPaymentGateway
{
    public Task<PaymentGatewayResult> ProcessAsync(
        decimal amount,
        string method,
        CancellationToken cancellationToken,
        bool simulateFailure = false)
    {
        cancellationToken.ThrowIfCancellationRequested();
        return Task.FromResult(new PaymentGatewayResult(
            !simulateFailure,
            $"MOCK-{Guid.NewGuid():N}",
            simulateFailure ? "The mock gateway declined this payment." : null));
    }
}
