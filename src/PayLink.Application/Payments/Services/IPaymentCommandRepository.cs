using PayLink.Domain.Entities;

namespace PayLink.Application.Payments;

public interface IPaymentCommandRepository
{
    Task<Payment?> FindByCustomerAndIdempotencyKeyAsync(
        Guid customerId,
        string idempotencyKey,
        CancellationToken cancellationToken = default);

    Task<PaymentInitiationContext?> GetInitiationContextAsync(
        Guid customerId,
        Guid? agentId,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Atomically creates the payment and persists wallet changes. Implementations must enforce
    /// idempotency under concurrent requests: return the already-created payment on a duplicate
    /// key for the same customer and never persist the losing request's wallet mutation. If the
    /// globally unique key belongs to a different customer, implementations must throw
    /// ApplicationConflictException instead of returning another customer's payment. The wallet
    /// version must be checked so concurrent writes cannot overspend; on a version conflict, roll
    /// back the whole transaction and signal a conflict so the caller can retry against fresh limits.
    /// </summary>
    Task<Payment> CreatePaymentAndWalletChangesAsync(
        Payment payment,
        Wallet wallet,
        CancellationToken cancellationToken = default);
}

public sealed record PaymentInitiationContext(
    User Customer,
    Wallet Wallet,
    User? Agent,
    decimal CustomerPaymentTotalSinceUtcMidnight);
