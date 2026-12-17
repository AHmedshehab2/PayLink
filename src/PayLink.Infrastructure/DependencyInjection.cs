
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using PayLink.Infrastructure.Data;
using PayLink.Application.Billers;
using PayLink.Infrastructure.Billers;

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

        return services;
    }
}
