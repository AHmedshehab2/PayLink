namespace PayLink.Application.Reconciliation;

public sealed record SettlementEntry(string BillerTransactionReference, string Status, decimal BillAmount);

public sealed record ReconcileSettlementCommand(
    Guid BillerId,
    DateOnly SettlementDate,
    string FileName,
    IReadOnlyList<SettlementEntry> Entries);

public interface IReconcileSettlementHandler
{
    Task<DTOs.ReconciliationReportDto> HandleAsync(
        ReconcileSettlementCommand command,
        CancellationToken cancellationToken = default);
}
