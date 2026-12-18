using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using PayLink.API.Endpoints;
using PayLink.Application.Accounts;
using PayLink.Application.Accounts.DTOs;
using PayLink.Application.Billers;
using PayLink.Application.Billers.DTOs;
using PayLink.Application.Payments;
using PayLink.Application.Refunds.DTOs;
using PayLink.Application.Wallets.DTOs;
using PayLink.Domain.Entities;
using PayLink.Domain.Enums;
using PayLink.Infrastructure.Data;

namespace PayLink.Tests;

public sealed class PayLinkApiFactory : WebApplicationFactory<Program>
{
    private readonly string _databaseName = $"PayLinkHttpTests-{Guid.NewGuid()}";

    public Guid AdminId { get; } = Guid.NewGuid();
    public Guid SupportId { get; } = Guid.NewGuid();
    public Guid AgentId { get; } = Guid.NewGuid();
    public Guid ElectroBillerId { get; } = Guid.NewGuid();
    public Guid ElectroServiceId { get; } = Guid.NewGuid();

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment("Development");

        builder.ConfigureServices(services =>
        {
            var toRemove = services
                .Where(d =>
                    d.ServiceType == typeof(DbContextOptions<PayLinkDbContext>) ||
                    d.ServiceType == typeof(DbContextOptions) ||
                    (d.ServiceType.IsGenericType &&
                     d.ServiceType.GenericTypeArguments.Length == 1 &&
                     d.ServiceType.GenericTypeArguments[0] == typeof(PayLinkDbContext) &&
                     d.ServiceType != typeof(PayLinkDbContext)))
                .ToList();

            foreach (var descriptor in toRemove)
                services.Remove(descriptor);

            services.RemoveAll<DbContextOptions<PayLinkDbContext>>();

            services.AddDbContext<PayLinkDbContext>(options =>
                options.UseInMemoryDatabase(_databaseName)
                    .ConfigureWarnings(w => w.Ignore(InMemoryEventId.TransactionIgnoredWarning)));
        });
    }

    public async Task SeedAsync()
    {
        using var scope = Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<PayLinkDbContext>();
        var hasher = scope.ServiceProvider.GetRequiredService<IPasswordHasher>();

        if (await db.Users.AnyAsync())
            return;

        var passwordHash = hasher.HashPassword("StrongPass123!");

        var admin = new User(AdminId, "System Admin", "01000000001", "admin@paylink.test", passwordHash, UserRole.Admin);
        var support = new User(SupportId, "Support Agent", "01000000002", "support@paylink.test", passwordHash, UserRole.Support);
        var agent = new User(AgentId, "Shop Agent", "01000000003", "agent@paylink.test", passwordHash, UserRole.Agent);
        var agentWallet = new Wallet(Guid.NewGuid(), AgentId);

        var biller = new Biller(
            ElectroBillerId,
            "ELECTRO",
            "ElectroCo",
            BillerCategory.Electricity,
            "ElectroCoAdapter",
            "https://electro.mock");

        var service = new BillerService(
            ElectroServiceId,
            ElectroBillerId,
            "ELEC-BILL",
            "Electricity Bill",
            "[{\"name\":\"meterNumber\",\"type\":\"string\"}]",
            5m,
            10000m,
            FeeType.Fixed,
            2.50m);

        var config = new SystemConfig("DailyLimitBasic", "5000", "decimal", "Basic account daily limit");

        db.Users.AddRange(admin, support, agent);
        db.Wallets.Add(agentWallet);
        db.Billers.Add(biller);
        db.BillerServices.Add(service);
        db.SystemConfigs.Add(config);

        await db.SaveChangesAsync();
    }
}

public sealed class ApiRequestFlowTests : IAsyncLifetime
{
    private readonly PayLinkApiFactory _factory = new();
    private HttpClient _client = null!;

    public async Task InitializeAsync()
    {
        await _factory.SeedAsync();
        _client = _factory.CreateClient();
    }

    public async Task DisposeAsync()
    {
        _client.Dispose();
        await _factory.DisposeAsync();
    }

