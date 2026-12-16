using PayLink.Domain.Payments;

namespace PayLink.Application.Payments;

public enum PaymentCreationOutcome
{
    Created,
    Replayed,
    Conflict
}

public sealed record PaymentCreationResult(PaymentCreationOutcome Outcome, Payment? Payment);

public sealed record StoredPayment(Payment Payment, bool Created);
