using PayLink.Application.Accounts;
using PayLink.Application.Billers;
using PayLink.Application.Billers.DTOs;
using PayLink.Application.Common.Exceptions;
using PayLink.Application.Payments;
using PayLink.Application.Refunds;
using PayLink.Application.Wallets;
using PayLink.Domain.Entities;
using PayLink.Domain.Enums;

namespace PayLink.Tests;

public sealed class Phase3WorkflowTests
{
    [Fact]
    public async Task RegisterCustomer_NormalizesEmailAndCreatesInitialWallet()
    {
        var repository = new UserRepositoryFake();
        var handler = new RegisterCustomerHandler(repository, new PasswordHasherFake());

        var result = await handler.HandleAsync(new RegisterCustomerCommand(
            "  Test Customer ", " 01000000000 ", " TEST@EXAMPLE.COM ", "password"));

        Assert.Equal("test@example.com", result.Email);
        Assert.NotEqual(Guid.Empty, result.WalletId);
        Assert.Equal(UserRole.Customer, repository.AddedCustomer!.Role);
        Assert.Equal(repository.AddedCustomer!.Id, repository.AddedWallet!.UserId);
    }

    [Fact]
    public async Task RegisterCustomer_RejectsDuplicateEmailOrPhone()
    {
        var handler = new RegisterCustomerHandler(new UserRepositoryFake { Exists = true }, new PasswordHasherFake());

        await Assert.ThrowsAsync<ApplicationConflictException>(() => handler.HandleAsync(
            new RegisterCustomerCommand("Test Customer", "01000000000", "test@example.com", "password")));
    }

    [Fact]
    public async Task VerifyCustomer_ActiveSupportCanUpgradeBasicCustomer()
    {
        var customer = CreateCustomer();
        var support = new User(Guid.NewGuid(), "Support Staff", "01000000001",
            $"support-{Guid.NewGuid():N}@test.com", "hashed-password", UserRole.Support);
        var repository = new UserRepositoryFake();
        repository.Users[customer.Id] = customer;
        repository.Users[support.Id] = support;
        var handler = new VerifyCustomerHandler(repository);

        var result = await handler.HandleAsync(new VerifyCustomerCommand(customer.Id, support.Id));

        Assert.Equal(VerificationLevel.Verified, result.VerificationLevel);
        Assert.Equal(VerificationLevel.Verified, customer.VerificationLevel);
        Assert.Equal("CustomerVerified", repository.SavedAuditLog!.Action);
    }

    [Fact]
    public async Task WalletSummary_ReturnsLedgerDerivedAvailableAndHeldBalances()
    {
        var userId = Guid.NewGuid();
        var wallet = new Wallet(Guid.NewGuid(), userId);
        wallet.TopUp(250m, TopUpMethod.AgentCash, "CASH-1", Guid.NewGuid());
        wallet.PlaceHold(Guid.NewGuid(), 70m, "PAY-1");
        var handler = new GetWalletSummaryHandler(new WalletReadRepositoryFake(wallet));

        var result = await handler.HandleAsync(new GetWalletSummaryQuery(userId));

        Assert.Equal(180m, result.AvailableBalance);
        Assert.Equal(70m, result.HeldBalance);
    }

    [Fact]
    public async Task WalletHistory_RejectsPageSizeOverMaximum()
    {
        var handler = new GetWalletHistoryHandler(new WalletReadRepositoryFake(new Wallet(Guid.NewGuid(), Guid.NewGuid())));

        await Assert.ThrowsAsync<ApplicationValidationException>(() =>
            handler.HandleAsync(new GetWalletHistoryQuery(Guid.NewGuid(), PageSize: 101)));
    }

