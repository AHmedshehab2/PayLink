using PayLink.Domain.Enums;

namespace PayLink.Application.Payments.DTOs;

public sealed record PaymentDetailsDto(
    Guid Id,
    string Reference,
    Guid BillerServiceId,
    string? ServiceName,
    decimal BillAmount,
    decimal ServiceFee,
    decimal TotalAmount,
    PaymentStatus Status,
    string? FailureReason,
    DateTimeOffset CreatedAt,
    DateTimeOffset UpdatedAt,
    IReadOnlyList<PaymentStateEventDto> StateHistory,
    IReadOnlyList<PaymentLedgerActionDto> LedgerActions);

public sealed record PaymentStateEventDto(
    PaymentStatus? FromState,
    PaymentStatus ToState,
    string EventName,
    string Reason,
    DateTimeOffset OccurredAt);

public sealed record PaymentLedgerActionDto(
    Guid Id,
    string EntryType,
    string BalanceBucket,
    decimal Amount,
    string Reference,
    string Description,
    DateTimeOffset CreatedAt);
