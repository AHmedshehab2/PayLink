using PayLink.Application.Reconciliation.DTOs;

namespace PayLink.Application.Reconciliation;

public sealed class GetDailyPaymentTotalsHandler : IGetDailyPaymentTotalsHandler
{
    private readonly IReconciliationRepository _repository;

    public GetDailyPaymentTotalsHandler(IReconciliationRepository repository)
    {
        _repository = repository;
    }

    public async Task<DailyPaymentTotalsDto> HandleAsync(
        GetDailyPaymentTotalsQuery query,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(query);
        var totals = await _repository.GetDailyTotalsAsync(query.Date, cancellationToken);
        return new DailyPaymentTotalsDto(
            query.Date,
            totals.OrderBy(row => row.BillerName)
                .Select(row => new BillerDailyPaymentTotalsDto(
                    row.BillerId,
                    row.BillerName,
                    row.PaymentCount,
                    row.Fees,
                    row.Commissions,
                    row.FailureCount))
                .ToArray());
    }
}
