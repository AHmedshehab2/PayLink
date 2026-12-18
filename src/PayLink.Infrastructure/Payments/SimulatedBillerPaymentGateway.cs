using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using PayLink.Infrastructure.Data;

namespace PayLink.Infrastructure.Payments;

public enum BillerPaymentOutcome
{
    Succeeded,
    Failed,
    Unknown
}

public sealed record BillerPaymentResult(
    BillerPaymentOutcome Outcome,
    string? TransactionReference,
    string? FailureReason);

public interface IBillerPaymentGateway
{
    Task<BillerPaymentResult> PayAsync(
        Guid billerServiceId,
        string accountIdentifier,
        decimal amount,
        CancellationToken cancellationToken);
}

public sealed class SimulatedBillerPaymentGateway : IBillerPaymentGateway
{
    private static readonly HttpClient Http = new() { Timeout = TimeSpan.FromSeconds(10) };
    private readonly PayLinkDbContext _db;

    public SimulatedBillerPaymentGateway(PayLinkDbContext db)
    {
        _db = db;
    }

    public async Task<BillerPaymentResult> PayAsync(
        Guid billerServiceId,
        string accountIdentifier,
        decimal amount,
        CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();

        var service = await _db.BillerServices
            .AsNoTracking()
            .Include(s => s.Biller)
            .FirstOrDefaultAsync(s => s.Id == billerServiceId, cancellationToken);

        if (service?.Biller is null || !service.Biller.IsActive)
        {
            return new BillerPaymentResult(
                BillerPaymentOutcome.Failed,
                null,
                "Biller service is unavailable.");
        }

        var baseUrl = service.Biller.BaseUrl.TrimEnd('/');

        // Backward-compatible simulation mode (used by tests / local runs without mock services).
        if (string.IsNullOrWhiteSpace(baseUrl) ||
            baseUrl.StartsWith("simulate", StringComparison.OrdinalIgnoreCase) ||
            baseUrl.Contains("example.com", StringComparison.OrdinalIgnoreCase) ||
            baseUrl.Contains(".mock", StringComparison.OrdinalIgnoreCase))
        {
            return new BillerPaymentResult(
                BillerPaymentOutcome.Succeeded,
                $"SIM-{Guid.NewGuid():N}",
                null);
        }

        // ElectroCo v2 change request: only ElectroCo integration changes.
        var isElectroCo = string.Equals(service.Biller.Code, "ELECTROCO", StringComparison.OrdinalIgnoreCase)
            || service.Biller.AdapterType.Contains("ElectroCo", StringComparison.OrdinalIgnoreCase);
        if (isElectroCo)
        {
            return await ElectroCoV2PaymentAdapter.PayAsync(Http, baseUrl, accountIdentifier, amount, cancellationToken);
        }

        var request = new
        {
            serviceCode = service.Code,
            accountIdentifier,
            amount,
            reference = $"PL-{Guid.NewGuid():N}"
        };

        try
        {
            using var response = await Http.PostAsJsonAsync($"{baseUrl}/pay", request, cancellationToken);
            var body = await response.Content.ReadAsStringAsync(cancellationToken);

            if (!response.IsSuccessStatusCode)
            {
                string? failureReason = null;
                try
                {
                    using var errorDocument = JsonDocument.Parse(string.IsNullOrWhiteSpace(body) ? "{}" : body);
                    var errorRoot = errorDocument.RootElement;
                    var errorCode = errorRoot.TryGetProperty("error_code", out var codeProperty)
                        ? codeProperty.GetString()
                        : null;
                    var errorMessage = errorRoot.TryGetProperty("message", out var messageProperty)
                        ? messageProperty.GetString()
                        : null;
                    failureReason = string.Join(": ", new[] { errorCode, errorMessage }
                        .Where(value => !string.IsNullOrWhiteSpace(value)));
                }
                catch (JsonException)
                {
                    // Keep the status-code fallback for non-JSON biller errors.
                }
                return new BillerPaymentResult(
                    BillerPaymentOutcome.Failed,
                    null,
                    string.IsNullOrWhiteSpace(failureReason)
                        ? $"Biller rejected payment ({(int)response.StatusCode})."
                        : $"Biller rejected payment: {failureReason}");
            }

            using var doc = JsonDocument.Parse(string.IsNullOrWhiteSpace(body) ? "{}" : body);
            var root = doc.RootElement;

            var status = root.TryGetProperty("status", out var statusProp)
                ? statusProp.GetString()
                : "ok";

            var txRef = root.TryGetProperty("transactionReference", out var txProp)
                ? txProp.GetString()
                : (root.TryGetProperty("transaction_ref", out var txProp2) ? txProp2.GetString() : null);

            if (string.Equals(status, "failed", StringComparison.OrdinalIgnoreCase) ||
                string.Equals(status, "error", StringComparison.OrdinalIgnoreCase))
            {
                var reason = root.TryGetProperty("message", out var msg) ? msg.GetString() : "Biller reported failure.";
                return new BillerPaymentResult(BillerPaymentOutcome.Failed, txRef, reason);
            }

            return new BillerPaymentResult(
                BillerPaymentOutcome.Succeeded,
                string.IsNullOrWhiteSpace(txRef) ? $"SIM-{Guid.NewGuid():N}" : txRef,
                null);
        }
        catch (TaskCanceledException)
        {
            return new BillerPaymentResult(
                BillerPaymentOutcome.Unknown,
                null,
                "No definite response received from biller (timeout).");
        }
        catch (HttpRequestException)
        {
            return new BillerPaymentResult(
                BillerPaymentOutcome.Unknown,
                null,
                "No definite response received from biller (network error).");
        }
        catch (JsonException)
        {
            return new BillerPaymentResult(
                BillerPaymentOutcome.Unknown,
                null,
                "Biller returned an unreadable response.");
        }
    }
}
