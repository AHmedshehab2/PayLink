using System.Text.Json;

namespace PayLink.Application.Billers;

public sealed record BillInquiryQuery(
    Guid BillerServiceId,
    string AccountIdentifier,
    decimal BillAmount);

public sealed record BillInquiryDto(
    Guid BillerServiceId,
    string BillerCode,
    string ServiceCode,
    string AccountIdentifier,
    decimal BillAmount,
    decimal ServiceFee,
    decimal TotalAmount,
    bool PromotionApplied,
    JsonElement RequiredFields);

public interface IBillInquiryHandler
{
    Task<BillInquiryDto> HandleAsync(
        BillInquiryQuery query,
        CancellationToken cancellationToken = default);
}