    [Fact]
    public async Task WalletTopUp_CardChargeCreditsWallet()
    {
        var customer = CreateCustomer();
        var wallet = new Wallet(Guid.NewGuid(), customer.Id);
        var users = new UserRepositoryFake();
        users.Users[customer.Id] = customer;
        var walletRepository = new WalletTopUpRepositoryFake(wallet);
        var handler = new TopUpWalletHandler(walletRepository, new CardProcessorFake(), users);

        var result = await handler.HandleAsync(new TopUpWalletCommand(
            customer.Id, customer.Id, 300m, TopUpMethod.Card));

        Assert.Equal(300m, wallet.GetAvailableBalance());
        Assert.Equal(300m, result.Amount);
        Assert.Same(wallet, walletRepository.SavedWallet);
        Assert.Equal("WalletToppedUp", walletRepository.SavedAuditLog!.Action);
    }

    [Fact]
    public async Task BillInquiry_ValidatesInputsAndReturnsFeeInclusiveTotal()
    {
        var biller = new Biller(Guid.NewGuid(), "POWER", "Power Co", BillerCategory.Electricity, "Mock", "http://localhost");
        var service = new BillerService(
            Guid.NewGuid(), biller.Id, "ELECTRICITY", "Electricity", "[\"accountId\"]",
            5m, 10_000m, FeeType.Fixed, 2.5m);
        typeof(BillerService).GetProperty(nameof(BillerService.Biller))!.SetValue(service, biller);
        var provider = new BillerInquiryProviderFake(new BillerInquiryProviderResult(true, 100m));
        var handler = new BillerInquiryHandler(new BillerRepositoryFake(service), provider);

        var result = await handler.HandleAsync(new InquireBillQuery(
            service.Id, new Dictionary<string, string> { ["accountId"] = "123456" }));

        Assert.Equal(100m, result.BillAmount);
        Assert.Equal(2.5m, result.ServiceFee);
        Assert.Equal(102.5m, result.TotalPayable);
    }

    [Fact]
    public async Task PaymentInitiation_IdempotentRetryReturnsOriginalPayment()
    {
        var walletOwner = CreateCustomer();
        var wallet = new Wallet(Guid.NewGuid(), walletOwner.Id);
        var payment = CreateCompletedPayment(wallet.Id);
        var repository = new PaymentCommandRepositoryFake(payment);
        var inquiry = new InquiryHandlerFake();
        var riskChecker = new PaymentRiskCheckerFake();
        var handler = new InitiatePaymentHandler(repository, inquiry, riskChecker);

        var result = await handler.HandleAsync(new InitiatePaymentCommand(
            walletOwner.Id, null, Guid.NewGuid(), "account-1", payment.IdempotencyKey));

        Assert.Equal(payment.Id, result.Id);
        Assert.Equal(0, inquiry.Calls);
        Assert.Equal(0, riskChecker.Calls);
        Assert.Equal(0, repository.CreateCalls);
    }

    [Fact]
    public async Task PaymentHistory_RejectsInvalidPageBeforeRepositoryAccess()
    {
        var handler = new GetCustomerPaymentHistoryHandler(new PaymentReadRepositoryFake());

        await Assert.ThrowsAsync<ApplicationValidationException>(() =>
            handler.HandleAsync(new GetCustomerPaymentHistoryQuery(Guid.NewGuid(), Page: 0)));
    }

    [Fact]
    public async Task RefundRequest_StoresRequestForCompletedCustomerPayment()
    {
        var customer = CreateCustomer();
        var wallet = new Wallet(Guid.NewGuid(), customer.Id);
        var payment = CreateCompletedPayment(wallet.Id);
        var repository = new RefundRepositoryFake(payment);
        var handler = new RequestRefundHandler(repository);

        var result = await handler.HandleAsync(new RequestRefundCommand(
            customer.Id, payment.Reference, "Charged twice"));

        Assert.Equal(RefundStatus.Pending, result.Status);
        Assert.Equal(payment.Id, repository.AddedRequest!.PaymentId);
        Assert.Equal(0m, wallet.GetAvailableBalance());
    }

