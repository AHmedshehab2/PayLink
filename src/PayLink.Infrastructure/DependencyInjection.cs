
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using PayLink.Application.Accounts;
using PayLink.Application.Audit;
using PayLink.Application.Billers;
using PayLink.Application.Fees;
using PayLink.Application.Notifications;
using PayLink.Application.Payments;
using PayLink.Application.Reconciliation;
using PayLink.Application.SystemConfigs;
using PayLink.Application.Wallets;
using PayLink.Infrastructure.Accounts;
using PayLink.Infrastructure.Audit;
using PayLink.Infrastructure.Billers;
using PayLink.Infrastructure.Data;
using PayLink.Infrastructure.Fees;
using PayLink.Infrastructure.Notifications;
using PayLink.Infrastructure.Payments;
using PayLink.Infrastructure.Reconciliation;
using PayLink.Infrastructure.Security;
using PayLink.Infrastructure.SystemConfigs;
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

        // Security & Accounts
        services.AddSingleton<IPasswordHasher,
            PayLink.Infrastructure.Security.Pbkdf2PasswordHasher>();

        services.AddSingleton<JwtTokenService>();
        services.AddSingleton<ITokenService>(
            sp => sp.GetRequiredService<JwtTokenService>());

        services.AddScoped<IUserRepository, EfUserRepository>();

        // Wallets
        services.AddScoped<EfWalletRepository>();
        services.AddScoped<IWalletReadRepository>(
            sp => sp.GetRequiredService<EfWalletRepository>());
        services.AddScoped<IWalletTopUpRepository>(
            sp => sp.GetRequiredService<EfWalletRepository>());
        services.AddScoped<ISimulatedCardProcessor, SimulatedCardProcessor>();

        // Billers, Fees, Configs
        services.AddScoped<IBillerRepository, BillerCatalogService>();
        services.AddScoped<IFeeCalculationService, FeeCalculationService>();
        services.AddScoped<IPaymentLimitService, PaymentLimitService>();
        services.AddSingleton<TimeProvider>(TimeProvider.System);
        services.AddScoped<IPaymentRiskChecker, PaymentRiskChecker>();
        services.AddScoped<ISystemConfigService, SystemConfigService>();

        // Payment execution, queries, refunds
        services.AddScoped<IPaymentExecutionRepository, EfPaymentExecutionRepository>();
        services.AddScoped<IPaymentReadRepository, EfPaymentReadRepository>();
        services.AddScoped<IRefundRequestRepository, EfRefundRequestRepository>();
        services.AddScoped<IBillerPaymentGateway, SimulatedBillerPaymentGateway>();

        services.AddScoped<EfNotificationRepository>();
        services.AddScoped<INotificationRepository>(
            sp => sp.GetRequiredService<EfNotificationRepository>());
        services.AddScoped<PayLink.Application.Notifications.Services.INotificationRepository>(
            sp => sp.GetRequiredService<EfNotificationRepository>());
        services.AddScoped<INotificationSender>(provider => new HttpNotificationSender(
            provider.GetRequiredService<IConfiguration>()));
        services.AddScoped<EfAuditLogRepository>();
        services.AddScoped<IAuditLogRepository>(
            sp => sp.GetRequiredService<EfAuditLogRepository>());
        services.AddScoped<PayLink.Application.Auditing.IAuditLogRepository>(
            sp => sp.GetRequiredService<EfAuditLogRepository>());
        services.AddScoped<EfReconciliationRepository>();
        services.AddScoped<IReconciliationRepository>(
            sp => sp.GetRequiredService<EfReconciliationRepository>());
        services.AddScoped<PayLink.Application.Reconciliation.Services.IReconciliationRepository>(
            sp => sp.GetRequiredService<EfReconciliationRepository>());
        services.AddSingleton<SettlementCsvParser>();

        return services;
    }
}
