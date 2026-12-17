namespace PayLink.Application.Payments;

public interface IPaymentExecutionRepository
{
    Task<CreatePaymentResult?> FindByIdempotencyKeyAsync(
        string key, CancellationToken cancellationToken);

    Task<Guid> GetCustomerUserIdAsync(
        Guid walletId, CancellationToken cancellationToken);

    Task<CreatePaymentResult> ExecuteAsync(
        CreatePaymentCommand command,
        decimal serviceFee,
        bool promotionApplied,
        CancellationToken cancellationToken);
}