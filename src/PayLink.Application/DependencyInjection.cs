
using Microsoft.Extensions.DependencyInjection;
using PayLink.Application.Accounts;
using PayLink.Application.Billers;
using PayLink.Application.Notifications;
using PayLink.Application.Payments;
using PayLink.Application.Reconciliation;
using PayLink.Application.Wallets;

namespace PayLink.Application;

public static class DependencyInjection
{
    public static IServiceCollection AddApplication(this IServiceCollection services)
    {
        services.AddScoped<IGetActiveBillersHandler, GetActiveBillersHandler>();
        services.AddScoped<IBillInquiryHandler, BillInquiryHandler>();
        services.AddScoped<ICreateBillerHandler, CreateBillerHandler>();
        services.AddScoped<IAddBillerServiceHandler, AddBillerServiceHandler>();
        services.AddScoped<ISetBillerStatusHandler, SetBillerStatusHandler>();

        services.AddScoped<CreatePaymentHandler>();
        services.AddScoped<IGetPaymentByReferenceHandler, GetPaymentByReferenceHandler>();
        services.AddScoped<IGetCustomerPaymentsHandler, GetCustomerPaymentsHandler>();
        services.AddScoped<IGetDailyTotalsHandler, GetDailyTotalsHandler>();
        services.AddScoped<IRequestRefundHandler, RequestRefundHandler>();
        services.AddScoped<IDecideRefundHandler, DecideRefundHandler>();

        services.AddScoped<IGetMyNotificationsHandler, GetMyNotificationsHandler>();
        services.AddScoped<IGetReconciliationDiscrepanciesHandler, GetReconciliationDiscrepanciesHandler>();

        services.AddAccountApplication();
        services.AddWalletApplication();

        return services;
    }

    public static IServiceCollection AddAccountApplication(this IServiceCollection services)
    {
        services.AddScoped<IRegisterCustomerHandler, RegisterCustomerHandler>();
        services.AddScoped<IVerifyCustomerHandler, VerifyCustomerHandler>();
        services.AddScoped<ILoginHandler, LoginHandler>();
        services.AddScoped<IGetMyProfileHandler, GetMyProfileHandler>();
        services.AddScoped<IBlockUserHandler, BlockUserHandler>();
        services.AddScoped<IUnblockUserHandler, UnblockUserHandler>();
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
