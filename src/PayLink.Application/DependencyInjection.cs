using Microsoft.Extensions.DependencyInjection;
using PayLink.Application.Accounts;
using PayLink.Application.Auditing;
using PayLink.Application.Billers;
using PayLink.Application.Notifications;
using PayLink.Application.Payments;
using PayLink.Application.Reconciliation;
using PayLink.Application.Refunds;
using PayLink.Application.Wallets;
namespace PayLink.Application;

public static class DependencyInjection
{
    public static IServiceCollection AddApplication(this IServiceCollection services)
    {
        services.AddScoped<IGetActiveBillersHandler, GetActiveBillersHandler>();
        services.AddScoped<CreatePaymentHandler>();
        services.AddNotificationApplication();
        services.AddAuditApplication();
        services.AddReconciliationApplication();
        return services;
    }

    /// <summary>Registers bill inquiry once an infrastructure biller adapter is available.</summary>
    public static IServiceCollection AddBillInquiryApplication(this IServiceCollection services)
    {
        services.AddScoped<IInquireBillHandler, BillerInquiryHandler>();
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

    /// <summary>Registers payment initiation and customer payment history workflows.</summary>
    public static IServiceCollection AddPaymentApplication(this IServiceCollection services)
    {
        services.AddBillInquiryApplication();
        services.AddScoped<IInitiatePaymentHandler, InitiatePaymentHandler>();
        services.AddScoped<IGetCustomerPaymentHistoryHandler, GetCustomerPaymentHistoryHandler>();
        services.AddScoped<IGetCustomerPaymentDetailsHandler, GetCustomerPaymentDetailsHandler>();
        return services;
    }

    /// <summary>Registers customer refund requests and support/admin refund decisions.</summary>
    public static IServiceCollection AddRefundApplication(this IServiceCollection services)
    {
        services.AddScoped<IRequestRefundHandler, RequestRefundHandler>();
        services.AddScoped<IDecideRefundHandler, DecideRefundHandler>();
        return services;
    }

    public static IServiceCollection AddNotificationApplication(this IServiceCollection services)
    {
        services.AddScoped<IDispatchNotificationHandler, DispatchNotificationHandler>();
        return services;
    }

    public static IServiceCollection AddAuditApplication(this IServiceCollection services)
    {
        services.AddScoped<IRecordAuditLogHandler, RecordAuditLogHandler>();
        return services;
    }

    public static IServiceCollection AddReconciliationApplication(this IServiceCollection services)
    {
        services.AddScoped<IReconcileSettlementHandler, ReconcileSettlementHandler>();
        services.AddScoped<IGetDailyPaymentTotalsHandler, GetDailyPaymentTotalsHandler>();
        return services;
    }
}
