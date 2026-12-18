using PayLink.Application.Common.Exceptions;
using PayLink.Application.Payments.DTOs;

namespace PayLink.Application.Payments;

public sealed class GetCustomerPaymentDetailsHandler : IGetCustomerPaymentDetailsHandler
{
    private readonly IPaymentReadRepository _paymentRepository;

    public GetCustomerPaymentDetailsHandler(IPaymentReadRepository paymentRepository)
    {
        _paymentRepository = paymentRepository;
    }

    public async Task<DTOs.PaymentDetailsDto> HandleAsync(
        GetCustomerPaymentDetailsQuery query,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(query);
        if (query.CustomerId == Guid.Empty)
            throw new ApplicationValidationException("Customer id is required.");
        if (string.IsNullOrWhiteSpace(query.Reference) || query.Reference.Trim().Length > 64)
            throw new ApplicationValidationException("A payment reference of at most 64 characters is required.");

        var payment = await _paymentRepository.GetByReferenceForCustomerAsync(
            query.CustomerId, query.Reference.Trim(), cancellationToken);
        if (payment is null)
            throw new ApplicationNotFoundException("Payment was not found for this customer.");

        var ledgerEntries = await _paymentRepository.GetLedgerActionsForPaymentAsync(
            query.CustomerId, payment.Id, cancellationToken);

        return new DTOs.PaymentDetailsDto(
            payment.Id,
            payment.Reference,
            payment.BillerServiceId,
            payment.BillerService?.Name,
            payment.BillAmount,
            payment.ServiceFee,
            payment.TotalAmount,
            payment.Status,
            payment.FailureReason,
            payment.CreatedAt,
            payment.UpdatedAt,
            payment.StateHistory
                .OrderBy(eventItem => eventItem.OccurredAt)
                .Select(eventItem => new PaymentStateEventDto(
                    eventItem.FromState,
                    eventItem.ToState,
                    eventItem.EventName,
                    eventItem.Reason,
                    eventItem.OccurredAt))
                .ToArray(),
            ledgerEntries
                .OrderBy(entry => entry.CreatedAt)
                .Select(entry => new PaymentLedgerActionDto(
                    entry.Id,
                    entry.EntryType.ToString(),
                    entry.BalanceBucket.ToString(),
                    entry.Amount,
                    entry.Reference,
                    entry.Description,
                    entry.CreatedAt))
                .ToArray());
    }
}
