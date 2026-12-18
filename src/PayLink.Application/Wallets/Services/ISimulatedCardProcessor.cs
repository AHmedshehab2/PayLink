namespace PayLink.Application.Wallets;

public sealed record SimulatedCardChargeResult(bool Approved, string? ExternalReference);

public interface ISimulatedCardProcessor
{
    Task<SimulatedCardChargeResult> ChargeAsync(
        Guid customerId,
        decimal amount,
        CancellationToken cancellationToken = default);
}
