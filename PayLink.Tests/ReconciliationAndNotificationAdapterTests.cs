using System.Text;
using System.Net;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;
using Microsoft.Extensions.Configuration;
using PayLink.Application.Auditing;
using PayLink.Application.Notifications;
using PayLink.Application.Reconciliation;
using PayLink.Domain.Entities;
using PayLink.Domain.Enums;
using PayLink.Infrastructure.Auditing;
using PayLink.Infrastructure.Data;
using PayLink.Infrastructure.Notifications;
using PayLink.Infrastructure.Reconciliation;

namespace PayLink.Tests;

public sealed class ReconciliationAndNotificationAdapterTests
{
    [Fact]
    public async Task CsvParser_ParsesColumnsIndependentOfTheirOrderAndQuotedValues()
    {
        const string csv = "status,amount,reference\n\"SUCCESS\",125.50,\"TX-001\"\n";
        await using var stream = new MemoryStream(Encoding.UTF8.GetBytes(csv));

        var entries = await new SettlementCsvParser().ParseAsync(stream);

        var entry = Assert.Single(entries);
        Assert.Equal("TX-001", entry.BillerTransactionReference);
        Assert.Equal("SUCCESS", entry.Status);
        Assert.Equal(125.50m, entry.BillAmount);
    }

    [Fact]
    public async Task NotificationRepository_ReturnsPendingAndPersistsSentStatus()
    {
        await using var context = CreateContext();
        var notification = CreateNotification();
        context.Notifications.Add(notification);
        await context.SaveChangesAsync();
        var repository = new EfNotificationRepository(context);

        var ids = await repository.GetDispatchableNotificationIdsAsync(100);
        var tracked = await repository.GetForDispatchAsync(notification.Id);
        tracked!.MarkSent();
        await repository.SaveAsync(tracked);

        Assert.Contains(notification.Id, ids);
        Assert.Equal(NotificationStatus.Sent, (await context.Notifications.FindAsync(notification.Id))!.Status);
    }

    [Fact]
    public async Task HttpNotificationSender_UsesConfiguredEndpointAndIdempotencyKey()
    {
        var notification = CreateNotification();
        var handler = new RecordingHttpHandler();
        using var httpClient = new HttpClient(handler);
        var configuration = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["Notifications:Sms:Endpoint"] = "https://provider.test/send",
                ["Notifications:Sms:ApiKey"] = "test-key"
            })
            .Build();
        var sender = new HttpNotificationSender(configuration, httpClient);

        await sender.SendAsync(notification);

        Assert.Equal("https://provider.test/send", handler.RequestUri!.ToString());
        Assert.Equal(notification.Id.ToString("N"), handler.IdempotencyKey);
        Assert.Equal("test-key", handler.ApiKey);
        Assert.Contains(notification.Recipient, handler.Body);
    }

    [Fact]
    public async Task AuditRepository_AppendsRecordToDatabase()
    {
        await using var context = CreateContext();
        var repository = new EfAuditLogRepository(context);
        var auditLog = new AuditLog(
            Guid.NewGuid(), null, AuditActorType.System, "PaymentCompleted", "Payment",
            Guid.NewGuid().ToString(), "Biller confirmed payment.");

        await repository.AddAsync(auditLog);

        Assert.Equal(auditLog.Id, (await context.AuditLogs.SingleAsync()).Id);
    }

    [Fact]
    public async Task ReconciliationRepository_SavesSettlementAndGroupsDailyTotals()
    {
        await using var context = CreateContext();
        var biller = new Biller(Guid.NewGuid(), "POWER", "Power Co", BillerCategory.Electricity, "Mock", "http://localhost");
        var paymentDate = DateOnly.FromDateTime(DateTime.UtcNow);
        var service = new BillerService(
            Guid.NewGuid(), biller.Id, "ELECTRICITY", "Electricity", "[]",
            5m, 10_000m, FeeType.Fixed, 2.5m);
        var customer = new User(Guid.NewGuid(), "Test Customer", "01000000000",
            $"customer-{Guid.NewGuid():N}@test.com", "hashed-password", UserRole.Customer);
        var wallet = new Wallet(Guid.NewGuid(), customer.Id);
        var completed = CreatePayment(wallet.Id, service.Id);
        completed.MarkFundsHeld();
        completed.MarkSentToBiller();
        completed.MarkCompleted("TX-COMPLETE", false);
        var failed = CreatePayment(wallet.Id, service.Id);
        failed.MarkFundsHeld();
        failed.MarkSentToBiller();
        failed.MarkFailed("Biller refused payment");
        failed.MarkRefunded();
        context.Users.Add(customer);
        context.Wallets.Add(wallet);
        context.Billers.Add(biller);
        context.BillerServices.Add(service);
        context.Payments.AddRange(completed, failed);
        await context.SaveChangesAsync();
        var repository = new EfReconciliationRepository(context);
        var settlement = new SettlementFile(
            Guid.NewGuid(), biller.Id, paymentDate, "settlement.csv", 0);
        settlement.MarkReconciled();

        await repository.SaveReportAsync(settlement, []);
        var totals = await repository.GetDailyTotalsAsync(paymentDate);

        Assert.NotNull(await context.SettlementFiles.FindAsync(settlement.Id));
        var total = Assert.Single(totals);
        Assert.Equal(biller.Id, total.BillerId);
        Assert.Equal(2, total.PaymentCount);
        Assert.Equal(2.5m, total.Fees);
        Assert.Equal(1, total.FailureCount);
    }

    private static Notification CreateNotification() => new(
        Guid.NewGuid(), null, Guid.NewGuid(), NotificationChannel.Sms,
        "PAYMENT_COMPLETED", "01000000000", "Payment completed.");

    private static Payment CreatePayment(Guid walletId, Guid serviceId) => new(
        Guid.NewGuid(), $"PAY-{Guid.NewGuid():N}", $"IDEMP-{Guid.NewGuid():N}",
        walletId, null, serviceId, "account-1", 100m, 2.5m);

    private static PayLinkDbContext CreateContext()
    {
        var options = new DbContextOptionsBuilder<PayLinkDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .ConfigureWarnings(warnings => warnings.Ignore(InMemoryEventId.TransactionIgnoredWarning))
            .Options;
        return new PayLinkDbContext(options);
    }

    private sealed class RecordingHttpHandler : HttpMessageHandler
    {
        public Uri? RequestUri { get; private set; }
        public string? IdempotencyKey { get; private set; }
        public string? ApiKey { get; private set; }
        public string Body { get; private set; } = string.Empty;

        protected override async Task<HttpResponseMessage> SendAsync(
            HttpRequestMessage request,
            CancellationToken cancellationToken)
        {
            RequestUri = request.RequestUri;
            IdempotencyKey = request.Headers.GetValues("Idempotency-Key").Single();
            ApiKey = request.Headers.GetValues("X-Api-Key").Single();
            Body = await request.Content!.ReadAsStringAsync(cancellationToken);
            return new HttpResponseMessage(HttpStatusCode.Accepted);
        }
    }
}
