namespace PayLink.Application.Payments;

public sealed record GetCustomerPaymentHistoryQuery(Guid CustomerId, int Page = 1, int PageSize = 20);

public interface IGetCustomerPaymentHistoryHandler
{
    Task<IReadOnlyList<DTOs.PaymentDto>> HandleAsync(
        GetCustomerPaymentHistoryQuery query,
        CancellationToken cancellationToken = default);
}
