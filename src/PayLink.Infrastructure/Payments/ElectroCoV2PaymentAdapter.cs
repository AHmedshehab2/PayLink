using System.Net.Http.Json;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;

namespace PayLink.Infrastructure.Payments;

/// <summary>
/// ElectroCo API v2 integration (Phase 2 change request): field names changed, amounts in piasters, requests signed.
/// Kept isolated so other biller integrations remain unchanged.
/// </summary>
internal static class ElectroCoV2PaymentAdapter
{
    private const string SharedSecret = "electroco-secret";

    public static async Task<BillerPaymentResult> PayAsync(
        HttpClient http,
        string baseUrl,
        string accountIdentifier,
        decimal amountEgp,
        CancellationToken cancellationToken)
    {
        var meterNumber = accountIdentifier.Trim();
        var amountPiasters = (long)decimal.Round(amountEgp * 100m, 0, MidpointRounding.AwayFromZero);
        var reference = $"PL-{Guid.NewGuid():N}";
        var signature = Sign(meterNumber, amountPiasters, reference);

        var payload = new
        {
            meter_number = meterNumber,
            amount_piasters = amountPiasters,
            reference,
            signature
        };

        try
        {
            using var response = await http.PostAsJsonAsync($"{baseUrl}/pay", payload, cancellationToken);
            var body = await response.Content.ReadAsStringAsync(cancellationToken);

            if (!response.IsSuccessStatusCode)
            {
                return new BillerPaymentResult(BillerPaymentOutcome.Failed, null, $"ElectroCo v2 rejected payment ({(int)response.StatusCode}).");
            }

            using var doc = JsonDocument.Parse(string.IsNullOrWhiteSpace(body) ? "{}" : body);
            var root = doc.RootElement;
            var status = root.TryGetProperty("status", out var s) ? s.GetString() : "ok";
            var txRef = root.TryGetProperty("transaction_ref", out var tx) ? tx.GetString() : null;

            if (string.Equals(status, "failed", StringComparison.OrdinalIgnoreCase) ||
                string.Equals(status, "error", StringComparison.OrdinalIgnoreCase))
            {
                var reason = root.TryGetProperty("message", out var msg) ? msg.GetString() : "ElectroCo v2 reported failure.";
                return new BillerPaymentResult(BillerPaymentOutcome.Failed, txRef, reason);
            }

            return new BillerPaymentResult(BillerPaymentOutcome.Succeeded, string.IsNullOrWhiteSpace(txRef) ? $"ELECTROCO-{Guid.NewGuid():N}" : txRef, null);
        }
        catch (TaskCanceledException)
        {
            return new BillerPaymentResult(BillerPaymentOutcome.Unknown, null, "No definite response received from biller (timeout).");
        }
        catch (HttpRequestException)
        {
            return new BillerPaymentResult(BillerPaymentOutcome.Unknown, null, "No definite response received from biller (network error).");
        }
        catch (JsonException)
        {
            return new BillerPaymentResult(BillerPaymentOutcome.Unknown, null, "Biller returned an unreadable response.");
        }
    }

    private static string Sign(string meterNumber, long amountPiasters, string reference)
    {
        var raw = $"{meterNumber}:{amountPiasters}:{reference}";
        var bytes = HMACSHA256.HashData(Encoding.UTF8.GetBytes(SharedSecret), Encoding.UTF8.GetBytes(raw));
        return Convert.ToHexString(bytes).ToLowerInvariant();
    }
}