    private async Task<AuthResponseDto> RegisterAndLoginCustomerAsync(string suffix)
    {
        var email = $"customer-{suffix}@paylink.test";
        var phone = $"011{Guid.NewGuid().ToString("N")[..8]}";

        using var regResp = await _client.PostAsJsonAsync(
            "/api/auth/register",
            new RegisterCustomerCommand($"Customer {suffix}", phone, email, "CustomerPass123!"));

        Assert.Equal(HttpStatusCode.Created, regResp.StatusCode);

        using var loginResp = await _client.PostAsJsonAsync(
            "/api/auth/login",
            new LoginCommand(email, "CustomerPass123!"));

        Assert.Equal(HttpStatusCode.OK, loginResp.StatusCode);
        var auth = await loginResp.Content.ReadFromJsonAsync<AuthResponseDto>();
        Assert.NotNull(auth);
        Assert.False(string.IsNullOrWhiteSpace(auth!.AccessToken));
        return auth;
    }

    private async Task<AuthResponseDto> LoginAsAsync(string email)
    {
        using var resp = await _client.PostAsJsonAsync(
            "/api/auth/login",
            new LoginCommand(email, "StrongPass123!"));

        Assert.Equal(HttpStatusCode.OK, resp.StatusCode);
        var auth = await resp.Content.ReadFromJsonAsync<AuthResponseDto>();
        Assert.NotNull(auth);
        return auth!;
    }

    private void SetBearer(string? token)
    {
        _client.DefaultRequestHeaders.Authorization = string.IsNullOrWhiteSpace(token)
            ? null
            : new AuthenticationHeaderValue("Bearer", token);
    }

    [Fact]
    public async Task RegisterAndLogin_CustomerFlow_ReturnsJwtAndProfile()
    {
        var auth = await RegisterAndLoginCustomerAsync("flow1");

        SetBearer(auth.AccessToken);
        using var meResp = await _client.GetAsync("/api/auth/me");
        Assert.Equal(HttpStatusCode.OK, meResp.StatusCode);

        var profile = await meResp.Content.ReadFromJsonAsync<UserProfileDto>();
        Assert.NotNull(profile);
        Assert.Equal(auth.UserId, profile!.UserId);
        Assert.Equal(UserRole.Customer, profile.Role);
        Assert.Equal(VerificationLevel.Basic, profile.VerificationLevel);
        Assert.Equal(5000m, profile.DailyLimitEgp);
    }

    [Fact]
    public async Task UnauthenticatedAndUnauthorizedRequests_Return401And403()
    {
        SetBearer(null);
        using var unauthWallet = await _client.GetAsync("/api/wallet");
        Assert.Equal(HttpStatusCode.Unauthorized, unauthWallet.StatusCode);

        var customer = await RegisterAndLoginCustomerAsync("authz");
        SetBearer(customer.AccessToken);

        using var forbiddenAdminBiller = await _client.PostAsJsonAsync(
            "/api/billers",
            new CreateBillerRequest("WATER", "AquaCo", BillerCategory.Water, "AquaAdapter", "https://aqua.mock"));
        Assert.Equal(HttpStatusCode.Forbidden, forbiddenAdminBiller.StatusCode);

        using var forbiddenVerify = await _client.PostAsync($"/api/accounts/{customer.UserId}/verify", null);
        Assert.Equal(HttpStatusCode.Forbidden, forbiddenVerify.StatusCode);

        var support = await LoginAsAsync("support@paylink.test");
        SetBearer(support.AccessToken);

        using var forbiddenConfig = await _client.PutAsJsonAsync(
            "/api/admin/configs/DailyLimitBasic",
            new UpdateSystemConfigRequest("6000"));
        Assert.Equal(HttpStatusCode.Forbidden, forbiddenConfig.StatusCode);
    }

