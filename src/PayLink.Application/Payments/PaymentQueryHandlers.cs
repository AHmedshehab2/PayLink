using PayLink.Application.Accounts;
using PayLink.Application.Common.Exceptions;
using PayLink.Domain.Enums;

namespace PayLink.Application.Payments;

public sealed class GetPaymentByReferenceHandler : IGetPaymentByReferenceHandler
{
    private readonly IPaymentReadRepository _paymentReadRepository;

    public GetPaymentByReferenceHandler(IPaymentReadRepository paymentReadRepository)
    {
        _paymentReadRepository = paymentReadRepository;
    }

    public async Task<PaymentDetailsDto> HandleAsync(
        GetPaymentByReferenceQuery query,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(query);
        if (string.IsNullOrWhiteSpace(query.Reference))
            throw new ApplicationValidationException("Payment reference is required.");

        var payment = await _paymentReadRepository.GetByReferenceWithHistoryAsync(
            query.Reference.Trim(), cancellationToken)
            ?? throw new ApplicationNotFoundException("Payment was not found.");

        if (query.RequestingUserRole is not (UserRole.Admin or UserRole.Support))
        {
            var ownerUserId = payment.CustomerWallet?.UserId;
            var isCustomerOwner = ownerUserId.HasValue && ownerUserId.Value == query.RequestingUserId;
            var isAgentOwner = payment.AgentId.HasValue && payment.AgentId.Value == query.RequestingUserId;
            if (!isCustomerOwner && !isAgentOwner)
                throw new ApplicationForbiddenException("You are not authorized to view this payment.");
        }

        return new PaymentDetailsDto(
            payment.Id,
            payment.Reference,
            payment.CustomerWalletId,
            payment.AgentId,
            payment.BillerServiceId,
            payment.AccountIdentifier,
            payment.BillAmount,
            payment.ServiceFee,
            payment.TotalAmount,
            payment.AgentCommission,
            payment.Status,
            payment.FailureReason,
            payment.BillerTxRef,
            payment.CreatedAt,
            payment.StateHistory
                .OrderBy(h => h.OccurredAt)
                .Select(h => new PaymentStateHistoryDto(
                    h.FromState?.ToString(),
                    h.ToState.ToString(),
                    h.EventName,
                    h.Reason,
                    h.OccurredAt))
                .ToArray());
    }
}

public sealed class GetCustomerPaymentsHandler : IGetCustomerPaymentsHandler
{
    private const int MaximumPageSize = 100;
    private readonly IPaymentReadRepository _paymentReadRepository;

    public GetCustomerPaymentsHandler(IPaymentReadRepository paymentReadRepository)
    {
        _paymentReadRepository = paymentReadRepository;
    }

    public async Task<IReadOnlyList<PaymentSummaryDto>> HandleAsync(
        GetCustomerPaymentsQuery query,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(query);
        if (query.CustomerUserId == Guid.Empty)
            throw new ApplicationValidationException("Customer user ID is required.");
        if (query.Page < 1)
            throw new ApplicationValidationException("Page must be at least 1.");
        if (query.PageSize is < 1 or > MaximumPageSize)
            throw new ApplicationValidationException($"Page size must be between 1 and {MaximumPageSize}.");

        var skip = (query.Page - 1) * query.PageSize;
        var payments = await _paymentReadRepository.GetByCustomerUserIdAsync(
            query.CustomerUserId, skip, query.PageSize, cancellationToken);

        return payments.Select(p => new PaymentSummaryDto(
            p.Id,
            p.Reference,
            p.BillerServiceId,
            p.AccountIdentifier,
            p.BillAmount,
            p.ServiceFee,
            p.TotalAmount,
            p.Status,
            p.CreatedAt)).ToArray();
    }
}

public sealed class GetDailyTotalsHandler : IGetDailyTotalsHandler
{
    private readonly IPaymentReadRepository _paymentReadRepository;
    private readonly IUserRepository _userRepository;

    public GetDailyTotalsHandler(
        IPaymentReadRepository paymentReadRepository,
        IUserRepository userRepository)
    {
        _paymentReadRepository = paymentReadRepository;
        _userRepository = userRepository;
    }

    public async Task<DailyTotalsReportDto> HandleAsync(
        GetDailyTotalsQuery query,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(query);
        if (query.AdminUserId == Guid.Empty)
            throw new ApplicationValidationException("Admin user ID is required.");

        var actor = await _userRepository.GetByIdAsync(query.AdminUserId, cancellationToken)
            ?? throw new ApplicationNotFoundException("User was not found.");

        if (actor.Status != UserStatus.Active || actor.Role != UserRole.Admin)
            throw new ApplicationForbiddenException("Only an active administrator can view daily totals.");

        return await _paymentReadRepository.GetDailyTotalsAsync(query.Date, cancellationToken);
    }
}
