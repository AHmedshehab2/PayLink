using PayLink.Domain.Entities;

namespace PayLink.Application.Reconciliation;

public interface IReconciliationRepository
{
    Task<IReadOnlyList<Payment>> GetPaymentsForSettlementAsync(
        Guid billerId,
        DateOnly settlementDate,
        CancellationToken cancellationToken = default);

    /// <summary>Persists the settlement file and all discrepancies as one atomic import.</summary>
    Task SaveReportAsync(
        SettlementFile settlementFile,
        IReadOnlyCollection<ReconciliationDiscrepancy> discrepancies,
        CancellationToken cancellationToken = default);

    Task<IReadOnlyList<BillerDailyPaymentTotals>> GetDailyTotalsAsync(
        DateOnly date,
        CancellationToken cancellationToken = default);
}

public sealed record BillerDailyPaymentTotals(
    Guid BillerId,
    string BillerName,
    int PaymentCount,
    decimal Fees,
    decimal Commissions,
    int FailureCount);
