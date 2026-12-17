using PayLink.Domain.Enums;

namespace PayLink.Application.Wallets.DTOs;

public sealed record WalletTopUpDto(
    Guid TopUpId,
    Guid WalletId,
    decimal Amount,
    TopUpMethod Method,
    string ExternalReference,
    TopUpStatus Status,
    DateTimeOffset CreatedAt);
