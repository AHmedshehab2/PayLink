using PayLink.Application.Wallets;

namespace PayLink.Infrastructure.Wallets;

/// <summary>
/// Development/test card processor. It approves positive charges
/// and generates a synthetic reference.
/// </summary>
public sealed class SimulatedCardProcessor : ISimulatedCardProcessor
{
    public Task<SimulatedCardChargeResult> ChargeAsync(
        Guid customerId,
        decimal amount,
        CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();

        if (customerId == Guid.Empty)
            throw new ArgumentException(
                "Customer ID is required.",
                nameof(customerId));

        if (amount <= 0)
            throw new ArgumentOutOfRangeException(
                nameof(amount),
                "Charge amount must be positive.");

        var externalRef = $"CARD-SIM-{Guid.NewGuid():N}";

        return Task.FromResult(
            new SimulatedCardChargeResult(true, externalRef));
    }
}