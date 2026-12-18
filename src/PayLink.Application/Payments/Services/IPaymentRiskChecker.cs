namespace PayLink.Application.Payments;

/// <summary>Application boundary for fraud and velocity checks before funds are held.</summary>
public interface IPaymentRiskChecker
{
    Task<string?> GetRejectionReasonAsync(
        Guid customerId,
        CancellationToken cancellationToken = default);
}
