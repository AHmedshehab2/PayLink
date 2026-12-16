using System.Net;
using System.Net.Http.Json;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using PayLink.Application.Payments;
using PayLink.Domain.Payments;

namespace PayLink.Tests;

public class PaymentIdempotencyApiTests : IClassFixture<PaymentApiFactory>
{
    private readonly HttpClient _client;

    public PaymentIdempotencyApiTests(PaymentApiFactory factory) => _client = factory.CreateClient();

    [Fact]
    public async Task IdenticalHttpRetryReturnsOriginalPayment()
    {
        var key = $"retry-{Guid.NewGuid()}";
        using var first = await PostPaymentAsync(350m, key);
        using var retry = await PostPaymentAsync(350m, key);

        Assert.Equal(HttpStatusCode.Created, first.StatusCode);
        Assert.Equal(HttpStatusCode.OK, retry.StatusCode);
        var firstBody = await first.Content.ReadFromJsonAsync<PaymentResponse>();
        var retryBody = await retry.Content.ReadFromJsonAsync<PaymentResponse>();
        Assert.NotNull(firstBody);
        Assert.NotNull(retryBody);
        Assert.Equal(firstBody.Id, retryBody.Id);
        Assert.False(firstBody.Replayed);
        Assert.True(retryBody.Replayed);
    }

    [Fact]
    public async Task ReusingHttpKeyForDifferentDetailsReturnsConflict()
    {
        var key = $"conflict-{Guid.NewGuid()}";
        using var first = await PostPaymentAsync(350m, key);
        using var changed = await PostPaymentAsync(351m, key);

        Assert.Equal(HttpStatusCode.Created, first.StatusCode);
        Assert.Equal(HttpStatusCode.Conflict, changed.StatusCode);
    }

    [Fact]
    public async Task MissingIdempotencyHeaderReturnsBadRequest()
    {
        using var response = await _client.PostAsJsonAsync("/payments", new
        {
            customerId = "customer-http",
            billerCode = "ELECTROCO",
            billAmount = 350m,
            fee = 2.50m
        });

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    private Task<HttpResponseMessage> PostPaymentAsync(decimal amount, string key)
    {
        var request = new HttpRequestMessage(HttpMethod.Post, "/payments")
        {
            Content = JsonContent.Create(new
            {
                customerId = "customer-http",
                billerCode = "ELECTROCO",
                billAmount = amount,
                fee = 2.50m
            })
        };
        request.Headers.Add("Idempotency-Key", key);
        return _client.SendAsync(request);
    }

    private sealed record PaymentResponse(Guid Id, bool Replayed);
}

public sealed class PaymentApiFactory : WebApplicationFactory<Program>
{
    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.ConfigureTestServices(services =>
        {
            services.RemoveAll<IPaymentIdempotencyStore>();
            services.AddSingleton<IPaymentIdempotencyStore, ApiTestPaymentStore>();
        });
    }

    private sealed class ApiTestPaymentStore : IPaymentIdempotencyStore
    {
        private readonly object _gate = new();
        private readonly Dictionary<(string CustomerId, string Key), Payment> _payments = [];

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
