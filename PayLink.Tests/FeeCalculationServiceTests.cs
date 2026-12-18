
using Microsoft.EntityFrameworkCore;
using PayLink.Domain.Entities;
using PayLink.Domain.Enums;
using PayLink.Infrastructure.Data;
using PayLink.Infrastructure.Fees;

namespace PayLink.Tests;

public class FeeCalculationServiceTests
{
    private static async Task<(PayLinkDbContext Context, Guid BillerId, Guid ServiceId, Guid AdminId)>
        CreateDatabaseAsync()
    {
        var options = new DbContextOptionsBuilder<PayLinkDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options;

        var context = new PayLinkDbContext(options);

        var billerId = Guid.NewGuid();
        var serviceId = Guid.NewGuid();
        var adminId = Guid.NewGuid();

        var biller = new Biller(
            billerId,
            "TEST",
            "Test Biller",
            BillerCategory.Electricity,
            "TestAdapter",
            "https://example.com");

        var service = new BillerService(
            serviceId,
            billerId,
            "ELECTRICITY",
            "Electricity Service",
            "[]",
            5m,
            10000m,
            FeeType.Fixed,
            2.50m);

        context.Billers.Add(biller);
        context.BillerServices.Add(service);

        await context.SaveChangesAsync();

        return (context, billerId, serviceId, adminId);
    }

    [Fact]
    public async Task CalculateAsync_WithoutPromotion_ReturnsNormalFee()
    {
        var (context, _, serviceId, _) = await CreateDatabaseAsync();

        try
        {
            var service = new FeeCalculationService(context);

            var result = await service.CalculateAsync(serviceId, 100m);

            Assert.Equal(2.50m, result.FeeAmount);
            Assert.False(result.PromotionApplied);
        }
        finally
        {
            await context.DisposeAsync();
        }
    }

    [Fact]
    public async Task CalculateAsync_WithActivePromotion_ReturnsZeroFee()
    {
        var (context, billerId, serviceId, adminId) =
            await CreateDatabaseAsync();

        try
        {
            var now = DateTimeOffset.UtcNow;

            var promotion = new Promotion(
                Guid.NewGuid(),
                billerId,
                "Fee Waiver",
                now.AddDays(-1),
                now.AddDays(1),
                adminId);

            context.Promotions.Add(promotion);
            await context.SaveChangesAsync();

            var service = new FeeCalculationService(context);

            var result = await service.CalculateAsync(serviceId, 100m);

            Assert.Equal(0m, result.FeeAmount);
            Assert.True(result.PromotionApplied);
        }
        finally
        {
            await context.DisposeAsync();
        }
    }

    [Fact]
    public async Task CalculateAsync_WithInactivePromotion_ReturnsNormalFee()
    {
        var (context, billerId, serviceId, adminId) =
            await CreateDatabaseAsync();

        try
        {
            var now = DateTimeOffset.UtcNow;

            var promotion = new Promotion(
                Guid.NewGuid(),
                billerId,
                "Inactive Promotion",
                now.AddDays(-1),
                now.AddDays(1),
                adminId);

            promotion.Deactivate();

            context.Promotions.Add(promotion);
            await context.SaveChangesAsync();

            var service = new FeeCalculationService(context);

            var result = await service.CalculateAsync(serviceId, 100m);

            Assert.Equal(2.50m, result.FeeAmount);
            Assert.False(result.PromotionApplied);
        }
        finally
        {
            await context.DisposeAsync();
        }
    }

    [Fact]
    public async Task CalculateAsync_WithExpiredPromotion_ReturnsNormalFee()
    {
        var (context, billerId, serviceId, adminId) =
            await CreateDatabaseAsync();

        try
        {
            var now = DateTimeOffset.UtcNow;

            var promotion = new Promotion(
                Guid.NewGuid(),
                billerId,
                "Expired Promotion",
                now.AddDays(-3),
                now.AddDays(-1),
                adminId);

            context.Promotions.Add(promotion);
            await context.SaveChangesAsync();

            var service = new FeeCalculationService(context);

            var result = await service.CalculateAsync(serviceId, 100m);

            Assert.Equal(2.50m, result.FeeAmount);
            Assert.False(result.PromotionApplied);
        }
        finally
        {
            await context.DisposeAsync();
        }
    }

    [Fact]
    public async Task CalculateAsync_WithFuturePromotion_ReturnsNormalFee()
    {
        var (context, billerId, serviceId, adminId) =
            await CreateDatabaseAsync();

        try
        {
            var now = DateTimeOffset.UtcNow;

            var promotion = new Promotion(
                Guid.NewGuid(),
                billerId,
                "Future Promotion",
                now.AddDays(1),
                now.AddDays(3),
                adminId);

            context.Promotions.Add(promotion);
            await context.SaveChangesAsync();

            var service = new FeeCalculationService(context);

            var result = await service.CalculateAsync(serviceId, 100m);

            Assert.Equal(2.50m, result.FeeAmount);
            Assert.False(result.PromotionApplied);
        }
        finally
        {
            await context.DisposeAsync();
        }
    }
}

