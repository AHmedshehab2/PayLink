namespace PayLink.Application.Payments;

/// <summary>Confirms an inquiry and reserves the payable total in the customer's wallet.</summary>
public sealed record InitiatePaymentCommand(
    Guid CustomerId,
    Guid? AgentId,
    Guid ServiceId,
    string AccountIdentifier,
    string IdempotencyKey);

public interface IInitiatePaymentHandler
{
    Task<DTOs.PaymentDto> HandleAsync(
        InitiatePaymentCommand command,
        CancellationToken cancellationToken = default);
}
