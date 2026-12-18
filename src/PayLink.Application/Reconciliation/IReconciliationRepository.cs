using PayLink.Domain.Entities;
using PayLink.Domain.Enums;

namespace PayLink.Application.Reconciliation;

public sealed record DiscrepancyDto(
    Guid Id,
    Guid SettlementFileId,
    Guid? PaymentId,
    string BillerTxRef,
    string DiscrepancyType,
    string PaylinkState,
    string BillerStatus,
    DiscrepancyResolutionStatus ResolutionStatus,
    Guid? ResolvedBy,
    DateTimeOffset CreatedAt);

public sealed record BillerDailyPaymentTotals(
    Guid BillerId,
    string BillerName,
    int PaymentCount,
    decimal Fees,
    decimal Commissions,
    int FailureCount);

public interface IReconciliationRepository
{
    Task<IReadOnlyList<Payment>> GetPaymentsForSettlementAsync(
        Guid billerId,
        DateOnly settlementDate,
        CancellationToken cancellationToken = default);

    Task SaveReportAsync(
        SettlementFile settlementFile,
        IReadOnlyCollection<ReconciliationDiscrepancy> discrepancies,
        CancellationToken cancellationToken = default);

    Task<IReadOnlyList<BillerDailyPaymentTotals>> GetDailyTotalsAsync(
        DateOnly date,
        CancellationToken cancellationToken = default);

    Task<IReadOnlyList<ReconciliationDiscrepancy>> GetDiscrepanciesAsync(
        DiscrepancyResolutionStatus? status = null,
        CancellationToken cancellationToken = default);
}

public interface IGetReconciliationDiscrepanciesHandler
{
    Task<IReadOnlyList<DiscrepancyDto>> HandleAsync(
        Guid actorUserId,
        DiscrepancyResolutionStatus? status = null,
        CancellationToken cancellationToken = default);
}
