namespace PayLink.Application.Refunds;

public sealed record RequestRefundCommand(Guid CustomerId, string PaymentReference, string Reason);

public interface IRequestRefundHandler
{
    Task<DTOs.RefundRequestDto> HandleAsync(
        RequestRefundCommand command,
        CancellationToken cancellationToken = default);
}
