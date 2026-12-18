using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using PayLink.Infrastructure.Data;

namespace PayLink.Tests;

public class SqliteDatabaseTests
{
    [Fact]
    public async Task EnsureCreated_CreatesSchema()
    {
        await using var connection = new SqliteConnection("Data Source=:memory:");
        await connection.OpenAsync();

        var options = new DbContextOptionsBuilder<PayLinkDbContext>()
            .UseSqlite(connection)
            .Options;

        await using var db = new PayLinkDbContext(options);

        var created = await db.Database.EnsureCreatedAsync();

        Assert.True(created);
        Assert.True(await db.Database.CanConnectAsync());
    }
}
