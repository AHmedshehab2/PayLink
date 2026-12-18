using System.Text.Json;
using PayLink.Application.Billers.DTOs;
using PayLink.Application.Common.Exceptions;
using PayLink.Domain.Entities;
using PayLink.Domain.Exceptions;

namespace PayLink.Application.Billers;

public sealed class BillerInquiryHandler : IInquireBillHandler
{
    private readonly IBillerRepository _billerRepository;
    private readonly IBillerInquiryProvider _inquiryProvider;

    public BillerInquiryHandler(
        IBillerRepository billerRepository,
        IBillerInquiryProvider inquiryProvider)
    {
        _billerRepository = billerRepository;
        _inquiryProvider = inquiryProvider;
    }

    public async Task<DTOs.BillInquiryDto> HandleAsync(
        InquireBillQuery query,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(query);
        if (query.ServiceId == Guid.Empty)
            throw new ApplicationValidationException("A valid service id is required.");

        ValidateInputShape(query.CustomerInputs);

        var service = await _billerRepository.GetActiveServiceAsync(
            query.ServiceId, cancellationToken);
        if (service?.Biller is null)
            throw new ApplicationNotFoundException("The requested biller service is unavailable.");

        ValidateRequiredInputs(service, query.CustomerInputs);

        var providerResult = await _inquiryProvider.InquireAsync(
            service.Biller,
            service,
            query.CustomerInputs,
            cancellationToken);

        if (!providerResult.IsSuccessful)
        {
            var reason = string.IsNullOrWhiteSpace(providerResult.FailureReason)
                ? "The biller refused the inquiry."
                : $"The biller refused the inquiry: {providerResult.FailureReason.Trim()}";
            throw new BillerInquiryFailedException(reason);
        }

        if (!providerResult.BillAmount.HasValue || providerResult.BillAmount.Value <= 0)
            throw new BillerInquiryFailedException("The biller returned an invalid bill amount.");

        var billAmount = decimal.Round(providerResult.BillAmount.Value, 2, MidpointRounding.AwayFromZero);
        decimal serviceFee;
        try
        {
            serviceFee = service.CalculateFee(billAmount);
        }
        catch (DomainValidationException exception)
        {
            throw new BillerInquiryFailedException(
                $"The biller returned an amount that is invalid for this service: {exception.Message}");
        }

        return new DTOs.BillInquiryDto(
            service.Id,
            service.Biller.Name,
            service.Name,
            billAmount,
            serviceFee,
            decimal.Round(billAmount + serviceFee, 2, MidpointRounding.AwayFromZero));
    }

    private static void ValidateInputShape(IReadOnlyDictionary<string, string>? inputs)
    {
        if (inputs is null)
            throw new ApplicationValidationException("Customer inputs are required.");

        foreach (var (key, value) in inputs)
        {
            if (string.IsNullOrWhiteSpace(key) || string.IsNullOrWhiteSpace(value))
                throw new ApplicationValidationException("Customer input names and values cannot be empty.");
        }
    }

    private static void ValidateRequiredInputs(
        BillerService service,
        IReadOnlyDictionary<string, string> inputs)
    {
        JsonDocument document;
        try
        {
            document = JsonDocument.Parse(string.IsNullOrWhiteSpace(service.RequiredFieldsJson)
                ? "[]"
                : service.RequiredFieldsJson);
        }
        catch (JsonException exception)
        {
            throw new ApplicationValidationException(
                $"The required-input definition for service '{service.Code}' is invalid: {exception.Message}");
        }

        using (document)
        {
            if (document.RootElement.ValueKind != JsonValueKind.Array)
                throw new ApplicationValidationException(
                    $"The required-input definition for service '{service.Code}' must be a JSON array.");

            foreach (var field in document.RootElement.EnumerateArray())
            {
                var (name, required) = ReadFieldDefinition(field, service.Code);
                if (required && !inputs.Keys.Any(key => string.Equals(key, name, StringComparison.OrdinalIgnoreCase)))
                    throw new ApplicationValidationException($"The '{name}' input is required for this service.");
            }
        }
    }

    private static (string Name, bool Required) ReadFieldDefinition(JsonElement field, string serviceCode)
    {
        if (field.ValueKind == JsonValueKind.String)
        {
            var name = field.GetString();
            if (!string.IsNullOrWhiteSpace(name))
                return (name.Trim(), true);
        }
        else if (field.ValueKind == JsonValueKind.Object)
        {
            string? name = null;
            foreach (var propertyName in new[] { "name", "key", "code" })
            {
                if (field.TryGetProperty(propertyName, out var property)
                    && property.ValueKind == JsonValueKind.String
                    && !string.IsNullOrWhiteSpace(property.GetString()))
                {
                    name = property.GetString()!.Trim();
                    break;
                }
            }

            if (name is not null)
            {
                var required = !field.TryGetProperty("required", out var requiredProperty)
                    || requiredProperty.ValueKind != JsonValueKind.False;
                return (name, required);
            }
        }

        throw new ApplicationValidationException(
            $"The required-input definition for service '{serviceCode}' contains an invalid field. " +
            "Use field names as strings or objects with a name, key, or code property.");
    }
}
