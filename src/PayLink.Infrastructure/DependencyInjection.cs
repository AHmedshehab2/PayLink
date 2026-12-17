
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using PayLink.Infrastructure.Data;
using PayLink.Application.Billers;
using PayLink.Infrastructure.Billers;
using PayLink.Application.Fees;
using PayLink.Infrastructure.Fees;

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

        return services;
    }
}
