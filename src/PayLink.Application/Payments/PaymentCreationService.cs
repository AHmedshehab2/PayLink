using PayLink.Domain.Payments;

namespace PayLink.Application.Payments;

public sealed class PaymentCreationService(IPaymentIdempotencyStore store)
{
    public async Task<PaymentCreationResult> CreateOrReplayAsync(
        CreatePaymentRequest request,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);

        var proposed = new Payment(
            Guid.NewGuid(),
            request.CustomerId,
            request.IdempotencyKey,
            request.BillerCode,
            request.BillAmount,
            request.Fee);

        var stored = await store.GetOrCreateAsync(proposed, cancellationToken);
        if (stored.Created)
            return new PaymentCreationResult(PaymentCreationOutcome.Created, stored.Payment);

        if (!SameRequest(stored.Payment, proposed))
            return new PaymentCreationResult(PaymentCreationOutcome.Conflict, null);

        return new PaymentCreationResult(PaymentCreationOutcome.Replayed, stored.Payment);
    }

    private static bool SameRequest(Payment existing, Payment proposed) =>
        existing.CustomerId == proposed.CustomerId &&
        existing.IdempotencyKey == proposed.IdempotencyKey &&
        existing.BillerCode == proposed.BillerCode &&
        existing.BillAmount == proposed.BillAmount &&
        existing.Fee == proposed.Fee;
}