    [Fact]
    public async Task CustomerTopUpInquiryAndPayBill_WithIdempotency_FullHttpFlow()
    {
        var customer = await RegisterAndLoginCustomerAsync("pay1");
        SetBearer(customer.AccessToken);

        using var topUpResp = await _client.PostAsJsonAsync(
            "/api/wallet/topups/card",
            new TopUpCardRequest(500m));
        Assert.Equal(HttpStatusCode.Created, topUpResp.StatusCode);

        using var billersResp = await _client.GetAsync("/api/billers");
        Assert.Equal(HttpStatusCode.OK, billersResp.StatusCode);
        var billers = await billersResp.Content.ReadFromJsonAsync<List<BillerCatalogDto>>();
        Assert.NotNull(billers);
        Assert.Single(billers!);

        using var inquiryResp = await _client.PostAsJsonAsync(
            $"/api/billers/services/{_factory.ElectroServiceId}/inquiry",
            new BillInquiryRequest("MTR-1001", 100m));
        Assert.Equal(HttpStatusCode.OK, inquiryResp.StatusCode);
        var inquiry = await inquiryResp.Content.ReadFromJsonAsync<PayLink.Application.Billers.BillInquiryDto>();
        Assert.NotNull(inquiry);
        Assert.Equal(2.50m, inquiry!.ServiceFee);
        Assert.Equal(102.50m, inquiry.TotalAmount);

        var paymentReq = new CreatePaymentRequest(
            customer.WalletId!.Value,
            _factory.ElectroServiceId,
            "MTR-1001",
            100m,
            "idem-http-001");

        using var payResp1 = await _client.PostAsJsonAsync("/api/payments", paymentReq);
        Assert.Equal(HttpStatusCode.OK, payResp1.StatusCode);
        var payment1 = await payResp1.Content.ReadFromJsonAsync<CreatePaymentResult>();
        Assert.NotNull(payment1);
        Assert.Equal("Completed", payment1!.Status);
        Assert.Equal(102.50m, payment1.TotalAmount);

        using var payResp2 = await _client.PostAsJsonAsync("/api/payments", paymentReq);
        Assert.Equal(HttpStatusCode.OK, payResp2.StatusCode);
        var payment2 = await payResp2.Content.ReadFromJsonAsync<CreatePaymentResult>();
        Assert.NotNull(payment2);
        Assert.Equal(payment1.PaymentId, payment2!.PaymentId);

        using var summaryResp = await _client.GetAsync("/api/wallet");
        var summary = await summaryResp.Content.ReadFromJsonAsync<WalletSummaryDto>();
        Assert.NotNull(summary);
        Assert.Equal(397.50m, summary!.AvailableBalance);
        Assert.Equal(0m, summary.HeldBalance);

        using var detailsResp = await _client.GetAsync($"/api/payments/{payment1.Reference}");
        Assert.Equal(HttpStatusCode.OK, detailsResp.StatusCode);
        var details = await detailsResp.Content.ReadFromJsonAsync<PaymentDetailsDto>();
        Assert.NotNull(details);
        Assert.Equal(PaymentStatus.Completed, details!.Status);
        Assert.True(details.History.Count >= 4);

        using var historyResp = await _client.GetAsync("/api/wallet/history");
        Assert.Equal(HttpStatusCode.OK, historyResp.StatusCode);
        var entries = await historyResp.Content.ReadFromJsonAsync<List<LedgerEntryDto>>();
        Assert.NotNull(entries);
        Assert.NotEmpty(entries!);
    }

    [Fact]
    public async Task CustomerCannotPayFromAnotherCustomersWallet_Returns403()
    {
        var customerA = await RegisterAndLoginCustomerAsync("ownerA");
        var customerB = await RegisterAndLoginCustomerAsync("ownerB");

        SetBearer(customerB.AccessToken);
        using var resp = await _client.PostAsJsonAsync(
            "/api/payments",
            new CreatePaymentRequest(
                customerA.WalletId!.Value,
                _factory.ElectroServiceId,
                "MTR-9999",
                50m,
                "idem-cross-wallet"));

        Assert.Equal(HttpStatusCode.Forbidden, resp.StatusCode);
    }

    [Fact]
    public async Task AgentCashTopUpAndAgentPayment_CreditsCommission()
    {
        var customer = await RegisterAndLoginCustomerAsync("agentcust");
        var agent = await LoginAsAsync("agent@paylink.test");

        SetBearer(agent.AccessToken);
        using var cashResp = await _client.PostAsJsonAsync(
            "/api/wallet/topups/agent-cash",
            new AgentCashTopUpRequest(customer.UserId, 300m, "CASH-RCPT-1"));
        Assert.Equal(HttpStatusCode.Created, cashResp.StatusCode);

        using var payResp = await _client.PostAsJsonAsync(
            "/api/payments",
            new CreatePaymentRequest(
                customer.WalletId!.Value,
                _factory.ElectroServiceId,
                "MTR-2002",
                100m,
                "idem-agent-pay-1"));
        Assert.Equal(HttpStatusCode.OK, payResp.StatusCode);

        var payment = await payResp.Content.ReadFromJsonAsync<CreatePaymentResult>();
        Assert.NotNull(payment);
        Assert.Equal("Completed", payment!.Status);
        Assert.Equal(1.00m, payment.AgentCommission);
    }

