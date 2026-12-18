using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using PayLink.Domain.Entities;
using PayLink.Domain.Enums;
using PayLink.Infrastructure.Accounts;
using PayLink.Infrastructure.Data;

namespace PayLink.Tests;

public class UserRepositoryTests
{
    [Fact]
    public async Task AddCustomerWithWallet_ShouldSaveBothEntities()
    {
        await using var connection =
            new SqliteConnection("Data Source=:memory:");
        await connection.OpenAsync();

        var options = new DbContextOptionsBuilder<PayLinkDbContext>()
            .UseSqlite(connection)
            .Options;

        await using var context = new PayLinkDbContext(options);
        await context.Database.EnsureCreatedAsync();

        var repository = new UserRepository(context);

        var userId = Guid.NewGuid();

        var customer = new User(
            userId,
            "Test Customer",
            "01012345678",
            "customer@test.com",
            "hashed-password",
            UserRole.Customer);

        var wallet = new Wallet(
            Guid.NewGuid(),
            userId);

        await repository.AddCustomerWithWalletAsync(customer, wallet);

        var savedUser = await context.Users
            .AsNoTracking()
            .FirstOrDefaultAsync(x => x.Id == userId);

        var savedWallet = await context.Wallets
            .AsNoTracking()
            .FirstOrDefaultAsync(x => x.UserId == userId);

        Assert.NotNull(savedUser);
        Assert.NotNull(savedWallet);
        Assert.Equal("customer@test.com", savedUser.Email);
    }

    [Fact]
    public async Task ExistsByEmailOrPhone_ShouldReturnTrueWhenUserExists()
    {
        await using var connection =
            new SqliteConnection("Data Source=:memory:");
        await connection.OpenAsync();

        var options = new DbContextOptionsBuilder<PayLinkDbContext>()
            .UseSqlite(connection)
            .Options;

        await using var context = new PayLinkDbContext(options);
        await context.Database.EnsureCreatedAsync();

        var userId = Guid.NewGuid();

        var customer = new User(
            userId,
            "Test Customer",
            "01012345678",
            "customer@test.com",
            "hashed-password",
            UserRole.Customer);

        context.Users.Add(customer);
        await context.SaveChangesAsync();

        var repository = new UserRepository(context);

        var result = await repository.ExistsByEmailOrPhoneAsync(
            "customer@test.com",
            "00000000000");

        Assert.True(result);
    }

    [Fact]
    public async Task GetById_ShouldReturnExistingUser()
    {
        await using var connection =
            new SqliteConnection("Data Source=:memory:");
        await connection.OpenAsync();

        var options = new DbContextOptionsBuilder<PayLinkDbContext>()
            .UseSqlite(connection)
            .Options;

        await using var context = new PayLinkDbContext(options);
        await context.Database.EnsureCreatedAsync();

        var customer = new User(
            Guid.NewGuid(),
            "Test Customer",
            "01012345678",
            "customer@test.com",
            "hashed-password",
            UserRole.Customer);

        context.Users.Add(customer);
        await context.SaveChangesAsync();

        var repository = new UserRepository(context);

        var result = await repository.GetByIdAsync(customer.Id);

        Assert.NotNull(result);
        Assert.Equal(customer.Id, result.Id);
    }

    [Fact]
    public async Task Save_ShouldPersistUserChanges()
    {
        await using var connection =
            new SqliteConnection("Data Source=:memory:");
        await connection.OpenAsync();

        var options = new DbContextOptionsBuilder<PayLinkDbContext>()
            .UseSqlite(connection)
            .Options;

        await using var context = new PayLinkDbContext(options);
        await context.Database.EnsureCreatedAsync();

        var customer = new User(
            Guid.NewGuid(),
            "Old Name",
            "01012345678",
            "customer@test.com",
            "hashed-password",
            UserRole.Customer);

        context.Users.Add(customer);
        await context.SaveChangesAsync();

        customer.UpdateProfile(
            "New Name",
            "01012345678",
            "customer@test.com");

        var repository = new UserRepository(context);
        await repository.SaveAsync(customer);

        context.ChangeTracker.Clear();

        var savedUser = await context.Users
            .AsNoTracking()
            .FirstAsync(x => x.Id == customer.Id);

        Assert.Equal("New Name", savedUser.FullName);
    }
}
