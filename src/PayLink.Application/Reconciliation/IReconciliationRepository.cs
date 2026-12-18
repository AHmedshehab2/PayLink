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

public interface IReconciliationRepository
{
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
