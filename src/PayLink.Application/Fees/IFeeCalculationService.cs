
namespace PayLink.Application.Fees;

public interface IFeeCalculationService
{
    Task<FeeCalculationResult> CalculateAsync(
        Guid billerServiceId,
        decimal billAmount,
        CancellationToken cancellationToken = default);
}

public sealed record FeeCalculationResult(
    decimal FeeAmount,
    bool PromotionApplied);
