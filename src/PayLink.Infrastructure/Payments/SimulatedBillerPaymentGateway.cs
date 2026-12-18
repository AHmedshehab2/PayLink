namespace PayLink.Infrastructure.Payments;

public enum BillerPaymentOutcome
{
    Succeeded,
    Failed,
    Unknown
}

public sealed record BillerPaymentResult(
    BillerPaymentOutcome Outcome,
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
        cancellationToken.ThrowIfCancellationRequested();

        var reference = $"SIM-{Guid.NewGuid():N}";

        return Task.FromResult(
            new BillerPaymentResult(
                BillerPaymentOutcome.Succeeded,
                reference,
                null));
    }
}