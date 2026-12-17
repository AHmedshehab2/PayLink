
using PayLink.Domain.Common;
using PayLink.Domain.Exceptions;

namespace PayLink.Domain.Entities;

public class Wallet : BaseEntity
{
    public Guid UserId { get; private set; }
    public string Currency { get; private set; } = "EGP";
    public long Version { get; private set; }
    public DateTimeOffset CreatedAt { get; private set; }

    public User? User { get; private set; }

    private readonly List<WalletTopUp> _topUps = new();
    private readonly List<WalletHold> _holds = new();
    private readonly List<LedgerEntry> _ledgerEntries = new();

    public IReadOnlyCollection<WalletTopUp> TopUps => _topUps.AsReadOnly();
    public IReadOnlyCollection<WalletHold> Holds => _holds.AsReadOnly();
    public IReadOnlyCollection<LedgerEntry> LedgerEntries => _ledgerEntries.AsReadOnly();

    private Wallet() { } // For EF Core

    public Wallet(Guid id, Guid userId, string currency = "EGP") : base(id)
    {
        if (userId == Guid.Empty)
            throw new DomainValidationException("Wallet user id is required.");
        if (string.IsNullOrWhiteSpace(currency))
            throw new DomainValidationException("Currency is required.");

        UserId = userId;
        Currency = currency.Trim().ToUpperInvariant();
        CreatedAt = DateTimeOffset.UtcNow;
        Version = 0;
    }

    public void IncrementVersion()
    {
        Version++;
    }

    public decimal GetAvailableBalance()
    {
        decimal balance = 0m;

        foreach (var entry in _ledgerEntries.Where(
            e => e.BalanceBucket == Enums.BalanceBucket.Available))
        {
            balance += entry.EntryType switch
            {
                Enums.LedgerEntryType.TopUp => entry.Amount,
                Enums.LedgerEntryType.ReleaseHold => entry.Amount,
                Enums.LedgerEntryType.Refund => entry.Amount,
                Enums.LedgerEntryType.Commission => entry.Amount,
                Enums.LedgerEntryType.Hold => -entry.Amount,
                Enums.LedgerEntryType.FeeIncome => entry.Amount,
                _ => 0m
            };
        }

        return balance;
    }

    public decimal GetHeldBalance()
    {
        decimal balance = 0m;

        foreach (var entry in _ledgerEntries.Where(
            e => e.BalanceBucket == Enums.BalanceBucket.Held))
        {
            balance += entry.EntryType switch
            {
                Enums.LedgerEntryType.Hold => entry.Amount,
                Enums.LedgerEntryType.ReleaseHold => -entry.Amount,
                Enums.LedgerEntryType.Capture => -entry.Amount,
                _ => 0m
            };
        }

        return balance;
    }

    public void EnsureSufficientFunds(decimal amount)
    {
        if (amount <= 0)
            throw new DomainValidationException(
                "Amount must be greater than zero.");

        if (GetAvailableBalance() < amount)
            throw new InsufficientFundsException();
    }

    public WalletTopUp TopUp(
        decimal amount,
        Enums.TopUpMethod method,
        string externalRef,
        Guid? agentId = null)
    {
        if (amount <= 0)
            throw new DomainValidationException(
                "Top-up amount must be greater than zero.");

        var topUp = new WalletTopUp(
            Guid.NewGuid(), Id, agentId, method, amount, externalRef);

        _topUps.Add(topUp);

        _ledgerEntries.Add(new LedgerEntry(
            Guid.NewGuid(),
            Id,
            paymentId: null,
            Enums.LedgerEntryType.TopUp,
            Enums.BalanceBucket.Available,
            amount,
            reference: topUp.Id.ToString(),
            description: $"Wallet top-up ({method})."));

        IncrementVersion();

        return topUp;
    }

