using PayLink.Domain.Payments;

namespace PayLink.Application.Payments;

/// <summary>
/// Atomically returns the existing payment for a customer/key pair or stores the
/// proposed payment. The durable implementation must enforce a unique constraint
/// on (CustomerId, IdempotencyKey).
/// </summary>
public interface IPaymentIdempotencyStore
{
    Task<StoredPayment> GetOrCreateAsync(Payment proposedPayment, CancellationToken cancellationToken = default);
}
