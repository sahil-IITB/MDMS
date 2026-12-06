using MDMS.Application.Features.Billing;

namespace MDMS.Infrastructure.Features.Billing;

public sealed class MockPaymentGateway : IPaymentGateway
{
    public Task<PaymentGatewayResult> ProcessAsync(
        decimal amount,
        string method,
        CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        return Task.FromResult(new PaymentGatewayResult(
            true,
            $"MOCK-{Guid.NewGuid():N}",
            null));
    }
}
