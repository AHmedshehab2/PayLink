namespace PayLink.Domain.Wallet;

public enum WalletEntryType
{
    Credit,
    Hold,
    Release,
    Capture,
    Refund
}

/// <summary>An append-only record of one wallet movement.</summary>
public sealed record WalletLedgerEntry(
    Guid Id,
    WalletEntryType Type,
    decimal Amount,
    string Reference,
    string Actor,
    string Reason,
    DateTimeOffset OccurredAt);
