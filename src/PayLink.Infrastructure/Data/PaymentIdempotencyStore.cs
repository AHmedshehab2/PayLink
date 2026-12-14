using Microsoft.EntityFrameworkCore;
using PayLink.Application.Payments;
using PayLink.Domain.Payments;

namespace PayLink.Infrastructure.Data;

public sealed class PaymentIdempotencyStore(PayLinkDbContext dbContext) : IPaymentIdempotencyStore
{
    public async Task<StoredPayment> GetOrCreateAsync(
        Payment proposedPayment,
        CancellationToken cancellationToken = default)
    {
        var existing = await FindAsync(proposedPayment.CustomerId, proposedPayment.IdempotencyKey, cancellationToken);
        if (existing is not null)
            return new StoredPayment(existing, false);

        dbContext.Payments.Add(proposedPayment);
        try
        {
            await dbContext.SaveChangesAsync(cancellationToken);
            return new StoredPayment(proposedPayment, true);
        }
        catch (DbUpdateException)
        {
            // A concurrent request may have won the unique-key insert. Detach the
            // failed insert before loading the winner, then rethrow if the database
            // failure was unrelated to an idempotency race.
            dbContext.Entry(proposedPayment).State = EntityState.Detached;
            var winner = await FindAsync(proposedPayment.CustomerId, proposedPayment.IdempotencyKey, cancellationToken);
            if (winner is null)
                throw;

            return new StoredPayment(winner, false);
        }
    }

    private Task<Payment?> FindAsync(string customerId, string key, CancellationToken cancellationToken) =>
        dbContext.Payments.SingleOrDefaultAsync(
            payment => payment.CustomerId == customerId && payment.IdempotencyKey == key,
            cancellationToken);
}
