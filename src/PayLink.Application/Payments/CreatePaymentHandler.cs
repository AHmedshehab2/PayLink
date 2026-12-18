using PayLink.Application.Fees;

namespace PayLink.Application.Payments;

public sealed class CreatePaymentHandler
{
    private readonly IPaymentExecutionRepository _repository;
    private readonly IFeeCalculationService _feeService;
    private readonly IPaymentLimitService _limitService;

    public CreatePaymentHandler(
        IPaymentExecutionRepository repository,
        IFeeCalculationService feeService,
        IPaymentLimitService limitService)
    {
        _repository = repository;
        _feeService = feeService;
        _limitService = limitService;
    }

    public async Task<CreatePaymentResult> HandleAsync(
        CreatePaymentCommand command,
        CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(command.IdempotencyKey))
            throw new ArgumentException("Idempotency key is required.");

        if (string.IsNullOrWhiteSpace(command.AccountIdentifier))
            throw new ArgumentException("Account identifier is required.");

        // Return the previous payment instead of charging twice.
        var existing = await _repository.FindByIdempotencyKeyAsync(
            command.IdempotencyKey, cancellationToken);

        if (existing is not null)
            return existing;

        var fee = await _feeService.CalculateAsync(
            command.BillerServiceId,
            command.BillAmount,
            cancellationToken);

        var userId = await _repository.GetCustomerUserIdAsync(
            command.CustomerWalletId, cancellationToken);

        await _limitService.EnsureDailyLimitAsync(
            userId,
            command.BillAmount + fee.FeeAmount,
            cancellationToken);

        return await _repository.ExecuteAsync(
            command,
            fee.FeeAmount,
            fee.PromotionApplied,
            cancellationToken);
    }
}