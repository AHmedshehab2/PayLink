
using Microsoft.EntityFrameworkCore;
using PayLink.Domain.Entities;
using PayLink.Infrastructure.Data;
using PayLink.Infrastructure.SystemConfigs;

namespace PayLink.Tests;

public class SystemConfigServiceTests
{
    private static PayLinkDbContext CreateDatabase()
    {
        var options = new DbContextOptionsBuilder<PayLinkDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options;

        return new PayLinkDbContext(options);
    }

    [Fact]
    public async Task GetValueAsync_ExistingConfig_ReturnsValue()
    {
        await using var context = CreateDatabase();

        context.SystemConfigs.Add(
            new SystemConfig("DailyLimit", "5000", "decimal", "Daily payment limit"));

        await context.SaveChangesAsync();

        var service = new SystemConfigService(context);

        var result = await service.GetValueAsync("DailyLimit");

        Assert.Equal("5000", result);
    }

    [Fact]
    public async Task GetValueAsync_NonExistingConfig_ReturnsNull()
    {
        await using var context = CreateDatabase();

        var service = new SystemConfigService(context);

        var result = await service.GetValueAsync("UnknownConfig");

        Assert.Null(result);
    }

    [Fact]
    public async Task SetValueAsync_ExistingConfig_UpdatesValue()
    {
        await using var context = CreateDatabase();

        var adminId = Guid.NewGuid();

        var admin = new User(
          Guid.NewGuid(),
             "Test Admin",
             "01000000000",
             "admin@test.com",
             "hashed-password",
     PayLink.Domain.Enums.UserRole.Admin);

        context.Users.Add(admin);

        context.SystemConfigs.Add(
            new SystemConfig("DailyLimit", "5000", "decimal", "Daily payment limit"));

        await context.SaveChangesAsync();



        var service = new SystemConfigService(context);

        await service.SetValueAsync("DailyLimit", "10000", admin.Id);

        var result = await context.SystemConfigs
            .FirstAsync(x => x.ConfigKey == "DailyLimit");

        Assert.Equal("10000", result.ConfigValue);
        Assert.Equal(admin.Id, result.UpdatedBy);
    }

    [Fact]
    public async Task SetValueAsync_NonExistingConfig_ThrowsException()
    {
        await using var context = CreateDatabase();

        var service = new SystemConfigService(context);

        await Assert.ThrowsAsync<PayLink.Domain.Exceptions.DomainValidationException>(
            () => service.SetValueAsync(
                "UnknownConfig",
                "10000",
                Guid.NewGuid()));
    }
}