    [Fact]
    public async Task RefundDecision_ApprovalCreditsWalletAndAuditsDecision()
    {
        var customer = CreateCustomer();
        var support = new User(Guid.NewGuid(), "Support Staff", "01000000001",
            $"support-{Guid.NewGuid():N}@test.com", "hashed-password", UserRole.Support);
        var wallet = new Wallet(Guid.NewGuid(), customer.Id);
        var payment = CreateCompletedPayment(wallet.Id);
        var refund = new RefundRequest(Guid.NewGuid(), payment.Id, customer.Id, "Charged twice");
        var repository = new RefundRepositoryFake(payment,
            new RefundDecisionContext(refund, payment, wallet, support));
        var handler = new DecideRefundHandler(repository);

        var result = await handler.HandleAsync(new DecideRefundCommand(
            support.Id, refund.Id, true, "Approved after review"));

        Assert.Equal(RefundStatus.Approved, result.Status);
        Assert.Equal(payment.TotalAmount, wallet.GetAvailableBalance());
        Assert.Equal("RefundApproved", repository.SavedAuditLog!.Action);
    }

    private static User CreateCustomer() => new(
        Guid.NewGuid(), "Test Customer", "01000000000",
        $"customer-{Guid.NewGuid():N}@test.com", "hashed-password", UserRole.Customer);

    private static Payment CreateCompletedPayment(Guid walletId)
    {
        var payment = new Payment(
            Guid.NewGuid(), $"PAY-{Guid.NewGuid():N}", $"IDEMP-{Guid.NewGuid():N}",
            walletId, null, Guid.NewGuid(), "account-1", 100m, 2.5m);
        payment.MarkFundsHeld();
        payment.MarkSentToBiller();
        payment.MarkCompleted("BILLER-TX-1", false);
        return payment;
    }

    private sealed class UserRepositoryFake : IUserRepository
    {
        public Dictionary<Guid, User> Users { get; } = [];
        public bool Exists { get; init; }
        public User? AddedCustomer { get; private set; }
        public Wallet? AddedWallet { get; private set; }
        public AuditLog? SavedAuditLog { get; private set; }

        public Task<bool> ExistsByEmailOrPhoneAsync(string normalizedEmail, string phone, CancellationToken cancellationToken = default) =>
            Task.FromResult(Exists);
        public Task AddCustomerWithWalletAsync(User customer, Wallet wallet, CancellationToken cancellationToken = default)
        {
            AddedCustomer = customer;
            AddedWallet = wallet;
            return Task.CompletedTask;
        }
        public Task<User?> GetByIdAsync(Guid userId, CancellationToken cancellationToken = default) =>
            Task.FromResult(Users.GetValueOrDefault(userId));
        public Task SaveAsync(User user, AuditLog auditLog, CancellationToken cancellationToken = default)
        {
            Users[user.Id] = user;
            SavedAuditLog = auditLog;
            return Task.CompletedTask;
        }
        public Task<User?> GetByEmailAsync(string normalizedEmail, CancellationToken cancellationToken = default) =>
            Task.FromResult(Users.Values.FirstOrDefault(user =>
                user.Email.Equals(normalizedEmail, StringComparison.OrdinalIgnoreCase)));
        public Task<Guid?> GetWalletIdByUserIdAsync(Guid userId, CancellationToken cancellationToken = default) =>
            Task.FromResult<Guid?>(null);
        public Task SaveAsync(User user, CancellationToken cancellationToken = default)
        {
            Users[user.Id] = user;
            return Task.CompletedTask;
        }
    }

    private sealed class PasswordHasherFake : IPasswordHasher
    {
        public string HashPassword(string password) => $"hashed:{password}";
        public bool VerifyPassword(string password, string passwordHash) =>
            passwordHash == $"hashed:{password}";
    }

