namespace PayLink.Application.Reconciliation;

public sealed record GetDailyPaymentTotalsQuery(DateOnly Date);

public interface IGetDailyPaymentTotalsHandler
{
    Task<DTOs.DailyPaymentTotalsDto> HandleAsync(
        GetDailyPaymentTotalsQuery query,
        CancellationToken cancellationToken = default);
}
