using Microsoft.EntityFrameworkCore;
using PayLink.Domain.Entities;
using PayLink.Domain.Enums;

namespace PayLink.Infrastructure.Data;

public static class PayLinkDbSeeder
{
    public static async Task SeedAsync(PayLinkDbContext db, CancellationToken cancellationToken = default)
    {
        await db.Database.MigrateAsync(cancellationToken);

        if (!await db.Billers.AnyAsync(cancellationToken))
        {
            var electroCo = new Biller(
                Guid.Parse("11111111-1111-1111-1111-111111111111"),
                "ELECTROCO",
                "ElectroCo",
                BillerCategory.Electricity,
                "ElectroCoAdapter",
                "http://electroco-mock:8080");

            var aquaCo = new Biller(
                Guid.Parse("22222222-2222-2222-2222-222222222222"),
                "AQUACO",
                "AquaCo",
                BillerCategory.Water,
                "AquaCoAdapter",
                "http://aquaco-mock:8080");

            var topUpNet = new Biller(
                Guid.Parse("33333333-3333-3333-3333-333333333333"),
                "TOPUPNET",
                "TopUpNet",
                BillerCategory.Mobile,
                "TopUpNetAdapter",
                "http://topupnet-mock:8080");

            db.Billers.AddRange(electroCo, aquaCo, topUpNet);

            db.BillerServices.AddRange(
                new BillerService(
                    Guid.Parse("11111111-1111-1111-1111-111111111112"),
                    electroCo.Id,
                    "ELEC_BILL",
                    "Electricity Bill Payment",
                    "[{\"name\":\"meterNumber\",\"type\":\"string\",\"label\":\"Meter Number\"}]",
                    10m, 10000m, FeeType.Fixed, 2.50m),

                new BillerService(
                    Guid.Parse("22222222-2222-2222-2222-222222222223"),
                    aquaCo.Id,
                    "WATER_BILL",
                    "Water Bill Payment",
                    "[{\"name\":\"accountNumber\",\"type\":\"string\",\"label\":\"Account Number\"}]",
                    10m, 10000m, FeeType.Percentage, 1.0m, 2.00m),

                new BillerService(
                    Guid.Parse("33333333-3333-3333-3333-333333333334"),
                    topUpNet.Id,
                    "MOBILE_TOPUP",
                    "Mobile Top-up",
                    "[{\"name\":\"phoneNumber\",\"type\":\"string\",\"label\":\"Phone Number\"}]",
                    5m, 1000m, FeeType.Fixed, 1.00m));

            await db.SaveChangesAsync(cancellationToken);
        }

        // Seed default system config keys (idempotent)
        await EnsureConfigAsync(db, "daily_limit_basic", "5000", "decimal", "Daily payment limit for Basic verified customers (EGP).", cancellationToken);
        await EnsureConfigAsync(db, "daily_limit_verified", "30000", "decimal", "Daily payment limit for Verified customers (EGP).", cancellationToken);
        await EnsureConfigAsync(db, "agent_commission_percentage", "0.5", "decimal", "Agent commission percentage per completed payment.", cancellationToken);
    }

    private static async Task EnsureConfigAsync(PayLinkDbContext db, string key, string value, string valueType, string description, CancellationToken ct)
    {
        if (await db.SystemConfigs.AnyAsync(c => c.ConfigKey == key, ct)) return;
        db.SystemConfigs.Add(new SystemConfig(key, value, valueType, description));
        await db.SaveChangesAsync(ct);
    }
}
