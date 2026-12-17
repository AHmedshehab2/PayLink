using PayLink.Domain.Exceptions;
using PayLink.Domain.Entities;
using PayLink.Domain.Enums;

namespace PayLink.Tests;

public class BillerServiceTests
{
    [Fact]
    public void CalculateFee_FixedFee_ReturnsFixedValue()
    {
        var service = new BillerService(
            Guid.NewGuid(), Guid.NewGuid(),
            "ELEC001", "Electricity", "[]",
            10m, 1000m, FeeType.Fixed, 10m
        );

        var fee = service.CalculateFee(500m);

        Assert.Equal(10m, fee);
    }

    [Fact]
    public void CalculateFee_PercentageFee_ReturnsCorrectValue()
    {
        var service = new BillerService(
            Guid.NewGuid(), Guid.NewGuid(),
            "ELEC001", "Electricity", "[]",
            10m, 1000m, FeeType.Percentage, 2m
        );

        var fee = service.CalculateFee(500m);

        Assert.Equal(10m, fee);
    }

    [Fact]
    public void CalculateFee_TieredFee_BelowThreshold_ReturnsBaseFee()
    {
        var service = new BillerService(
            Guid.NewGuid(), Guid.NewGuid(),
            "ELEC001", "Electricity", "[]",
            10m, 1000m, FeeType.Tiered, 5m,
            tierThreshold: 500m,
            tierFeeAboveThreshold: 10m
        );

        var fee = service.CalculateFee(400m);

        Assert.Equal(5m, fee);
    }

    [Fact]
    public void CalculateFee_TieredFee_AboveThreshold_ReturnsHigherFee()
    {
        var service = new BillerService(
            Guid.NewGuid(), Guid.NewGuid(),
            "ELEC001", "Electricity", "[]",
            10m, 1000m, FeeType.Tiered, 5m,
            tierThreshold: 500m,
            tierFeeAboveThreshold: 10m
        );

        var fee = service.CalculateFee(600m);

        Assert.Equal(10m, fee);
    }

   [Fact]
    public void Constructor_NegativeFeeValue_ThrowsException()
    {
        Assert.Throws<DomainValidationException>(() =>
            new BillerService(
                Guid.NewGuid(), Guid.NewGuid(),
                "ELEC001", "Electricity", "[]",
                10m, 1000m, FeeType.Fixed, -5m
            )
        );
    }

    [Fact]
    public void Constructor_NegativeMinFee_ThrowsException()
    {
        Assert.Throws<DomainValidationException>(() =>
            new BillerService(
                Guid.NewGuid(), Guid.NewGuid(),
                "ELEC001", "Electricity", "[]",
                10m, 1000m, FeeType.Fixed, 5m,
                minFee: -2m
            )
        );
    }

    [Fact]
    public void CalculateFee_AmountOutsideRange_ThrowsException()
    {
        var service = new BillerService(
            Guid.NewGuid(), Guid.NewGuid(),
            "ELEC001", "Electricity", "[]",
            10m, 1000m, FeeType.Fixed, 5m
        );

        Assert.Throws<DomainValidationException>(() =>
            service.CalculateFee(5m)
        );
    }
        [Fact]
    public void Constructor_TieredFeeWithoutThreshold_ThrowsException()
    {
        Assert.Throws<DomainValidationException>(() =>
            new BillerService(
                Guid.NewGuid(), Guid.NewGuid(),
                "ELEC001", "Electricity", "[]",
                10m, 1000m, FeeType.Tiered, 5m,
                tierFeeAboveThreshold: 10m
            )
        );
    }

    [Fact]
    public void Constructor_TieredFeeWithoutHigherFee_ThrowsException()
    {
        Assert.Throws<DomainValidationException>(() =>
            new BillerService(
                Guid.NewGuid(), Guid.NewGuid(),
                "ELEC001", "Electricity", "[]",
                10m, 1000m, FeeType.Tiered, 5m,
                tierThreshold: 500m
            )
        );
    }
}