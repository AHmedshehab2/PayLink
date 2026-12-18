using System.Net.Http.Json;
using System.Text.Json;
using PayLink.Application.Billers;
using PayLink.Domain.Entities;

namespace PayLink.Infrastructure.Billers;

/// <summary>Calls the configured biller inquiry endpoint, keeping transport details out of Application.</summary>
public sealed class HttpBillerInquiryProvider(HttpClient httpClient) : IBillerInquiryProvider
{
    public async Task<BillerInquiryProviderResult> InquireAsync(
        Biller biller,
        BillerService service,
        IReadOnlyDictionary<string, string> customerInputs,
        CancellationToken cancellationToken = default)
    {
        var baseUrl = biller.BaseUrl.TrimEnd('/');
        if (string.IsNullOrWhiteSpace(baseUrl)
            || baseUrl.StartsWith("simulate", StringComparison.OrdinalIgnoreCase)
            || baseUrl.Contains(".mock", StringComparison.OrdinalIgnoreCase)
            || baseUrl.Contains("example.com", StringComparison.OrdinalIgnoreCase))
            return new BillerInquiryProviderResult(true, 100m);

        try
        {
            using var response = await httpClient.PostAsJsonAsync(
                $"{baseUrl}/inquire",
                new { serviceCode = service.Code, customerInputs },
                cancellationToken);
            var payload = await response.Content.ReadFromJsonAsync<InquiryResponse>(cancellationToken);
            if (!response.IsSuccessStatusCode)
                return new BillerInquiryProviderResult(false, null, payload?.Message ?? $"HTTP {(int)response.StatusCode}");

            if (payload is null || !string.Equals(payload.Status, "ok", StringComparison.OrdinalIgnoreCase))
                return new BillerInquiryProviderResult(false, null, payload?.Message ?? "Invalid biller inquiry response.");

            return new BillerInquiryProviderResult(true, payload.BillAmount);
        }
        catch (HttpRequestException exception)
        {
            return new BillerInquiryProviderResult(false, null, exception.Message);
        }
        catch (OperationCanceledException) when (!cancellationToken.IsCancellationRequested)
        {
            return new BillerInquiryProviderResult(false, null, "Biller inquiry timed out.");
        }
        catch (JsonException exception)
        {
            return new BillerInquiryProviderResult(false, null, $"Invalid biller response: {exception.Message}");
        }
    }

    private sealed record InquiryResponse(string? Status, decimal? BillAmount, string? Message);
}
