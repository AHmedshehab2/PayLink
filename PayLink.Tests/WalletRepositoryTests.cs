
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage.ValueConversion;
using PayLink.Domain.Entities;
using PayLink.Domain.Enums;
using PayLink.Infrastructure.Data;
using PayLink.Infrastructure.Wallets;

namespace PayLink.Tests;

public class WalletRepositoryTests
{
    // SQLite test context:
    // Stores DateTimeOffset as ticks so SQLite can sort it correctly.
    private sealed class SqlitePayLinkDbContext(
        DbContextOptions<PayLinkDbContext> options)
        : PayLinkDbContext(options)
    {
        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            base.OnModelCreating(modelBuilder);

            var dateTimeOffsetConverter =
                new ValueConverter<DateTimeOffset, long>(
                    value => value.UtcDateTime.Ticks,
                    value => new DateTimeOffset(value, TimeSpan.Zero));

            modelBuilder.Entity<LedgerEntry>()
                .Property(entry => entry.CreatedAt)
                .HasConversion(dateTimeOffsetConverter);
        }
    }

    private static async Task<(
        SqliteConnection Connection,
        SqlitePayLinkDbContext Context)>
        CreateDatabaseAsync()
    {
        var connection = new SqliteConnection("Data Source=:memory:");
        await connection.OpenAsync();

        var options = new DbContextOptionsBuilder<PayLinkDbContext>()
            .UseSqlite(connection)
            .LogTo(Console.WriteLine)
            .EnableSensitiveDataLogging()
            .Options;

        var context = new SqlitePayLinkDbContext(options);

        await context.Database.EnsureCreatedAsync();

        return (connection, context);
    }

    private static async Task<(User Customer, Wallet Wallet)> SeedWalletAsync(
        PayLinkDbContext context)
    {
        var customer = new User(
            Guid.NewGuid(),
            "Test Customer",
            "01012345678",
            "customer@test.com",
            "hashed-password",
            UserRole.Customer);

        var wallet = new Wallet(Guid.NewGuid(), customer.Id);

        wallet.TopUp(500m, TopUpMethod.Card, "INITIAL-001");

        context.Users.Add(customer);
        context.Wallets.Add(wallet);

        await context.SaveChangesAsync();

        return (customer, wallet);
    }

    [Fact]
    public async Task GetByCustomerIdWithLedger_ShouldReturnWalletAndLedger()
    {
        var (connection, context) = await CreateDatabaseAsync();
        await using var connectionScope = connection;
        await using var contextScope = context;

        var (customer, wallet) = await SeedWalletAsync(context);
        var repository = new WalletReadRepository(context);

        var result =
            await repository.GetByCustomerIdWithLedgerAsync(customer.Id);

        Assert.NotNull(result);
        Assert.Equal(wallet.Id, result.Id);
        Assert.Single(result.LedgerEntries);
    }

    [Fact]
    public async Task CustomerHasWallet_ShouldReturnTrueWhenWalletExists()
    {
        var (connection, context) = await CreateDatabaseAsync();
        await using var connectionScope = connection;
        await using var contextScope = context;

        var (customer, _) = await SeedWalletAsync(context);
        var repository = new WalletReadRepository(context);

        var result = await repository.CustomerHasWalletAsync(customer.Id);

        Assert.True(result);
    }

    [Fact]
    public async Task CustomerHasWallet_ShouldReturnFalseWhenWalletDoesNotExist()
    {
        var (connection, context) = await CreateDatabaseAsync();
        await using var connectionScope = connection;
        await using var contextScope = context;

        var repository = new WalletReadRepository(context);

        var result =
            await repository.CustomerHasWalletAsync(Guid.NewGuid());

        Assert.False(result);
    }

    [Fact]
    public async Task GetLedgerHistory_ShouldReturnNewestEntriesFirst()
    {
        var (connection, context) = await CreateDatabaseAsync();
        await using var connectionScope = connection;
        await using var contextScope = context;

        var (customer, wallet) = await SeedWalletAsync(context);

        wallet.TopUp(100m, TopUpMethod.Card, "SECOND-001");
        wallet.TopUp(200m, TopUpMethod.Card, "THIRD-001");

        await context.SaveChangesAsync();

        var repository = new WalletReadRepository(context);

        var result = await repository.GetLedgerHistoryForCustomerAsync(
            customer.Id, 0, 10);

        Assert.Equal(3, result.Count);
        Assert.Equal("THIRD-001", result[0].Reference);
        Assert.Equal("SECOND-001", result[1].Reference);
        Assert.Equal("INITIAL-001", result[2].Reference);
    }

    [Fact]
    public async Task GetLedgerHistory_ShouldApplyPagination()
    {
        var (connection, context) = await CreateDatabaseAsync();
        await using var connectionScope = connection;
        await using var contextScope = context;

        var (customer, wallet) = await SeedWalletAsync(context);

        wallet.TopUp(100m, TopUpMethod.Card, "SECOND-001");
        wallet.TopUp(200m, TopUpMethod.Card, "THIRD-001");

        await context.SaveChangesAsync();

        var repository = new WalletReadRepository(context);

        var result = await repository.GetLedgerHistoryForCustomerAsync(
            customer.Id, 1, 1);

        Assert.Single(result);
        Assert.Equal("SECOND-001", result[0].Reference);
    }

    [Fact]
    public async Task GetLedgerHistory_ShouldRejectNegativeSkip()
    {
        var (connection, context) = await CreateDatabaseAsync();
        await using var connectionScope = connection;
        await using var contextScope = context;

        var repository = new WalletReadRepository(context);

        await Assert.ThrowsAsync<ArgumentOutOfRangeException>(
            () => repository.GetLedgerHistoryForCustomerAsync(
                Guid.NewGuid(), -1, 10));
    }

    [Fact]
    public async Task GetLedgerHistory_ShouldRejectZeroTake()
    {
        var (connection, context) = await CreateDatabaseAsync();
        await using var connectionScope = connection;
        await using var contextScope = context;

        var repository = new WalletReadRepository(context);

        await Assert.ThrowsAsync<ArgumentOutOfRangeException>(
            () => repository.GetLedgerHistoryForCustomerAsync(
                Guid.NewGuid(), 0, 0));
    }

    [Fact]
    public async Task TopUpRepository_ShouldPersistTopUpAndLedgerTogether()
    {
        var (connection, context) = await CreateDatabaseAsync();
        await using var connectionScope = connection;
        await using var contextScope = context;

        var (customer, _) = await SeedWalletAsync(context);
        var repository = new WalletTopUpRepository(context);

        var trackedWallet =
            await repository.GetByCustomerIdForUpdateAsync(customer.Id);

        Assert.NotNull(trackedWallet);

        trackedWallet.TopUp(250m, TopUpMethod.Card, "TOPUP-002");

        await repository.SaveAsync(trackedWallet);

        context.ChangeTracker.Clear();

        var savedWallet = await context.Wallets
            .Include(wallet => wallet.TopUps)
            .Include(wallet => wallet.LedgerEntries)
            .FirstAsync(wallet => wallet.UserId == customer.Id);

        Assert.Equal(750m, savedWallet.GetAvailableBalance());
        Assert.Equal(2, savedWallet.TopUps.Count);
        Assert.Equal(2, savedWallet.LedgerEntries.Count);
    }

    [Fact]
    public async Task TopUpRepository_ShouldReturnTrackedWalletForUpdate()
    {
        var (connection, context) = await CreateDatabaseAsync();
        await using var connectionScope = connection;
        await using var contextScope = context;

        var (customer, _) = await SeedWalletAsync(context);
        var repository = new WalletTopUpRepository(context);

        var result =
            await repository.GetByCustomerIdForUpdateAsync(customer.Id);

        Assert.NotNull(result);

        Assert.Equal(
            EntityState.Unchanged,
            context.Entry(result).State);
    }
}
