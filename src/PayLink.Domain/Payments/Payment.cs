namespace PayLink.Domain.Payments;

/// <summary>Payment aggregate enforcing the lifecycle transitions in the project brief.</summary>
public sealed class Payment
{
    public Guid Id { get; }
    public string CustomerId { get; }
    public string IdempotencyKey { get; }
    public string BillerCode { get; }
    public decimal BillAmount { get; }
    public decimal Fee { get; }
    public decimal Total => BillAmount + Fee;
    public PaymentStatus Status { get; private set; } = PaymentStatus.Initiated;
    public string? FailureReason { get; private set; }
    public DateTimeOffset CreatedAt { get; }
    public DateTimeOffset UpdatedAt { get; private set; }

    public Payment(
        Guid id,
        string customerId,
        string idempotencyKey,
        string billerCode,
        decimal billAmount,
        decimal fee,
        DateTimeOffset? createdAt = null)
    {
        if (id == Guid.Empty) throw new ArgumentException("Payment id is required.", nameof(id));
        if (string.IsNullOrWhiteSpace(customerId)) throw new ArgumentException("Customer id is required.", nameof(customerId));
        if (string.IsNullOrWhiteSpace(idempotencyKey)) throw new ArgumentException("Idempotency key is required.", nameof(idempotencyKey));
        if (string.IsNullOrWhiteSpace(billerCode)) throw new ArgumentException("Biller code is required.", nameof(billerCode));
        if (billAmount < 5m || billAmount > 10_000m) throw new ArgumentOutOfRangeException(nameof(billAmount), "Bill amount must be between 5 and 10,000 EGP.");
        if (fee < 0m) throw new ArgumentOutOfRangeException(nameof(fee), "Fee cannot be negative.");

        Id = id;
        CustomerId = customerId;
        IdempotencyKey = idempotencyKey;
        BillerCode = billerCode;
        BillAmount = billAmount;
        Fee = fee;
        CreatedAt = UpdatedAt = createdAt ?? DateTimeOffset.UtcNow;
    }

    public void HoldFunds() => Transition(PaymentStatus.Initiated, PaymentStatus.FundsHeld);

    public void Reject(string reason)
    {
        if (string.IsNullOrWhiteSpace(reason)) throw new ArgumentException("A rejection reason is required.", nameof(reason));
        Transition(PaymentStatus.Initiated, PaymentStatus.Rejected);
        FailureReason = reason;
    }

    public void SendToBiller() => Transition(PaymentStatus.FundsHeld, PaymentStatus.SentToBiller);

    public void Complete() => TransitionFromEither(PaymentStatus.SentToBiller, PaymentStatus.Unknown, PaymentStatus.Completed);

    public void Fail(string reason)
    {
        if (string.IsNullOrWhiteSpace(reason)) throw new ArgumentException("A failure reason is required.", nameof(reason));
        TransitionFromEither(PaymentStatus.SentToBiller, PaymentStatus.Unknown, PaymentStatus.Failed);
        FailureReason = reason;
    }

    public void MarkUnknown() => Transition(PaymentStatus.SentToBiller, PaymentStatus.Unknown);

    public void MarkRefunded() => Transition(PaymentStatus.Failed, PaymentStatus.Refunded);

    private void Transition(PaymentStatus expected, PaymentStatus next)
    {
        if (Status != expected)
            throw new InvalidOperationException($"Cannot move payment from {Status} to {next}.");
        Status = next;
        UpdatedAt = DateTimeOffset.UtcNow;
    }

    private void TransitionFromEither(PaymentStatus first, PaymentStatus second, PaymentStatus next)
    {
        if (Status != first && Status != second)
            throw new InvalidOperationException($"Cannot move payment from {Status} to {next}.");
        Status = next;
        UpdatedAt = DateTimeOffset.UtcNow;
    }
}
