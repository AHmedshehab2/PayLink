using Microsoft.Extensions.DependencyInjection;
using PayLink.Application.Accounts;
using PayLink.Application.Billers;
using PayLink.Application.Wallets;
using PayLink.Application.Payments;
namespace PayLink.Application;

public static class DependencyInjection
{
    public static IServiceCollection AddApplication(this IServiceCollection services)
    {
        services.AddScoped<IGetActiveBillersHandler, GetActiveBillersHandler>();
        services.AddScoped<CreatePaymentHandler>();

        services.AddAccountApplication();
        services.AddWalletApplication();

        return services;
    }

    public static IServiceCollection AddAccountApplication(this IServiceCollection services)
    {
        services.AddScoped<IRegisterCustomerHandler, RegisterCustomerHandler>();
        services.AddScoped<IVerifyCustomerHandler, VerifyCustomerHandler>();
        return services;
    }

    public static IServiceCollection AddWalletApplication(this IServiceCollection services)
    {
        services.AddScoped<IGetWalletSummaryHandler, GetWalletSummaryHandler>();
        services.AddScoped<IGetWalletHistoryHandler, GetWalletHistoryHandler>();
        services.AddScoped<ITopUpWalletHandler, TopUpWalletHandler>();
        return services;
    }
}
