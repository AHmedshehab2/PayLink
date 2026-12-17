namespace PayLink.Application.Wallets.DTOs;

public sealed record WalletSummaryDto(
    Guid WalletId,
    string Currency,
    decimal AvailableBalance,
    decimal HeldBalance);
