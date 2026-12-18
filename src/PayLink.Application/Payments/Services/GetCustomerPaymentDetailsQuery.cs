namespace PayLink.Application.Payments;

public sealed record GetCustomerPaymentDetailsQuery(Guid CustomerId, string Reference);

public interface IGetCustomerPaymentDetailsHandler
{
    Task<DTOs.PaymentDetailsDto> HandleAsync(
        GetCustomerPaymentDetailsQuery query,
        CancellationToken cancellationToken = default);
}
