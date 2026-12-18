using System.Text.Json;
using PayLink.Application.Common.Exceptions;
using PayLink.Application.Fees;

namespace PayLink.Application.Billers;

public sealed class BillInquiryHandler : IBillInquiryHandler
{
    private readonly IBillerRepository _billerRepository;
    private readonly IFeeCalculationService _feeCalculationService;

    public BillInquiryHandler(
        IBillerRepository billerRepository,
        IFeeCalculationService feeCalculationService)
    {
        _billerRepository = billerRepository;
        _feeCalculationService = feeCalculationService;
    }

    public async Task<BillInquiryDto> HandleAsync(
        BillInquiryQuery query,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(query);
        if (query.BillerServiceId == Guid.Empty)
            throw new ApplicationValidationException("Biller service ID is required.");
        if (string.IsNullOrWhiteSpace(query.AccountIdentifier))
            throw new ApplicationValidationException("Account identifier is required.");
        if (query.BillAmount <= 0)
            throw new ApplicationValidationException("Bill amount must be greater than zero.");

        var service = await _billerRepository.GetServiceByIdAsync(query.BillerServiceId, cancellationToken)
            ?? throw new ApplicationNotFoundException("Biller service was not found.");

        if (!service.IsActive || service.Biller is null || !service.Biller.IsActive)
            throw new ApplicationValidationException("Biller service is currently inactive.");

        var feeResult = await _feeCalculationService.CalculateAsync(
            service.Id,
            query.BillAmount,
            cancellationToken);

        var requiredFields = JsonSerializer.Deserialize<JsonElement>(
            string.IsNullOrWhiteSpace(service.RequiredFieldsJson) ? "[]" : service.RequiredFieldsJson);

        return new BillInquiryDto(
            service.Id,
            service.Biller.Code,
            service.Code,
            query.AccountIdentifier.Trim(),
            query.BillAmount,
            feeResult.FeeAmount,
            query.BillAmount + feeResult.FeeAmount,
            feeResult.PromotionApplied,
            requiredFields);
    }
}
