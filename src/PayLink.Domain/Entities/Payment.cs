
using PayLink.Domain.Common;
using PayLink.Domain.Enums;
using PayLink.Domain.Exceptions;

namespace PayLink.Domain.Entities;

public class Payment : BaseEntity
{
    public string Reference { get; private set; } = null!;
    public string IdempotencyKey { get; private set; } = null!;
    public Guid CustomerWalletId { get; private set; }
    public Guid? AgentId { get; private set; }
    public Guid BillerServiceId { get; private set; }
    public string AccountIdentifier { get; private set; } = null!;
    public decimal BillAmount { get; private set; }
    public decimal ServiceFee { get; private set; }
    public decimal TotalAmount { get; private set; }
    public decimal AgentCommission { get; private set; }
    public PaymentStatus Status { get; private set; }
    public string? FailureReason { get; private set; }
    public string? BillerTxRef { get; private set; }
    public int RetryCount { get; private set; }
    public DateTimeOffset? NextRetryAt { get; private set; }
    public DateTimeOffset CreatedAt { get; private set; }
    public DateTimeOffset UpdatedAt { get; private set; }

    public Wallet? CustomerWallet { get; private set; }
    public User? Agent { get; private set; }
    public BillerService? BillerService { get; private set; }

    private readonly List<PaymentStateHistory> _stateHistory = new();
    public IReadOnlyCollection<PaymentStateHistory> StateHistory => _stateHistory.AsReadOnly();

    private Payment() { }

    public Payment(
        Guid id,
        string reference,
        string idempotencyKey,
        Guid customerWalletId,
        Guid? agentId,
        Guid billerServiceId,
        string accountIdentifier,
        decimal billAmount,
        decimal serviceFee) : base(id)
    {
        if (string.IsNullOrWhiteSpace(reference))
            throw new DomainValidationException("Payment reference is required.");
        if (string.IsNullOrWhiteSpace(idempotencyKey))
            throw new DomainValidationException("Idempotency key is required.");
        if (customerWalletId == Guid.Empty)
            throw new DomainValidationException("Customer wallet id is required.");
        if (billerServiceId == Guid.Empty)
            throw new DomainValidationException("Biller service id is required.");
        if (string.IsNullOrWhiteSpace(accountIdentifier))
            throw new DomainValidationException("Account identifier is required.");
        if (billAmount < 5m || billAmount > 10_000m)
            throw new DomainValidationException("Bill amount must be between 5 and 10,000 EGP.");
        if (serviceFee < 0)
            throw new DomainValidationException("Service fee cannot be negative.");

        Reference = reference.Trim();
        IdempotencyKey = idempotencyKey.Trim();
        CustomerWalletId = customerWalletId;
        AgentId = agentId;
        BillerServiceId = billerServiceId;
        AccountIdentifier = accountIdentifier.Trim();
        BillAmount = billAmount;
        ServiceFee = serviceFee;
        TotalAmount = billAmount + serviceFee;
        AgentCommission = 0m;
        Status = PaymentStatus.Initiated;
        RetryCount = 0;
        CreatedAt = DateTimeOffset.UtcNow;
        UpdatedAt = CreatedAt;

        _stateHistory.Add(new PaymentStateHistory(
            Guid.NewGuid(),
            Id,
            null,
            PaymentStatus.Initiated,
            "PaymentCreated",
            "Payment initiated."));
    }

    public void MarkFundsHeld(string reason = "Fraud checks passed and funds held.")
    {
        Transition(PaymentStatus.Initiated, PaymentStatus.FundsHeld, "FundsHeld", reason);
    }

    public void Reject(string reason)
    {
        if (string.IsNullOrWhiteSpace(reason))
            throw new DomainValidationException("Rejection reason is required.");

        FailureReason = reason.Trim();
        Transition(PaymentStatus.Initiated, PaymentStatus.Rejected, "PaymentRejected", reason.Trim());
    }

    public void MarkSentToBiller(string reason = "Request sent to biller.")
    {
        Transition(PaymentStatus.FundsHeld, PaymentStatus.SentToBiller, "SentToBiller", reason);
    }