    private sealed class WalletReadRepositoryFake(Wallet wallet) : IWalletReadRepository
    {
        public Task<Wallet?> GetByCustomerIdWithLedgerAsync(Guid customerId, CancellationToken cancellationToken = default) =>
            Task.FromResult<Wallet?>(wallet.UserId == customerId ? wallet : null);
        public Task<bool> CustomerHasWalletAsync(Guid customerId, CancellationToken cancellationToken = default) =>
            Task.FromResult(wallet.UserId == customerId);
        public Task<IReadOnlyList<LedgerEntry>> GetLedgerHistoryForCustomerAsync(Guid customerId, int skip, int take, CancellationToken cancellationToken = default) =>
            Task.FromResult<IReadOnlyList<LedgerEntry>>([]);
    }

    private sealed class WalletTopUpRepositoryFake(Wallet wallet) : IWalletTopUpRepository
    {
        public Wallet? SavedWallet { get; private set; }
        public AuditLog? SavedAuditLog { get; private set; }
        public Task<bool> CustomerHasWalletAsync(Guid customerId, CancellationToken cancellationToken = default) =>
            Task.FromResult(wallet.UserId == customerId);
        public Task<Wallet?> GetByCustomerIdForUpdateAsync(Guid customerId, CancellationToken cancellationToken = default) =>
            Task.FromResult<Wallet?>(wallet.UserId == customerId ? wallet : null);
        public Task SaveAsync(Wallet savedWallet, AuditLog auditLog, CancellationToken cancellationToken = default)
        {
            SavedWallet = savedWallet;
            SavedAuditLog = auditLog;
            return Task.CompletedTask;
        }
    }

    private sealed class CardProcessorFake : ISimulatedCardProcessor
    {
        public Task<SimulatedCardChargeResult> ChargeAsync(Guid customerId, decimal amount, CancellationToken cancellationToken = default) =>
            Task.FromResult(new SimulatedCardChargeResult(true, "CARD-TX-1"));
    }

    private sealed class BillerRepositoryFake(BillerService service) : IBillerRepository
    {
        public Task<IReadOnlyList<Biller>> GetActiveAsync(CancellationToken cancellationToken = default) =>
            Task.FromResult<IReadOnlyList<Biller>>([service.Biller!]);
        public Task<BillerService?> GetActiveServiceAsync(Guid serviceId, CancellationToken cancellationToken = default) =>
            Task.FromResult<BillerService?>(serviceId == service.Id ? service : null);
        public Task<Biller?> GetByIdWithServicesAsync(Guid billerId, CancellationToken cancellationToken = default) =>
            Task.FromResult<Biller?>(service.Biller?.Id == billerId ? service.Biller : null);
        public Task<BillerService?> GetServiceByIdAsync(Guid billerServiceId, CancellationToken cancellationToken = default) =>
            Task.FromResult<BillerService?>(service.Id == billerServiceId ? service : null);
        public Task<bool> ExistsByCodeAsync(string code, CancellationToken cancellationToken = default) =>
            Task.FromResult(service.Biller?.Code == code);
        public Task AddAsync(Biller biller, CancellationToken cancellationToken = default) =>
            Task.CompletedTask;
        public Task AddServiceAsync(BillerService billerService, CancellationToken cancellationToken = default) =>
            Task.CompletedTask;
        public Task SaveAsync(CancellationToken cancellationToken = default) =>
            Task.CompletedTask;
    }

    private sealed class BillerInquiryProviderFake(BillerInquiryProviderResult result) : IBillerInquiryProvider
    {
        public Task<BillerInquiryProviderResult> InquireAsync(
            Biller biller, BillerService service, IReadOnlyDictionary<string, string> customerInputs,
            CancellationToken cancellationToken = default) => Task.FromResult(result);
    }

    private sealed class InquiryHandlerFake : IInquireBillHandler
    {
        public int Calls { get; private set; }
        public Task<PayLink.Application.Billers.DTOs.BillInquiryDto> HandleAsync(InquireBillQuery query, CancellationToken cancellationToken = default)
        {
            Calls++;
            throw new InvalidOperationException("An idempotent retry must not repeat bill inquiry.");
        }
    }

    private sealed class PaymentRiskCheckerFake : IPaymentRiskChecker
    {
        public int Calls { get; private set; }
        public Task<string?> GetRejectionReasonAsync(Guid customerId, CancellationToken cancellationToken = default)
        {
            Calls++;
            return Task.FromResult<string?>(null);
        }
    }

