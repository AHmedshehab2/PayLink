using System.Net;
using System.Text;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using PayLink.Domain.Entities;
using PayLink.Domain.Enums;
using PayLink.Infrastructure.Data;

namespace PayLink.Tests;

public sealed class OperationsApiTests
{
    [Fact]
    public async Task SettlementUpload_ReconcilesCsvAndTotalsRouteResponds()
    {
        var databaseName = Guid.NewGuid().ToString();
        using var factory = new WebApplicationFactory<Program>().WithWebHostBuilder(webHost =>
        {
            webHost.ConfigureServices(services =>
            {
                services.RemoveAll<PayLinkDbContext>();
                services.RemoveAll<DbContextOptions<PayLinkDbContext>>();
                services.RemoveAll<IDbContextOptionsConfiguration<PayLinkDbContext>>();
                services.AddDbContext<PayLinkDbContext>(options => options
                    .UseInMemoryDatabase(databaseName)
                    .ConfigureWarnings(warnings => warnings.Ignore(InMemoryEventId.TransactionIgnoredWarning)));
            });
        });
        using var client = factory.CreateClient();

        Guid billerId;
        using (var scope = factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<PayLinkDbContext>();
            var biller = new Biller(Guid.NewGuid(), "POWER", "Power Co", BillerCategory.Electricity, "Mock", "http://localhost");
            billerId = biller.Id;
            db.Billers.Add(biller);
            await db.SaveChangesAsync();
        }

        using var content = new StringContent(
            "reference,status,bill_amount\nTX-001,SUCCESS,100.00\n",
            Encoding.UTF8,
            "text/csv");
        using var request = new HttpRequestMessage(
            HttpMethod.Post,
            $"/api/operations/billers/{billerId}/settlement?settlementDate=2026-12-17")
        {
            Content = content
        };
        request.Headers.TryAddWithoutValidation("X-File-Name", "settlement.csv");
        using var upload = await client.SendAsync(request);

        Assert.Equal(HttpStatusCode.OK, upload.StatusCode);
        var report = await upload.Content.ReadAsStringAsync();
        Assert.Contains("UnmatchedBillerRecord", report);

        using var totals = await client.GetAsync("/api/operations/payment-totals?date=2026-12-17");
        Assert.Equal(HttpStatusCode.OK, totals.StatusCode);
        Assert.Contains("billers", await totals.Content.ReadAsStringAsync());
    }
}
