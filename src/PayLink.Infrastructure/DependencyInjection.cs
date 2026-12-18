
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using PayLink.Application.Accounts;
using PayLink.Infrastructure.Accounts;
using PayLink.Infrastructure.Data;
using PayLink.Application.Billers;
using PayLink.Infrastructure.Billers;
using PayLink.Application.Fees;
using PayLink.Infrastructure.Fees;
using PayLink.Application.Payments;
using PayLink.Infrastructure.Payments;
using PayLink.Application.SystemConfigs;
using PayLink.Infrastructure.SystemConfigs;
using PayLink.Application.Wallets;
using PayLink.Infrastructure.Wallets;
namespace PayLink.Infrastructure;

public static class DependencyInjection
{
    public static IServiceCollection AddInfrastructure(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        var connectionString =
            configuration.GetConnectionString("Default");

        services.AddDbContext<PayLinkDbContext>(options =>
            options.UseNpgsql(connectionString));

        services.AddScoped<IBillerRepository, BillerCatalogService>();
        services.AddScoped<IFeeCalculationService, FeeCalculationService>();
        services.AddScoped<IPaymentLimitService, PaymentLimitService>();
        services.AddScoped<ISystemConfigService, SystemConfigService>();

        // Payment execution
        services.AddScoped<IPaymentExecutionRepository, EfPaymentExecutionRepository>();
        services.AddScoped<IBillerPaymentGateway, SimulatedBillerPaymentGateway>();
        // Accounts
        services.AddScoped<IUserRepository, UserRepository>();
        services.AddSingleton<IPasswordHasher, Pbkdf2PasswordHasher>();
        // Wallets
        services.AddScoped<IWalletReadRepository, WalletReadRepository>();
        services.AddScoped<IWalletTopUpRepository, WalletTopUpRepository>();
        services.AddScoped<ISimulatedCardProcessor, SimulatedCardProcessor>();
        return services;
    }
}