    public WalletHold PlaceHold(
        Guid paymentId,
        decimal amount,
        string reference)
    {
        if (paymentId == Guid.Empty)
            throw new DomainValidationException(
                "Payment id is required for hold.");

        EnsureSufficientFunds(amount);

        if (_holds.Any(h =>
            h.PaymentId == paymentId &&
            h.Status == Enums.HoldStatus.Active))
        {
            throw new DomainException(
                "An active hold already exists for this payment.");
        }

        var hold = new WalletHold(
            Guid.NewGuid(), Id, paymentId, amount);

        _holds.Add(hold);

        _ledgerEntries.Add(new LedgerEntry(
            Guid.NewGuid(), Id, paymentId,
            Enums.LedgerEntryType.Hold,
            Enums.BalanceBucket.Available,
            amount, reference,
            "Hold funds for payment (available)."));

        _ledgerEntries.Add(new LedgerEntry(
            Guid.NewGuid(), Id, paymentId,
            Enums.LedgerEntryType.Hold,
            Enums.BalanceBucket.Held,
            amount, reference,
            "Hold funds for payment (held)."));

        IncrementVersion();

        return hold;
    }

    public void ReleaseHold(Guid paymentId, string reference)
    {
        var hold = GetActiveHold(paymentId);
        hold.Release();

        _ledgerEntries.Add(new LedgerEntry(
            Guid.NewGuid(), Id, paymentId,
            Enums.LedgerEntryType.ReleaseHold,
            Enums.BalanceBucket.Held,
            hold.Amount, reference,
            "Release held funds."));

        _ledgerEntries.Add(new LedgerEntry(
            Guid.NewGuid(), Id, paymentId,
            Enums.LedgerEntryType.ReleaseHold,
            Enums.BalanceBucket.Available,
            hold.Amount, reference,
            "Return funds to available."));

        IncrementVersion();
    }

    public void CaptureHold(Guid paymentId, string reference)
    {
        var hold = GetActiveHold(paymentId);
        hold.Capture();

        _ledgerEntries.Add(new LedgerEntry(
            Guid.NewGuid(), Id, paymentId,
            Enums.LedgerEntryType.Capture,
            Enums.BalanceBucket.Held,
            hold.Amount, reference,
            "Capture held funds for completed payment."));

        IncrementVersion();
    }

    public void CreditCommission(
        decimal amount,
        Guid? paymentId,
        string reference,
        string description)
    {
        if (amount <= 0)
            throw new DomainValidationException(
                "Commission amount must be greater than zero.");

        if (!paymentId.HasValue || paymentId.Value == Guid.Empty)
            throw new DomainValidationException(
                "Payment ID is required for commission.");

        if (string.IsNullOrWhiteSpace(reference))
            throw new DomainValidationException(
                "Commission reference is required.");

        if (string.IsNullOrWhiteSpace(description))
            throw new DomainValidationException(
                "Commission description is required.");

        if (_ledgerEntries.Any(e =>
            e.PaymentId == paymentId.Value &&
            e.EntryType == Enums.LedgerEntryType.Commission))
        {
            return;
        }

        _ledgerEntries.Add(new LedgerEntry(
            Guid.NewGuid(),
            Id,
            paymentId,
            Enums.LedgerEntryType.Commission,
            Enums.BalanceBucket.Available,
            amount,
            reference,
            description));

        IncrementVersion();
    }

    public void CreditRefund(
        decimal amount,
        Guid? paymentId,
        string reference,
        string description)
    {
        if (amount <= 0)
            throw new DomainValidationException(
                "Refund amount must be greater than zero.");

        _ledgerEntries.Add(new LedgerEntry(
            Guid.NewGuid(),
            Id,
            paymentId,
            Enums.LedgerEntryType.Refund,
            Enums.BalanceBucket.Available,
            amount,
            reference,
            description));

        IncrementVersion();
    }

    private WalletHold GetActiveHold(Guid paymentId)
    {
        var hold = _holds.SingleOrDefault(h =>
            h.PaymentId == paymentId &&
            h.Status == Enums.HoldStatus.Active);

        if (hold is null)
            throw new DomainException(
                "No active hold exists for this payment.");

        return hold;
    }
}