    [Fact]
    public async Task RefundRequestAndSupportApproval_CreditsWalletAndLogsAudit()
    {
        var customer = await RegisterAndLoginCustomerAsync("refund");
        SetBearer(customer.AccessToken);

        await _client.PostAsJsonAsync("/api/wallet/topups/card", new TopUpCardRequest(300m));

        using var payResp = await _client.PostAsJsonAsync(
            "/api/payments",
            new CreatePaymentRequest(
                customer.WalletId!.Value,
                _factory.ElectroServiceId,
                "MTR-3003",
                100m,
                "idem-refund-1"));
        var payment = await payResp.Content.ReadFromJsonAsync<CreatePaymentResult>();
        Assert.NotNull(payment);

        using var reqRefundResp = await _client.PostAsJsonAsync(
            $"/api/payments/{payment!.PaymentId}/refund-requests",
            new RequestRefundRequest("Paid wrong meter number"));
        Assert.Equal(HttpStatusCode.Created, reqRefundResp.StatusCode);
        var refundReq = await reqRefundResp.Content.ReadFromJsonAsync<RefundRequestDto>();
        Assert.NotNull(refundReq);
        Assert.Equal(RefundStatus.Pending, refundReq!.Status);

        var support = await LoginAsAsync("support@paylink.test");
        SetBearer(support.AccessToken);

        using var approveResp = await _client.PostAsync(
            $"/api/refund-requests/{refundReq.Id}/approve",
            null);
        Assert.Equal(HttpStatusCode.OK, approveResp.StatusCode);
        var decided = await approveResp.Content.ReadFromJsonAsync<RefundRequestDto>();
        Assert.NotNull(decided);
        Assert.Equal(RefundStatus.Approved, decided!.Status);

        SetBearer(customer.AccessToken);
        using var walletResp = await _client.GetAsync("/api/wallet");
        var summary = await walletResp.Content.ReadFromJsonAsync<WalletSummaryDto>();
        Assert.NotNull(summary);
        Assert.Equal(300m, summary!.AvailableBalance);
    }

    [Fact]
    public async Task AdminAndSupportOperations_VerifyBlockConfigAndDailyTotals()
    {
        var customer = await RegisterAndLoginCustomerAsync("ops");

        var support = await LoginAsAsync("support@paylink.test");
        SetBearer(support.AccessToken);

        using var verifyResp = await _client.PostAsync($"/api/accounts/{customer.UserId}/verify", null);
        Assert.Equal(HttpStatusCode.OK, verifyResp.StatusCode);

        using var blockResp = await _client.PostAsJsonAsync(
            $"/api/accounts/{customer.UserId}/block",
            new BlockUserRequest("Suspicious activity"));
        Assert.Equal(HttpStatusCode.OK, blockResp.StatusCode);

        SetBearer(null);
        using var blockedLogin = await _client.PostAsJsonAsync(
            "/api/auth/login",
            new LoginCommand(customer.Email, "CustomerPass123!"));
        Assert.Equal(HttpStatusCode.Forbidden, blockedLogin.StatusCode);

        SetBearer(support.AccessToken);
        using var unblockResp = await _client.PostAsJsonAsync(
            $"/api/accounts/{customer.UserId}/unblock",
            new UnblockUserRequest("Verified by support"));
        Assert.Equal(HttpStatusCode.OK, unblockResp.StatusCode);

        var admin = await LoginAsAsync("admin@paylink.test");
        SetBearer(admin.AccessToken);

        using var createBillerResp = await _client.PostAsJsonAsync(
            "/api/billers",
            new CreateBillerRequest("NETCO", "NetCo", BillerCategory.Internet, "NetCoAdapter", "https://netco.mock"));
        Assert.Equal(HttpStatusCode.Created, createBillerResp.StatusCode);

        using var configResp = await _client.PutAsJsonAsync(
            "/api/admin/configs/DailyLimitBasic",
            new UpdateSystemConfigRequest("5500"));
        Assert.Equal(HttpStatusCode.OK, configResp.StatusCode);

        using var totalsResp = await _client.GetAsync("/api/admin/reports/daily-totals");
        Assert.Equal(HttpStatusCode.OK, totalsResp.StatusCode);

        using var auditResp = await _client.GetAsync("/api/admin/audit-logs");
        Assert.Equal(HttpStatusCode.OK, auditResp.StatusCode);
    }
}
