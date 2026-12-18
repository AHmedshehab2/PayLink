using PayLink.Application.Wallets;

namespace PayLink.Infrastructure.Wallets;

public sealed class SimulatedCardProcessor : ISimulatedCardProcessor
{
    public Task<SimulatedCardChargeResult> ChargeAsync(
        Guid customerId,
        decimal amount,
        CancellationToken cancellationToken = default)
    {
        if (amount <= 0)
            return Task.FromResult(new SimulatedCardChargeResult(false, null));

        var externalRef = $"CARD-{Guid.NewGuid():N}";
        return Task.FromResult(new SimulatedCardChargeResult(true, externalRef));
    }
}
