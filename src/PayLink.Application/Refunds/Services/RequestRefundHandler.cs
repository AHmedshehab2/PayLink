using PayLink.Application.Common.Exceptions;
using PayLink.Application.Refunds.DTOs;
using PayLink.Domain.Entities;
using PayLink.Domain.Enums;

namespace PayLink.Application.Refunds;

public sealed class RequestRefundHandler : IRequestRefundHandler
{
    private readonly IRefundRepository _refundRepository;

    public RequestRefundHandler(IRefundRepository refundRepository)
    {
        _refundRepository = refundRepository;
    }

    public async Task<RefundRequestDto> HandleAsync(
        RequestRefundCommand command,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(command);
        if (command.CustomerId == Guid.Empty)
            throw new ApplicationValidationException("Customer id is required.");
        if (string.IsNullOrWhiteSpace(command.PaymentReference)
            || command.PaymentReference.Trim().Length > 64)
            throw new ApplicationValidationException("A payment reference of at most 64 characters is required.");
        if (string.IsNullOrWhiteSpace(command.Reason) || command.Reason.Trim().Length > 500)
            throw new ApplicationValidationException("A refund reason is required and must not exceed 500 characters.");

        var payment = await _refundRepository.GetPaymentForCustomerAsync(
            command.CustomerId, command.PaymentReference.Trim(), cancellationToken);
        if (payment is null)
            throw new ApplicationNotFoundException("Completed payment was not found for this customer.");
        if (payment.Status != PaymentStatus.Completed)
            throw new ApplicationConflictException("A refund can only be requested for a completed payment.");

        var request = new RefundRequest(
            Guid.NewGuid(), payment.Id, command.CustomerId, command.Reason.Trim());
        await _refundRepository.AddRequestAsync(request, cancellationToken);

        return ToDto(request, payment);
    }

    internal static RefundRequestDto ToDto(RefundRequest request, Payment payment) => new(
        request.Id,
        request.PaymentId,
        payment.Reference,
        payment.TotalAmount,
        request.Reason,
        request.Status,
        request.RequestedBy,
        request.ApprovedBy,
        request.CreatedAt,
        request.DecidedAt);
}
