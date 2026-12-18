namespace PayLink.Application.Billers;

/// <summary>
/// Requests a bill amount from an active biller service. Input keys should match
/// the service's required-fields catalog entries (field name, key, or code).
/// </summary>
public sealed record InquireBillQuery(
    Guid ServiceId,
    IReadOnlyDictionary<string, string> CustomerInputs);

public interface IInquireBillHandler
{
    Task<DTOs.BillInquiryDto> HandleAsync(
        InquireBillQuery query,
        CancellationToken cancellationToken = default);
}
