using PayLink.Application.Common.Exceptions;
using PayLink.Application.Payments.DTOs;

namespace PayLink.Application.Payments;

public sealed class GetCustomerPaymentHistoryHandler : IGetCustomerPaymentHistoryHandler
{
    private const int MaximumPageSize = 100;
    private readonly IPaymentReadRepository _paymentRepository;

    public GetCustomerPaymentHistoryHandler(IPaymentReadRepository paymentRepository)
    {
        _paymentRepository = paymentRepository;
    }

    public async Task<IReadOnlyList<PaymentDto>> HandleAsync(
        GetCustomerPaymentHistoryQuery query,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(query);
        if (query.CustomerId == Guid.Empty)
            throw new ApplicationValidationException("Customer id is required.");
        if (query.Page < 1)
            throw new ApplicationValidationException("Page must be at least 1.");
        if (query.PageSize is < 1 or > MaximumPageSize)
            throw new ApplicationValidationException($"Page size must be between 1 and {MaximumPageSize}.");
        if (query.Page - 1 > int.MaxValue / query.PageSize)
            throw new ApplicationValidationException("Page is too large.");

        var payments = await _paymentRepository.GetForCustomerAsync(
            query.CustomerId,
            (query.Page - 1) * query.PageSize,
            query.PageSize,
            cancellationToken);

        return payments.Select(InitiatePaymentHandler.ToDto).ToArray();
    }
}
