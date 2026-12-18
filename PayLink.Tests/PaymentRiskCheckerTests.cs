using Microsoft.EntityFrameworkCore;
using PayLink.Domain.Entities;
using PayLink.Domain.Enums;
using PayLink.Infrastructure.Data;
using PayLink.Infrastructure.Payments;

namespace PayLink.Tests;

public sealed class PaymentRiskCheckerTests
{
    [Fact]
    public async Task SixthAttemptWithinSixtySecondsBlocksCustomerForTenMinutes()
    {
        await using var context = CreateContext();
        var now = DateTimeOffset.UtcNow;
        var customer = CreateCustomer();
        var wallet = new Wallet(Guid.NewGuid(), customer.Id);
        context.Users.Add(customer);
        context.Wallets.Add(wallet);
        for (var index = 0; index < 5; index++)
            context.Payments.Add(CreateRecentPayment(wallet.Id, now.AddSeconds(-index * 8)));
        await context.SaveChangesAsync();

        var checker = new PaymentRiskChecker(context, new FixedTimeProvider(now));
        var rejection = await checker.GetRejectionReasonAsync(customer.Id);

        Assert.Contains("10 minutes", rejection);
        Assert.True(customer.IsBlockedAt(now));
        Assert.Equal(now.AddMinutes(10), customer.BlockedUntil);
    }

    [Fact]
    public async Task FewerThanFiveRecentAttemptsDoesNotBlockCustomer()
    {
        await using var context = CreateContext();
        var now = DateTimeOffset.UtcNow;
        var customer = CreateCustomer();
        var wallet = new Wallet(Guid.NewGuid(), customer.Id);
        context.Users.Add(customer);
        context.Wallets.Add(wallet);
        for (var index = 0; index < 4; index++)
            context.Payments.Add(CreateRecentPayment(wallet.Id, now.AddSeconds(-index * 8)));
        await context.SaveChangesAsync();

        var checker = new PaymentRiskChecker(context, new FixedTimeProvider(now));

        Assert.Null(await checker.GetRejectionReasonAsync(customer.Id));
        Assert.False(customer.IsBlockedAt(now));
    }

    [Fact]
    public async Task ExpiredTenMinuteBlockAllowsCustomerToTryAgain()
    {
        await using var context = CreateContext();
        var blockedAt = DateTimeOffset.UtcNow.AddMinutes(-11);
        var customer = CreateCustomer();
        customer.Block(blockedAt.AddMinutes(10), "Exceeded payment velocity limit.");
        context.Users.Add(customer);
        await context.SaveChangesAsync();

        var checker = new PaymentRiskChecker(context, new FixedTimeProvider(DateTimeOffset.UtcNow));

        Assert.Null(await checker.GetRejectionReasonAsync(customer.Id));
        Assert.False(customer.IsBlockedAt(DateTimeOffset.UtcNow));
    }

    private static PayLinkDbContext CreateContext()
    {
        var options = new DbContextOptionsBuilder<PayLinkDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options;
        return new PayLinkDbContext(options);
    }

    private static User CreateCustomer() => new(
        Guid.NewGuid(), "Test Customer", "01000000000",
        $"customer-{Guid.NewGuid():N}@test.com", "hashed-password", UserRole.Customer);

    private static Payment CreateRecentPayment(Guid walletId, DateTimeOffset createdAt)
    {
        var payment = new Payment(
            Guid.NewGuid(), $"PAY-{Guid.NewGuid():N}", $"IDEMP-{Guid.NewGuid():N}",
            walletId, null, Guid.NewGuid(), "account-1", 100m, 2m);
        typeof(Payment).GetProperty(nameof(Payment.CreatedAt))!.SetValue(payment, createdAt);
        return payment;
    }

    private sealed class FixedTimeProvider(DateTimeOffset now) : TimeProvider
    {
        public override DateTimeOffset GetUtcNow() => now;
    }
}
