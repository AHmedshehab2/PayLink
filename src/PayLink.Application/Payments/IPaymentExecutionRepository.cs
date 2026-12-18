namespace PayLink.Application.Payments;

public interface IPaymentExecutionRepository
{
    Task<CreatePaymentResult?> FindByIdempotencyKeyAsync(
        string key, CancellationToken cancellationToken);

    Task<Guid> GetCustomerUserIdAsync(
        Guid walletId, CancellationToken cancellationToken);

    /// <summary>
    /// Persists the payment, wallet ledger, immutable audit records, and pending customer
    /// notifications as one unit. Delivery happens after commit so provider outages cannot
    /// undo or fail a completed payment.
    /// </summary>
    Task<CreatePaymentResult> ExecuteAsync(
        CreatePaymentCommand command,
        decimal serviceFee,
        bool promotionApplied,
        CancellationToken cancellationToken);
}
