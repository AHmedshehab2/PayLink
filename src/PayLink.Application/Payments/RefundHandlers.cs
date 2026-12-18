using PayLink.Application.Accounts;
using PayLink.Application.Common.Exceptions;
using PayLink.Domain.Entities;
using PayLink.Domain.Enums;

namespace PayLink.Application.Payments;

public sealed class RequestRefundHandler : IRequestRefundHandler
{
    private readonly IPaymentReadRepository _paymentReadRepository;
    private readonly IRefundRequestRepository _refundRequestRepository;

    public RequestRefundHandler(
        IPaymentReadRepository paymentReadRepository,
        IRefundRequestRepository refundRequestRepository)
    {
        _paymentReadRepository = paymentReadRepository;
        _refundRequestRepository = refundRequestRepository;
    }

    public async Task<RefundRequestDto> HandleAsync(
        RequestRefundCommand command,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(command);
        if (command.PaymentId == Guid.Empty || command.RequestedByUserId == Guid.Empty)
            throw new ApplicationValidationException("Payment ID and user ID are required.");
        if (string.IsNullOrWhiteSpace(command.Reason))
            throw new ApplicationValidationException("Refund reason is required.");

        var payment = await _paymentReadRepository.GetByIdWithWalletAsync(command.PaymentId, cancellationToken)
            ?? throw new ApplicationNotFoundException("Payment was not found.");

        if (payment.CustomerWallet?.UserId != command.RequestedByUserId)
            throw new ApplicationForbiddenException("You can only request a refund for your own payment.");

        if (payment.Status != PaymentStatus.Completed)
            throw new ApplicationConflictException("Only completed payments can be submitted for refund approval.");

        if (await _refundRequestRepository.ExistsForPaymentAsync(payment.Id, cancellationToken))
            throw new ApplicationConflictException("A refund request already exists for this payment.");

        var request = new RefundRequest(
            Guid.NewGuid(),
            payment.Id,
            command.RequestedByUserId,
            command.Reason);

        await _refundRequestRepository.AddAsync(request, cancellationToken);

        return Map(request);
    }

    internal static RefundRequestDto Map(RefundRequest request) => new(
        request.Id,
        request.PaymentId,
        request.RequestedBy,
        request.ApprovedBy,
        request.Reason,
        request.Status,
        request.CreatedAt,
        request.DecidedAt);
}

public sealed class DecideRefundHandler : IDecideRefundHandler
{
    private readonly IRefundRequestRepository _refundRequestRepository;
    private readonly IPaymentReadRepository _paymentReadRepository;
    private readonly IUserRepository _userRepository;

    public DecideRefundHandler(
        IRefundRequestRepository refundRequestRepository,
        IPaymentReadRepository paymentReadRepository,
        IUserRepository userRepository)
    {
        _refundRequestRepository = refundRequestRepository;
        _paymentReadRepository = paymentReadRepository;
        _userRepository = userRepository;
    }

    public async Task<RefundRequestDto> HandleAsync(
        DecideRefundCommand command,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(command);
        if (command.RefundRequestId == Guid.Empty || command.SupportUserId == Guid.Empty)
            throw new ApplicationValidationException("Refund request ID and support user ID are required.");

        var actor = await _userRepository.GetByIdAsync(command.SupportUserId, cancellationToken)
            ?? throw new ApplicationNotFoundException("Support user was not found.");

        if (actor.Status != UserStatus.Active ||
            actor.Role is not (UserRole.Support or UserRole.Admin))
            throw new ApplicationForbiddenException("Only an active support or admin user can decide refund requests.");

        var refundRequest = await _refundRequestRepository.GetByIdAsync(command.RefundRequestId, cancellationToken)
            ?? throw new ApplicationNotFoundException("Refund request was not found.");

        if (refundRequest.Status != RefundStatus.Pending)
            throw new ApplicationConflictException("Refund request has already been decided.");

        var payment = await _paymentReadRepository.GetByIdWithWalletAsync(refundRequest.PaymentId, cancellationToken)
            ?? throw new ApplicationNotFoundException("Associated payment was not found.");

        Wallet? walletToCredit = null;
        if (command.Approve)
        {
            refundRequest.Approve(actor.Id);
            walletToCredit = payment.CustomerWallet
                ?? throw new ApplicationNotFoundException("Customer wallet was not found.");
            walletToCredit.CreditRefund(
                payment.TotalAmount,
                payment.Id,
                payment.Reference,
                $"Approved refund for payment {payment.Reference}: {refundRequest.Reason}");
        }
        else
        {
            refundRequest.Reject(actor.Id);
        }

        var auditLog = new AuditLog(
            Guid.NewGuid(),
            actor.Id,
            actor.Role == UserRole.Admin ? AuditActorType.Admin : AuditActorType.Support,
            command.Approve ? "REFUND_APPROVED" : "REFUND_REJECTED",
            "RefundRequest",
            refundRequest.Id.ToString(),
            refundRequest.Reason);

        await _refundRequestRepository.SaveDecisionAsync(
            refundRequest,
            walletToCredit,
            auditLog,
            cancellationToken);

        return RequestRefundHandler.Map(refundRequest);
    }
}
