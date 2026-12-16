using PayLink.Domain.Common;
using PayLink.Domain.Enums;
using PayLink.Domain.Exceptions;

namespace PayLink.Domain.Entities;

public class WalletHold : BaseEntity
{
    public Guid WalletId { get; private set; }
    public Guid PaymentId { get; private set; }
    public decimal Amount { get; private set; }
    public HoldStatus Status { get; private set; }
    public DateTimeOffset CreatedAt { get; private set; }
    public DateTimeOffset UpdatedAt { get; private set; }

    public Wallet? Wallet { get; private set; }
    public Payment? Payment { get; private set; }

    private WalletHold() { }

    public WalletHold(Guid id, Guid walletId, Guid paymentId, decimal amount) : base(id)
    {
        if (walletId == Guid.Empty)
            throw new DomainValidationException("Wallet id is required.");
        if (paymentId == Guid.Empty)
            throw new DomainValidationException("Payment id is required.");
        if (amount <= 0)
            throw new DomainValidationException("Hold amount must be greater than zero.");

        WalletId = walletId;
        PaymentId = paymentId;
        Amount = amount;
        Status = HoldStatus.Active;
        CreatedAt = DateTimeOffset.UtcNow;
        UpdatedAt = CreatedAt;
    }

    public void Capture()
    {
        if (Status != HoldStatus.Active)
            throw new DomainException("Only an active hold can be captured.");
        Status = HoldStatus.Captured;
        UpdatedAt = DateTimeOffset.UtcNow;
    }

    public void Release()
    {
        if (Status != HoldStatus.Active)
            throw new DomainException("Only an active hold can be released.");
        Status = HoldStatus.Released;
        UpdatedAt = DateTimeOffset.UtcNow;
    }
}