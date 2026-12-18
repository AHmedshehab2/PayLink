using PayLink.Application.Fees;

namespace PayLink.Application.Payments;

public sealed class CreatePaymentHandler
{
    private readonly IPaymentExecutionRepository _repository;
    private readonly IFeeCalculationService _feeService;
    private readonly IPaymentLimitService _limitService;
    private readonly IPaymentRiskChecker _riskChecker;

    public CreatePaymentHandler(
        IPaymentExecutionRepository repository,
        IFeeCalculationService feeService,
        IPaymentLimitService limitService,
        IPaymentRiskChecker riskChecker)
    {
        _repository = repository;
        _feeService = feeService;
        _limitService = limitService;
        _riskChecker = riskChecker;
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

        var riskRejection = await _riskChecker.GetRejectionReasonAsync(
            userId, cancellationToken);
        if (!string.IsNullOrWhiteSpace(riskRejection))
            throw new PayLink.Domain.Exceptions.DomainException(riskRejection);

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
