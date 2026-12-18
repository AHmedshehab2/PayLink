using PayLink.Domain.Entities;

namespace PayLink.Application.Billers;

/// <summary>Integration boundary for biller-specific REST/SOAP inquiry adapters.</summary>
public interface IBillerInquiryProvider
{
    Task<BillerInquiryProviderResult> InquireAsync(
        Biller biller,
        BillerService service,
        IReadOnlyDictionary<string, string> customerInputs,
        CancellationToken cancellationToken = default);
}

public sealed record BillerInquiryProviderResult(
    bool IsSuccessful,
    decimal? BillAmount,
    string? FailureReason = null);