    public void MarkCompleted(
        string? billerTxRef,
        bool isAgentPayment,
        Wallet? agentWallet = null)
    {
        if (Status is not (PaymentStatus.SentToBiller or PaymentStatus.Unknown))
            throw new InvalidPaymentStateException(
                Status.ToString(),
                PaymentStatus.Completed.ToString());

        decimal commission = 0m;

        if (isAgentPayment)
        {
            if (!AgentId.HasValue || AgentId.Value == Guid.Empty)
                throw new DomainValidationException(
                    "Agent ID is required for agent payments.");

            if (agentWallet is null)
                throw new DomainValidationException(
                    "Agent wallet is required to credit commission.");

            if (agentWallet.UserId != AgentId.Value)
                throw new DomainValidationException(
                    "The provided wallet does not belong to this agent.");

            commission = decimal.Round(
                ServiceFee * 0.40m,
                2,
                MidpointRounding.AwayFromZero);

            if (commission > 0)
            {
                agentWallet.CreditCommission(
                    commission,
                    Id,
                    Reference,
                    $"40% commission for payment {Reference}.");
            }
        }

        var from = Status;

        AgentCommission = commission;
        Status = PaymentStatus.Completed;

        BillerTxRef = string.IsNullOrWhiteSpace(billerTxRef)
            ? BillerTxRef
            : billerTxRef.Trim();

        NextRetryAt = null;

        AddHistory(
            from,
            Status,
            "PaymentCompleted",
            "Biller confirmed payment.");

        UpdatedAt = DateTimeOffset.UtcNow;
    }

    public void MarkFailed(string reason)
    {
        if (string.IsNullOrWhiteSpace(reason))
            throw new DomainValidationException("Failure reason is required.");

        if (Status is not (PaymentStatus.SentToBiller or PaymentStatus.Unknown))
            throw new InvalidPaymentStateException(
                Status.ToString(),
                PaymentStatus.Failed.ToString());

        var from = Status;
        Status = PaymentStatus.Failed;
        FailureReason = reason.Trim();
        NextRetryAt = null;

        AddHistory(from, Status, "PaymentFailed", reason.Trim());
        UpdatedAt = DateTimeOffset.UtcNow;
    }

    public void MarkUnknown(string reason = "No definite biller response within timeout.")
    {
        EnsureCanTransition(PaymentStatus.SentToBiller, PaymentStatus.Unknown);

        var from = Status;
        Status = PaymentStatus.Unknown;

        ScheduleNextRetry();

        AddHistory(from, Status, "PaymentUnknown", reason);
        UpdatedAt = DateTimeOffset.UtcNow;
    }

    public void MarkRefunded(string reason = "Hold released after confirmed failure.")
    {
        Transition(PaymentStatus.Failed, PaymentStatus.Refunded, "PaymentRefunded", reason);
    }

    public void RecordRetryAttempt(DateTimeOffset now)
    {
        if (Status != PaymentStatus.Unknown)
            throw new DomainException("Only unknown payments can be retried.");

        if (RetryCount >= 3)
            throw new DomainException("Retry limit has been reached.");

        RetryCount++;
        ScheduleNextRetry(now);
        UpdatedAt = DateTimeOffset.UtcNow;
    }

    public bool CanRetry(DateTimeOffset now)
    {
        return Status == PaymentStatus.Unknown
            && RetryCount < 3
            && NextRetryAt.HasValue
            && NextRetryAt.Value <= now;
    }

    private void ScheduleNextRetry(DateTimeOffset? from = null)
    {
        if (RetryCount >= 3)
        {
            NextRetryAt = null;
            return;
        }

        var baseTime = from ?? DateTimeOffset.UtcNow;

        var delayMinutes = RetryCount switch
        {
            0 => 1,
            1 => 5,
            2 => 15,
            _ => 15
        };

        NextRetryAt = baseTime.AddMinutes(delayMinutes);
    }

    private void Transition(
        PaymentStatus expected,
        PaymentStatus target,
        string eventName,
        string reason)
    {
        EnsureCanTransition(expected, target);

        var from = Status;
        Status = target;

        AddHistory(from, target, eventName, reason);
        UpdatedAt = DateTimeOffset.UtcNow;
    }

    private void EnsureCanTransition(PaymentStatus expected, PaymentStatus target)
    {
        if (Status != expected)
            throw new InvalidPaymentStateException(
                Status.ToString(),
                target.ToString());
    }

    private void AddHistory(
        PaymentStatus? from,
        PaymentStatus to,
        string eventName,
        string reason)
    {
        _stateHistory.Add(new PaymentStateHistory(
            Guid.NewGuid(),
            Id,
            from,
            to,
            eventName,
            reason));
    }
}
