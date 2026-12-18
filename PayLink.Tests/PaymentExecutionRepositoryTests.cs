
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using PayLink.Application.Payments;
using PayLink.Domain.Entities;
using PayLink.Domain.Enums;
using PayLink.Infrastructure.Data;
using PayLink.Infrastructure.Payments;

namespace PayLink.Tests;

public class PaymentExecutionRepositoryTests
{
    [Fact]
    public async Task ExecuteAsync_WhenGatewaySucceeds_ShouldCompletePaymentAndCaptureFunds()
    {
        await using var connection =
            new SqliteConnection("Data Source=:memory:");

        await connection.OpenAsync();

        var options = new DbContextOptionsBuilder<PayLinkDbContext>()
            .UseSqlite(connection)
            .EnableSensitiveDataLogging()
            .LogTo(Console.WriteLine)
            .Options;

        await using var db = new PayLinkDbContext(options);

        await db.Database.EnsureCreatedAsync();

        var customerId = Guid.NewGuid();
        var walletId = Guid.NewGuid();
        var billerId = Guid.NewGuid();
        var serviceId = Guid.NewGuid();

        var customer = new User(
            customerId,
            "Test Customer",
            "01000000000",
            "customer@test.com",
            "hashed-password",
            UserRole.Customer);

        var wallet = new Wallet(walletId, customerId);

        wallet.TopUp(
            500m,
            TopUpMethod.Card,
            "TEST-TOPUP");

        var biller = new Biller(
            billerId,
            "TEST001",
            "Test Electricity",
            BillerCategory.Electricity,
            "Simulated",
            "https://example.com");

        var service = new BillerService(
            serviceId,
            billerId,
            "ELEC",
            "Electricity",
            "[]",
            5m,
            10000m,
            FeeType.Fixed,
            2.50m);

        db.Users.Add(customer);
        db.Wallets.Add(wallet);
        db.Billers.Add(biller);
        db.BillerServices.Add(service);

        await db.SaveChangesAsync();

        var gateway = new FakeBillerPaymentGateway(
            new BillerPaymentResult(
                BillerPaymentOutcome.Succeeded,
                "BILLER-TX-001",
                null));

        var repository = new EfPaymentExecutionRepository(db, gateway);

        var command = new CreatePaymentCommand(
            walletId,
            null,
            serviceId,
            "123456789",
            100m,
            "IDEMPOTENCY-001");

        var result = await repository.ExecuteAsync(
            command,
            2.50m,
            false,
            CancellationToken.None);

        Assert.Equal("Completed", result.Status);
        Assert.Equal(100m, result.BillAmount);
        Assert.Equal(2.50m, result.ServiceFee);
        Assert.Equal(102.50m, result.TotalAmount);
        Assert.Equal("BILLER-TX-001", result.BillerTxRef);
        Assert.Equal(1, gateway.CallCount);

        var savedWallet = await db.Wallets
            .Include(x => x.LedgerEntries)
            .Include(x => x.Holds)
            .FirstAsync(x => x.Id == walletId);

        Assert.Equal(397.50m, savedWallet.GetAvailableBalance());
        Assert.Equal(0m, savedWallet.GetHeldBalance());

        var savedPayment = await db.Payments
            .Include(x => x.StateHistory)
            .FirstAsync(x => x.Id == result.PaymentId);

        Assert.Equal(PaymentStatus.Completed, savedPayment.Status);

        Assert.Contains(
            savedWallet.Holds,
            x => x.PaymentId == result.PaymentId &&
                 x.Status == HoldStatus.Captured);

        Assert.Contains(
            savedPayment.StateHistory,
            x => x.EventName == "PaymentCompleted");
    }
}

internal sealed class FakeBillerPaymentGateway : IBillerPaymentGateway
{
    private readonly BillerPaymentResult _result;

    public int CallCount { get; private set; }

    public FakeBillerPaymentGateway(BillerPaymentResult result)
    {
        _result = result;
    }

    public Task<BillerPaymentResult> PayAsync(
        Guid billerServiceId,
        string accountIdentifier,
        decimal amount,
        CancellationToken cancellationToken)
    {
        CallCount++;

        return Task.FromResult(_result);
    }
}
