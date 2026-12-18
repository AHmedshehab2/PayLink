namespace PayLink.Infrastructure.Payments;

public sealed record BillerPaymentResult(
    bool IsSuccess,
    string? TransactionReference,
    string? FailureReason);

public interface IBillerPaymentGateway
{
    Task<BillerPaymentResult> PayAsync(
        string accountIdentifier,
        decimal amount,
        CancellationToken cancellationToken);
}

public sealed class SimulatedBillerPaymentGateway : IBillerPaymentGateway
{
    public Task<BillerPaymentResult> PayAsync(
        string accountIdentifier,
        decimal amount,
        CancellationToken cancellationToken)
    {
        // Simulated confirmation. No real external payment is sent.
        var reference = $"SIM-{Guid.NewGuid():N}";

        return Task.FromResult(
            new BillerPaymentResult(true, reference, null));
    }
}