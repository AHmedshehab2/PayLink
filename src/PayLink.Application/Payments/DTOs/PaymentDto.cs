using PayLink.Domain.Enums;

namespace PayLink.Application.Payments.DTOs;

public sealed record PaymentDto(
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
    DateTimeOffset UpdatedAt);
