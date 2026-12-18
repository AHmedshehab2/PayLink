
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

using PayLink.Infrastructure.Data;
using PayLink.Application.Billers;
using PayLink.Infrastructure.Billers;
using PayLink.Application.Fees;
using PayLink.Infrastructure.Fees;
using PayLink.Application.Payments;
using PayLink.Infrastructure.Payments;
using PayLink.Application.SystemConfigs;
using PayLink.Infrastructure.SystemConfigs;
using PayLink.Application.Auditing;
using PayLink.Application.Notifications;
using PayLink.Application.Reconciliation;
using PayLink.Infrastructure.Auditing;
using PayLink.Infrastructure.Notifications;
using PayLink.Infrastructure.Reconciliation;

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
        services.AddSingleton<TimeProvider>(TimeProvider.System);
        services.AddScoped<IPaymentRiskChecker, PaymentRiskChecker>();
        services.AddScoped<ISystemConfigService, SystemConfigService>();

        // Payment execution
        services.AddScoped<IPaymentExecutionRepository, EfPaymentExecutionRepository>();
        services.AddScoped<IBillerPaymentGateway, SimulatedBillerPaymentGateway>();

        services.AddScoped<INotificationRepository, EfNotificationRepository>();
        services.AddScoped<INotificationSender>(provider => new HttpNotificationSender(
            provider.GetRequiredService<IConfiguration>()));
        services.AddScoped<IAuditLogRepository, EfAuditLogRepository>();
        services.AddScoped<IReconciliationRepository, EfReconciliationRepository>();
        services.AddSingleton<SettlementCsvParser>();

        return services;
    }
}
