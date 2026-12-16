using PayLink.Domain.Common;
using PayLink.Domain.Enums;
using PayLink.Domain.Exceptions;

namespace PayLink.Domain.Entities;

public class ReconciliationDiscrepancy : BaseEntity
{
    public Guid SettlementFileId { get; private set; }
    public Guid? PaymentId { get; private set; }
    public string BillerTxRef { get; private set; } = null!;
    public string DiscrepancyType { get; private set; } = null!;
    public string PaylinkState { get; private set; } = null!;
    public string BillerStatus { get; private set; } = null!;
    public DiscrepancyResolutionStatus ResolutionStatus { get; private set; }
    public Guid? ResolvedBy { get; private set; }
    public DateTimeOffset CreatedAt { get; private set; }

    public SettlementFile? SettlementFile { get; private set; }
    public Payment? Payment { get; private set; }
    public User? Resolver { get; private set; }

    private ReconciliationDiscrepancy() { }

    public ReconciliationDiscrepancy(
        Guid id,
        Guid settlementFileId,
        Guid? paymentId,
        string billerTxRef,
        string discrepancyType,
        string paylinkState,
        string billerStatus) : base(id)
    {
        if (settlementFileId == Guid.Empty)
            throw new DomainValidationException("Settlement file id is required.");
        if (string.IsNullOrWhiteSpace(discrepancyType))
            throw new DomainValidationException("Discrepancy type is required.");
        if (string.IsNullOrWhiteSpace(paylinkState))
            throw new DomainValidationException("PayLink state is required.");
        if (string.IsNullOrWhiteSpace(billerStatus))
            throw new DomainValidationException("Biller status is required.");

        SettlementFileId = settlementFileId;
        PaymentId = paymentId;
        BillerTxRef = (billerTxRef ?? string.Empty).Trim();
        DiscrepancyType = discrepancyType.Trim();
        PaylinkState = paylinkState.Trim();
        BillerStatus = billerStatus.Trim();
        ResolutionStatus = DiscrepancyResolutionStatus.Open;
        CreatedAt = DateTimeOffset.UtcNow;
    }

    public void Resolve(Guid resolvedBy)
    {
        if (ResolutionStatus == DiscrepancyResolutionStatus.Resolved)
            throw new DomainException("Discrepancy is already resolved.");
        if (resolvedBy == Guid.Empty)
            throw new DomainValidationException("Resolver id is required.");

        ResolvedBy = resolvedBy;
        ResolutionStatus = DiscrepancyResolutionStatus.Resolved;
    }
}