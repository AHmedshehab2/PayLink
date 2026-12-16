using PayLink.Domain.Common;
using PayLink.Domain.Enums;
using PayLink.Domain.Exceptions;

namespace PayLink.Domain.Entities;

public class BillerCallback : BaseEntity
{
    public Guid? PaymentId { get; private set; }
    public string BillerCode { get; private set; } = null!;
    public string ExternalTxRef { get; private set; } = null!;
    public string IdempotencyToken { get; private set; } = null!;
    public string PayloadJson { get; private set; } = null!;
    public CallbackStatus Status { get; private set; }
    public DateTimeOffset ReceivedAt { get; private set; }

    public Payment? Payment { get; private set; }

    private BillerCallback() { }

    public BillerCallback(Guid id, Guid? paymentId, string billerCode, string externalTxRef, string idempotencyToken, string payloadJson)
        : base(id)
    {
        if (string.IsNullOrWhiteSpace(billerCode))
            throw new DomainValidationException("Biller code is required.");
        if (string.IsNullOrWhiteSpace(externalTxRef))
            throw new DomainValidationException("External transaction reference is required.");
        if (string.IsNullOrWhiteSpace(idempotencyToken))
            throw new DomainValidationException("Callback idempotency token is required.");
        if (string.IsNullOrWhiteSpace(payloadJson))
            throw new DomainValidationException("Callback payload is required.");

        PaymentId = paymentId;
        BillerCode = billerCode.Trim();
        ExternalTxRef = externalTxRef.Trim();
        IdempotencyToken = idempotencyToken.Trim();
        PayloadJson = payloadJson;
        Status = CallbackStatus.Processed;
        ReceivedAt = DateTimeOffset.UtcNow;
    }

    public void MarkDuplicateIgnored()
    {
        Status = CallbackStatus.DuplicateIgnored;
    }

    public void MarkUnmatched()
    {
        Status = CallbackStatus.Unmatched;
    }
}