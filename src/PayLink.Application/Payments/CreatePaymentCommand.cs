namespace PayLink.Application.Payments;

public sealed record CreatePaymentCommand(
    Guid CustomerWalletId,
    Guid? AgentId,
    Guid BillerServiceId,
    string AccountIdentifier,
    decimal BillAmount,
    string IdempotencyKey);

public sealed record CreatePaymentResult(
    Guid PaymentId,
    string Reference,
    string Status,
    decimal BillAmount,
    decimal ServiceFee,
    decimal TotalAmount,
    decimal AgentCommission,
    bool PromotionApplied,
    string? BillerTxRef,
    string? FailureReason);