    private sealed class PaymentCommandRepositoryFake(Payment existing) : IPaymentCommandRepository
    {
        public int CreateCalls { get; private set; }
        public Task<Payment?> FindByCustomerAndIdempotencyKeyAsync(Guid customerId, string idempotencyKey, CancellationToken cancellationToken = default) =>
            Task.FromResult<Payment?>(idempotencyKey == existing.IdempotencyKey ? existing : null);
        public Task<PaymentInitiationContext?> GetInitiationContextAsync(Guid customerId, Guid? agentId, CancellationToken cancellationToken = default) =>
            Task.FromResult<PaymentInitiationContext?>(null);
        public Task<Payment> CreatePaymentAndWalletChangesAsync(Payment payment, Wallet wallet, CancellationToken cancellationToken = default)
        {
            CreateCalls++;
            return Task.FromResult(payment);
        }
    }

    private sealed class PaymentReadRepositoryFake : IPaymentReadRepository
    {
        public Task<IReadOnlyList<Payment>> GetForCustomerAsync(Guid customerId, int skip, int take, CancellationToken cancellationToken = default) =>
            Task.FromResult<IReadOnlyList<Payment>>([]);
        public Task<Payment?> GetByReferenceForCustomerAsync(Guid customerId, string reference, CancellationToken cancellationToken = default) =>
            Task.FromResult<Payment?>(null);
        public Task<IReadOnlyList<LedgerEntry>> GetLedgerActionsForPaymentAsync(Guid customerId, Guid paymentId, CancellationToken cancellationToken = default) =>
            Task.FromResult<IReadOnlyList<LedgerEntry>>([]);
        public Task<Payment?> GetByReferenceWithHistoryAsync(string reference, CancellationToken cancellationToken = default) =>
            Task.FromResult<Payment?>(null);
        public Task<Payment?> GetByIdWithWalletAsync(Guid paymentId, CancellationToken cancellationToken = default) =>
            Task.FromResult<Payment?>(null);
        public Task<IReadOnlyList<Payment>> GetByCustomerUserIdAsync(Guid customerUserId, int skip, int take, CancellationToken cancellationToken = default) =>
            Task.FromResult<IReadOnlyList<Payment>>([]);
        public Task<DailyTotalsReportDto> GetDailyTotalsAsync(DateOnly date, CancellationToken cancellationToken = default) =>
            Task.FromResult(new DailyTotalsReportDto(date, 0, 0m, 0m, []));
    }

    private sealed class RefundRepositoryFake(Payment payment, RefundDecisionContext? decisionContext = null) : IRefundRepository
    {
        public RefundRequest? AddedRequest { get; private set; }
        public AuditLog? SavedAuditLog { get; private set; }
        public Task<Payment?> GetPaymentForCustomerAsync(Guid customerId, string paymentReference, CancellationToken cancellationToken = default) =>
            Task.FromResult<Payment?>(payment.Reference == paymentReference ? payment : null);
        public Task AddRequestAsync(RefundRequest request, CancellationToken cancellationToken = default)
        {
            AddedRequest = request;
            return Task.CompletedTask;
        }
        public Task<RefundDecisionContext?> GetDecisionContextAsync(Guid refundRequestId, Guid approverId, CancellationToken cancellationToken = default) =>
            Task.FromResult<RefundDecisionContext?>(decisionContext is not null &&
                decisionContext.Request.Id == refundRequestId && decisionContext.Approver.Id == approverId
                ? decisionContext
                : null);
        public Task SaveDecisionAndEffectsAsync(RefundRequest request, Wallet customerWallet, AuditLog auditLog, CancellationToken cancellationToken = default) =>
            SaveAuditAsync(auditLog);

        private Task SaveAuditAsync(AuditLog auditLog)
        {
            SavedAuditLog = auditLog;
            return Task.CompletedTask;
        }
    }
}
