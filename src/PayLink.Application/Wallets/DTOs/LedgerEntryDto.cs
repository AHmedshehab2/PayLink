using PayLink.Domain.Enums;

namespace PayLink.Application.Wallets.DTOs;

public sealed record LedgerEntryDto(
    Guid Id,
    Guid? PaymentId,
    LedgerEntryType EntryType,
    BalanceBucket BalanceBucket,
    decimal Amount,
    string Reference,
    string Description,
    DateTimeOffset CreatedAt);
