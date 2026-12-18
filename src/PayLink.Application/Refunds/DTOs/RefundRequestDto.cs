using PayLink.Domain.Enums;

namespace PayLink.Application.Refunds.DTOs;

public sealed record RefundRequestDto(
    Guid Id,
    Guid PaymentId,
    string PaymentReference,
    decimal RefundAmount,
    string Reason,
    RefundStatus Status,
    Guid RequestedBy,
    Guid? DecidedBy,
    DateTimeOffset CreatedAt,
    DateTimeOffset? DecidedAt);
