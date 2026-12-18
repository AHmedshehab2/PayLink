using PayLink.Domain.Enums;

namespace PayLink.Application.Reconciliation.DTOs;

public sealed record ReconciliationDiscrepancyDto(
    Guid? PaymentId,
    string BillerTransactionReference,
    string Type,
    string PayLinkState,
    string BillerStatus,
    DiscrepancyResolutionStatus ResolutionStatus);

public sealed record ReconciliationReportDto(
    Guid SettlementFileId,
    Guid BillerId,
    DateOnly SettlementDate,
    int TotalRecords,
    IReadOnlyList<ReconciliationDiscrepancyDto> Discrepancies);

public sealed record BillerDailyPaymentTotalsDto(
    Guid BillerId,
    string BillerName,
    int PaymentCount,
    decimal Fees,
    decimal Commissions,
    int FailureCount);

public sealed record DailyPaymentTotalsDto(
    DateOnly Date,
    IReadOnlyList<BillerDailyPaymentTotalsDto> Billers);
