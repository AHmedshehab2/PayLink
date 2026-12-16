using PayLink.Application.Payments;
using PayLink.Domain.Payments;

namespace PayLink.Tests;

public class PaymentIdempotencyTests
{
    [Fact]
    public async Task FirstRequestCreatesPaymentAndRetryReturnsSamePayment()
    {
        var store = new InMemoryPaymentStore();
        var service = new PaymentCreationService(store);
        var request = Request();

        var first = await service.CreateOrReplayAsync(request);
        var retry = await service.CreateOrReplayAsync(request);

        Assert.Equal(PaymentCreationOutcome.Created, first.Outcome);
        Assert.Equal(PaymentCreationOutcome.Replayed, retry.Outcome);
        Assert.NotNull(first.Payment);
        Assert.Equal(first.Payment.Id, retry.Payment!.Id);
        Assert.Single(store.Payments);
    }

    [Fact]
    public async Task ReusingKeyForDifferentPaymentDetailsReturnsConflict()
    {
        var service = new PaymentCreationService(new InMemoryPaymentStore());
        var first = await service.CreateOrReplayAsync(Request());
        var changed = await service.CreateOrReplayAsync(Request(amount: 500m));

        Assert.Equal(PaymentCreationOutcome.Created, first.Outcome);
        Assert.Equal(PaymentCreationOutcome.Conflict, changed.Outcome);
        Assert.Null(changed.Payment);
    }

    [Fact]
    public async Task SameKeyForDifferentCustomersCreatesSeparatePayments()
    {
        var store = new InMemoryPaymentStore();
        var service = new PaymentCreationService(store);

        var first = await service.CreateOrReplayAsync(Request(customerId: "customer-1"));
        var second = await service.CreateOrReplayAsync(Request(customerId: "customer-2"));

        Assert.Equal(PaymentCreationOutcome.Created, first.Outcome);
        Assert.Equal(PaymentCreationOutcome.Created, second.Outcome);
        Assert.NotEqual(first.Payment!.Id, second.Payment!.Id);
        Assert.Equal(2, store.Payments.Count);
    }

    [Fact]
    public async Task ConcurrentIdenticalRequestsCreateExactlyOnePayment()
    {
        var store = new InMemoryPaymentStore();
        var service = new PaymentCreationService(store);
        var request = Request();

        var results = await Task.WhenAll(
            Enumerable.Range(0, 20).Select(_ => service.CreateOrReplayAsync(request)));

        Assert.Single(results, result => result.Outcome == PaymentCreationOutcome.Created);
        Assert.Equal(19, results.Count(result => result.Outcome == PaymentCreationOutcome.Replayed));
        Assert.Single(store.Payments);
        Assert.Single(results.Select(result => result.Payment!.Id).Distinct());
    }

    private static CreatePaymentRequest Request(string customerId = "customer-1", decimal amount = 350m) =>
        new(customerId, "request-123", "ELECTROCO", amount, 2.50m);

    private sealed class InMemoryPaymentStore : IPaymentIdempotencyStore
    {
        private readonly object _gate = new();
        private readonly Dictionary<(string CustomerId, string Key), Payment> _payments = [];

        public IReadOnlyCollection<Payment> Payments
        {
            get
            {
                lock (_gate) return _payments.Values.ToArray();
            }
        }

        public Task<StoredPayment> GetOrCreateAsync(Payment proposedPayment, CancellationToken cancellationToken = default)
        {
            cancellationToken.ThrowIfCancellationRequested();
            lock (_gate)
            {
                var key = (proposedPayment.CustomerId, proposedPayment.IdempotencyKey);
                if (_payments.TryGetValue(key, out var existing))
                    return Task.FromResult(new StoredPayment(existing, false));

                _payments.Add(key, proposedPayment);
                return Task.FromResult(new StoredPayment(proposedPayment, true));
            }
        }
    }
}
