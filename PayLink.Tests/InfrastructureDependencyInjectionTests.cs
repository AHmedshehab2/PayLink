
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using PayLink.Application;
using PayLink.Application.Accounts;
using PayLink.Application.Billers;
using PayLink.Application.Fees;
using PayLink.Application.Payments;
using PayLink.Application.SystemConfigs;
using PayLink.Application.Wallets;
using PayLink.Infrastructure;
using PayLink.Infrastructure.Accounts;
using PayLink.Infrastructure.Billers;
using PayLink.Infrastructure.Fees;
using PayLink.Infrastructure.Payments;
using PayLink.Infrastructure.SystemConfigs;
using PayLink.Infrastructure.Wallets;
using PayLink.Infrastructure.Data;
using PayLink.Infrastructure.Security;

namespace PayLink.Tests;

public class InfrastructureDependencyInjectionTests
{
    [Fact]
    public void AddApplicationAndInfrastructure_ShouldRegisterApplicationHandlersAndRepositories()
    {
        var configuration = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["ConnectionStrings:Default"] =
                    "Host=localhost;Port=5432;Database=paylink_test;Username=test;Password=test"
            })
            .Build();

        var services = new ServiceCollection();
        services.AddLogging();
        services.AddSingleton<IConfiguration>(configuration);
        services.AddApplication();
        services.AddInfrastructure(configuration);

        using var provider = services.BuildServiceProvider(new ServiceProviderOptions
        {
            ValidateOnBuild = true,
            ValidateScopes = true
        });

        using var scope = provider.CreateScope();
        var scoped = scope.ServiceProvider;

        Assert.IsType<PayLinkDbContext>(
            scoped.GetRequiredService<PayLinkDbContext>());

        Assert.IsType<EfUserRepository>(
            scoped.GetRequiredService<IUserRepository>());

        Assert.IsType<PayLink.Infrastructure.Security.Pbkdf2PasswordHasher>(
            scoped.GetRequiredService<IPasswordHasher>());

        Assert.IsType<EfWalletRepository>(
            scoped.GetRequiredService<IWalletReadRepository>());

        Assert.IsType<EfWalletRepository>(
            scoped.GetRequiredService<IWalletTopUpRepository>());

        Assert.IsType<SimulatedCardProcessor>(
            scoped.GetRequiredService<ISimulatedCardProcessor>());

        Assert.IsType<BillerCatalogService>(
            scoped.GetRequiredService<IBillerRepository>());

        Assert.IsType<FeeCalculationService>(
            scoped.GetRequiredService<IFeeCalculationService>());

        Assert.IsType<PaymentLimitService>(
            scoped.GetRequiredService<IPaymentLimitService>());

        Assert.IsType<SystemConfigService>(
            scoped.GetRequiredService<ISystemConfigService>());

        Assert.IsType<EfPaymentExecutionRepository>(
            scoped.GetRequiredService<IPaymentExecutionRepository>());

        Assert.IsType<EfPaymentReadRepository>(
            scoped.GetRequiredService<IPaymentReadRepository>());

        Assert.IsType<EfRefundRequestRepository>(
            scoped.GetRequiredService<IRefundRequestRepository>());

        Assert.IsType<SimulatedBillerPaymentGateway>(
            scoped.GetRequiredService<IBillerPaymentGateway>());

        Assert.IsAssignableFrom<IRegisterCustomerHandler>(
            scoped.GetRequiredService<IRegisterCustomerHandler>());

        Assert.IsAssignableFrom<IVerifyCustomerHandler>(
            scoped.GetRequiredService<IVerifyCustomerHandler>());

        Assert.IsAssignableFrom<ILoginHandler>(
            scoped.GetRequiredService<ILoginHandler>());

        Assert.IsAssignableFrom<IGetWalletSummaryHandler>(
            scoped.GetRequiredService<IGetWalletSummaryHandler>());

        Assert.IsAssignableFrom<IGetWalletHistoryHandler>(
            scoped.GetRequiredService<IGetWalletHistoryHandler>());

        Assert.IsAssignableFrom<ITopUpWalletHandler>(
            scoped.GetRequiredService<ITopUpWalletHandler>());

        Assert.IsAssignableFrom<IGetActiveBillersHandler>(
            scoped.GetRequiredService<IGetActiveBillersHandler>());

        Assert.IsType<CreatePaymentHandler>(
            scoped.GetRequiredService<CreatePaymentHandler>());
    }
}
