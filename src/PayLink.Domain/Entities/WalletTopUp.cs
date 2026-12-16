using PayLink.Domain.Common;
using PayLink.Domain.Enums;
using PayLink.Domain.Exceptions;

namespace PayLink.Domain.Entities;

public class WalletTopUp : BaseEntity
{
    public Guid WalletId { get; private set; }
    public Guid? AgentId { get; private set; }
    public TopUpMethod Method { get; private set; }
    public decimal Amount { get; private set; }
    public string ExternalRef { get; private set; } = null!;
    public TopUpStatus Status { get; private set; }
    public DateTimeOffset CreatedAt { get; private set; }

    public Wallet? Wallet { get; private set; }
    public User? Agent { get; private set; }

    private WalletTopUp() { }

    public WalletTopUp(Guid id, Guid walletId, Guid? agentId, TopUpMethod method, decimal amount, string externalRef)
        : base(id)
    {
        if (walletId == Guid.Empty)
            throw new DomainValidationException("Wallet id is required.");
        if (amount <= 0)
            throw new DomainValidationException("Top-up amount must be greater than zero.");
        if (string.IsNullOrWhiteSpace(externalRef))
            throw new DomainValidationException("External reference is required.");
        if (method == TopUpMethod.AgentCash && !agentId.HasValue)
            throw new DomainValidationException("Agent id is required for agent cash top-up.");

        WalletId = walletId;
        AgentId = agentId;
        Method = method;
        Amount = amount;
        ExternalRef = externalRef.Trim();
        Status = TopUpStatus.Completed;
        CreatedAt = DateTimeOffset.UtcNow;
    }

    public void MarkFailed()
    {
        if (Status == TopUpStatus.Completed)
            throw new DomainException("A completed top-up cannot be marked as failed.");
        Status = TopUpStatus.Failed;
    }
}