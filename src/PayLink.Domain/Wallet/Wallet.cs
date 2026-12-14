namespace PayLink.Domain.Wallet;

/// <summary>
/// Wallet balances are derived from the append-only ledger. Callers must persist the
/// ledger entries and wallet aggregate together in one transaction.
/// </summary>
public sealed class Wallet
{
    private readonly List<WalletLedgerEntry> _entries = [];
    public Guid Id { get; }
    public string OwnerId { get; }
    public IReadOnlyList<WalletLedgerEntry> Entries => _entries.AsReadOnly();

    public decimal AvailableBalance => _entries.Sum(e => e.Type switch
    {
        WalletEntryType.Credit or WalletEntryType.Release or WalletEntryType.Refund => e.Amount,
        WalletEntryType.Hold => -e.Amount,
        _ => 0m
    });

    public decimal HeldBalance => _entries.Sum(e => e.Type switch
    {
        WalletEntryType.Hold => e.Amount,
        WalletEntryType.Release or WalletEntryType.Capture => -e.Amount,
        _ => 0m
    });

    public Wallet(Guid id, string ownerId)
    {
        if (id == Guid.Empty) throw new ArgumentException("Wallet id is required.", nameof(id));
        if (string.IsNullOrWhiteSpace(ownerId)) throw new ArgumentException("Wallet owner is required.", nameof(ownerId));
        Id = id;
        OwnerId = ownerId;
    }

    public void Credit(decimal amount, string reference, string actor, string reason) =>
        Append(WalletEntryType.Credit, amount, reference, actor, reason);

    public void Hold(decimal amount, string reference, string actor, string reason)
    {
        ValidateAmount(amount);
        if (AvailableBalance < amount) throw new InvalidOperationException("Insufficient available wallet funds.");
        Append(WalletEntryType.Hold, amount, reference, actor, reason);
    }

    public void Release(string reference, string actor, string reason) =>
        CloseHold(WalletEntryType.Release, reference, actor, reason);

    public void Capture(string reference, string actor, string reason) =>
        CloseHold(WalletEntryType.Capture, reference, actor, reason);

    public void Refund(decimal amount, string reference, string actor, string reason) =>
        Append(WalletEntryType.Refund, amount, reference, actor, reason);

    private void CloseHold(WalletEntryType closeType, string reference, string actor, string reason)
    {
        var hold = _entries.LastOrDefault(e => e.Type == WalletEntryType.Hold && e.Reference == reference);
        if (hold is null) throw new InvalidOperationException("No matching wallet hold exists.");
        if (_entries.Any(e => e.Reference == reference && e.Type is WalletEntryType.Release or WalletEntryType.Capture))
            throw new InvalidOperationException("The wallet hold has already been closed.");
        Append(closeType, hold.Amount, reference, actor, reason);
    }

    private void Append(WalletEntryType type, decimal amount, string reference, string actor, string reason)
    {
        ValidateAmount(amount);
        if (string.IsNullOrWhiteSpace(reference)) throw new ArgumentException("Reference is required.", nameof(reference));
        if (string.IsNullOrWhiteSpace(actor)) throw new ArgumentException("Actor is required.", nameof(actor));
        if (string.IsNullOrWhiteSpace(reason)) throw new ArgumentException("Reason is required.", nameof(reason));
        if (_entries.Any(e => e.Reference == reference && e.Type == type))
            throw new InvalidOperationException("This wallet operation has already been recorded.");
        _entries.Add(new WalletLedgerEntry(Guid.NewGuid(), type, amount, reference, actor, reason, DateTimeOffset.UtcNow));
    }

    private static void ValidateAmount(decimal amount)
    {
        if (amount <= 0m) throw new ArgumentOutOfRangeException(nameof(amount), "Amount must be greater than zero.");
    }
}
