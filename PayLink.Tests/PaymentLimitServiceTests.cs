
using Microsoft.EntityFrameworkCore;
using PayLink.Domain.Entities;
using PayLink.Domain.Enums;
using PayLink.Domain.Exceptions;
using PayLink.Infrastructure.Data;
using PayLink.Infrastructure.Payments;

namespace PayLink.Tests;

public class PaymentLimitServiceTests
{
    private static async Task<(PayLinkDbContext Context, User User, Wallet Wallet)>
        CreateDatabaseAsync(bool verified = false)
    {
        var options = new DbContextOptionsBuilder<PayLinkDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options;

        var context = new PayLinkDbContext(options);

        var user = new User(
            Guid.NewGuid(),
            "Test Customer",
            "01000000000",
            $"customer-{Guid.NewGuid()}@test.com",
            "hashed-password",
            UserRole.Customer);

        if (verified)
            user.Verify();

        var wallet = new Wallet(Guid.NewGuid(), user.Id);

        context.Users.Add(user);
        context.Wallets.Add(wallet);

        await context.SaveChangesAsync();

        return (context, user, wallet);
    }

    private static Payment CreatePayment(
        Wallet wallet,
        PaymentStatus status = PaymentStatus.Completed)
    {
        var payment = new Payment(
            Guid.NewGuid(),
            Guid.NewGuid().ToString(),
            Guid.NewGuid().ToString(),
            wallet.Id,
            null,
            Guid.NewGuid(),
            "01000000000",
            100m,
            0m);

        if (status == PaymentStatus.Completed)
        {
            payment.MarkFundsHeld();
            payment.MarkSentToBiller();
            payment.MarkCompleted(null, false);
        }

        return payment;
    }

    private static void SetPaymentsAsOld(PayLinkDbContext context)
    {
        foreach (var payment in context.Payments.Local)
        {
            typeof(Payment)
                .GetProperty(nameof(Payment.CreatedAt))!
                .SetValue(payment, DateTimeOffset.UtcNow.AddMinutes(-2));
        }
    }

    [Fact]
    public async Task EnsureDailyLimitAsync_BasicUser_WithinLimit_DoesNotThrow()
    {
        var (context, user, wallet) = await CreateDatabaseAsync();

        try
        {
            context.Payments.Add(CreatePayment(wallet));
            await context.SaveChangesAsync();

            var service = new PaymentLimitService(context);

            await service.EnsureDailyLimitAsync(user.Id, 100m);
        }
        finally
        {
            await context.DisposeAsync();
        }
    }

    [Fact]
    public async Task EnsureDailyLimitAsync_BasicUser_ExceedsLimit_ThrowsException()
    {
        var (context, user, wallet) = await CreateDatabaseAsync();

        try
        {
            for (var i = 0; i < 49; i++)
                context.Payments.Add(CreatePayment(wallet));

            SetPaymentsAsOld(context);
            await context.SaveChangesAsync();

            var service = new PaymentLimitService(context);

            await Assert.ThrowsAsync<DomainValidationException>(
                () => service.EnsureDailyLimitAsync(user.Id, 200m));
        }
        finally
        {
            await context.DisposeAsync();
        }
    }

    [Fact]
    public async Task EnsureDailyLimitAsync_VerifiedUser_WithinLimit_DoesNotThrow()
    {
        var (context, user, wallet) =
            await CreateDatabaseAsync(verified: true);

        try
        {
            for (var i = 0; i < 100; i++)
                context.Payments.Add(CreatePayment(wallet));

            SetPaymentsAsOld(context);
            await context.SaveChangesAsync();

            var service = new PaymentLimitService(context);

            await service.EnsureDailyLimitAsync(user.Id, 100m);
        }
        finally
        {
            await context.DisposeAsync();
        }
    }

    [Fact]
    public async Task EnsureDailyLimitAsync_FourRecentPayments_DoesNotBlockUser()
    {
        var (context, user, wallet) = await CreateDatabaseAsync();

        try
        {
            for (var i = 0; i < 4; i++)
                context.Payments.Add(
                    CreatePayment(wallet, PaymentStatus.Initiated));

            await context.SaveChangesAsync();

            var service = new PaymentLimitService(context);

            await service.EnsureDailyLimitAsync(user.Id, 100m);

            Assert.NotEqual(UserStatus.Blocked, user.Status);
        }
        finally
        {
            await context.DisposeAsync();
        }
    }

    [Fact]
    public async Task PaymentRiskChecker_FiveRecentPayments_BlocksUserForTenMinutes()
    {
        var (context, user, wallet) = await CreateDatabaseAsync();

        try
        {
            for (var i = 0; i < 5; i++)
                context.Payments.Add(
                    CreatePayment(wallet, PaymentStatus.Initiated));

            await context.SaveChangesAsync();

            var checker = new PaymentRiskChecker(context, TimeProvider.System);
            var rejection = await checker.GetRejectionReasonAsync(user.Id);

            Assert.Contains("10 minutes", rejection);
            Assert.Equal(UserStatus.Blocked, user.Status);
            Assert.NotNull(user.BlockedUntil);

            var remaining =
                user.BlockedUntil!.Value - DateTimeOffset.UtcNow;

            Assert.True(remaining.TotalMinutes > 9);
            Assert.True(remaining.TotalMinutes <= 10);
        }
        finally
        {
            await context.DisposeAsync();
        }
    }

    [Fact]
    public async Task EnsureDailyLimitAsync_AlreadyBlockedUser_ThrowsException()
    {
        var (context, user, _) = await CreateDatabaseAsync();

        try
        {
            user.Block(
                DateTimeOffset.UtcNow.AddMinutes(10),
                "Test block");

            await context.SaveChangesAsync();

            var service = new PaymentLimitService(context);

            await Assert.ThrowsAsync<DomainException>(
                () => service.EnsureDailyLimitAsync(user.Id, 100m));
        }
        finally
        {
            await context.DisposeAsync();
        }
    }
}
