using PayLink.Domain.Common;
using PayLink.Domain.Enums;
using PayLink.Domain.Exceptions;

namespace PayLink.Domain.Entities;

public class LedgerEntry : BaseEntity
{
    public Guid WalletId { get; private set; }
    public Guid? PaymentId { get; private set; }
    public LedgerEntryType EntryType { get; private set; }
    public BalanceBucket BalanceBucket { get; private set; }
    public decimal Amount { get; private set; }
    public string Reference { get; private set; } = null!;
    public string Description { get; private set; } = null!;
    public DateTimeOffset CreatedAt { get; private set; }

    public Wallet? Wallet { get; private set; }
    public Payment? Payment { get; private set; }

    private LedgerEntry() { }

    public LedgerEntry(
        Guid id,
        Guid walletId,
        Guid? paymentId,
        LedgerEntryType entryType,
        BalanceBucket balanceBucket,
        decimal amount,
        string reference,
        string description) : base(id)
    {
        if (walletId == Guid.Empty)
            throw new DomainValidationException("Wallet id is required.");
        if (amount <= 0)
            throw new DomainValidationException("Ledger amount must be greater than zero.");
        if (string.IsNullOrWhiteSpace(reference))
            throw new DomainValidationException("Ledger reference is required.");
        if (string.IsNullOrWhiteSpace(description))
            throw new DomainValidationException("Ledger description is required.");

        WalletId = walletId;
        PaymentId = paymentId;
        EntryType = entryType;
        BalanceBucket = balanceBucket;
        Amount = amount;
        Reference = reference.Trim();
        Description = description.Trim();
        CreatedAt = DateTimeOffset.UtcNow;
    }
}