using Microsoft.EntityFrameworkCore;
using PayLink.Infrastructure.Data;

namespace PayLink.Tests;

public class DatabaseMigrationTests
{
    [Fact]
    public void DatabaseProvider_ShouldBePostgreSql()
    {
        var options = new DbContextOptionsBuilder<PayLinkDbContext>()
            .UseNpgsql("Host=localhost;Database=paylink_test;Username=test;Password=test")
            .Options;

        using var context = new PayLinkDbContext(options);

        Assert.Equal("Npgsql.EntityFrameworkCore.PostgreSQL", context.Database.ProviderName);
    }

    [Fact]
    public void PostgreSqlMigrations_ShouldBeDiscoveredInOrder()
    {
        var options = new DbContextOptionsBuilder<PayLinkDbContext>()
            .UseNpgsql("Host=localhost;Database=paylink_test;Username=test;Password=test")
            .Options;

        using var context = new PayLinkDbContext(options);

        Assert.Equal(
            new[]
            {
                "20261217092832_CreatePayLinkDatabase",
                "20261217213110_AddUniqueAgentCommissionPerPayment"
            },
            context.Database.GetMigrations());
    }
}
