using PayLink.Domain.Common;
using PayLink.Domain.Enums;
using PayLink.Domain.Exceptions;

namespace PayLink.Domain.Entities;

public class PaymentStateHistory : BaseEntity
{
    public Guid PaymentId { get; private set; }
    public PaymentStatus? FromState { get; private set; }
    public PaymentStatus ToState { get; private set; }
    public string EventName { get; private set; } = null!;
    public string Reason { get; private set; } = null!;
    public DateTimeOffset OccurredAt { get; private set; }

    public Payment? Payment { get; private set; }

    private PaymentStateHistory() { }

    public PaymentStateHistory(Guid id, Guid paymentId, PaymentStatus? fromState, PaymentStatus toState, string eventName, string reason)
        : base(id)
    {
        if (paymentId == Guid.Empty)
            throw new DomainValidationException("Payment id is required.");
        if (string.IsNullOrWhiteSpace(eventName))
            throw new DomainValidationException("Event name is required.");
        if (string.IsNullOrWhiteSpace(reason))
            throw new DomainValidationException("Reason is required.");

        PaymentId = paymentId;
        FromState = fromState;
        ToState = toState;
        EventName = eventName.Trim();
        Reason = reason.Trim();
        OccurredAt = DateTimeOffset.UtcNow;
    }
}