
using PayLink.Domain.Common;
using PayLink.Domain.Enums;
using PayLink.Domain.Exceptions;

namespace PayLink.Domain.Entities;

public class BillerService : BaseEntity
{
    public Guid BillerId { get; private set; }
    public string Code { get; private set; } = null!;
    public string Name { get; private set; } = null!;
    public string RequiredFieldsJson { get; private set; } = "[]";
    public decimal MinAmount { get; private set; }
    public decimal MaxAmount { get; private set; }
    public FeeType FeeType { get; private set; }
    public decimal FeeValue { get; private set; }
    public decimal? MinFee { get; private set; }
    public decimal? TierThreshold { get; private set; }
    public decimal? TierFeeAboveThreshold { get; private set; }
    public bool IsActive { get; private set; }

    public Biller? Biller { get; private set; }

    private BillerService() { }

    public BillerService(
        Guid id,
        Guid billerId,
        string code,
        string name,
        string requiredFieldsJson,
        decimal minAmount,
        decimal maxAmount,
        FeeType feeType,
        decimal feeValue,
        decimal? minFee = null,
        decimal? tierThreshold = null,
        decimal? tierFeeAboveThreshold = null) : base(id)
    {
        if (billerId == Guid.Empty)
            throw new DomainValidationException("Biller id is required.");

        if (string.IsNullOrWhiteSpace(code))
            throw new DomainValidationException("Service code is required.");

        if (string.IsNullOrWhiteSpace(name))
            throw new DomainValidationException("Service name is required.");

        if (minAmount <= 0)
            throw new DomainValidationException("Minimum amount must be greater than zero.");

        if (maxAmount < minAmount)
            throw new DomainValidationException("Maximum amount must be greater than or equal to minimum amount.");

        if (feeValue < 0)
            throw new DomainValidationException("Fee value cannot be negative.");

        if (minFee.HasValue && minFee.Value < 0)
            throw new DomainValidationException("Minimum fee cannot be negative.");

        if (tierThreshold.HasValue && tierThreshold.Value < 0)
            throw new DomainValidationException("Tier threshold cannot be negative.");

        if (tierFeeAboveThreshold.HasValue && tierFeeAboveThreshold.Value < 0)
            throw new DomainValidationException("Tier fee above threshold cannot be negative.");

        // Validate fee type
        if (!Enum.IsDefined(feeType))
            throw new DomainValidationException("Invalid fee type.");

        // Validate tiered fee configuration
        if (feeType == FeeType.Tiered && !tierThreshold.HasValue)
            throw new DomainValidationException("Tier threshold is required for tiered fees.");

        if (feeType == FeeType.Tiered && !tierFeeAboveThreshold.HasValue)
            throw new DomainValidationException("Tier fee above threshold is required for tiered fees.");

        BillerId = billerId;
        Code = code.Trim().ToUpperInvariant();
        Name = name.Trim();
        RequiredFieldsJson = string.IsNullOrWhiteSpace(requiredFieldsJson) ? "[]" : requiredFieldsJson;
        MinAmount = minAmount;
        MaxAmount = maxAmount;
        FeeType = feeType;
        FeeValue = feeValue;
        MinFee = minFee;
        TierThreshold = tierThreshold;
        TierFeeAboveThreshold = tierFeeAboveThreshold;
        IsActive = true;
    }

    public decimal CalculateFee(decimal billAmount)
    {
        if (billAmount < MinAmount || billAmount > MaxAmount)
            throw new DomainValidationException("Bill amount is outside the allowed service range.");

        var fee = FeeType switch
        {
            FeeType.Fixed => FeeValue,
            FeeType.Percentage => billAmount * (FeeValue / 100m),
            FeeType.Tiered => billAmount <= TierThreshold!.Value
                ? FeeValue
                : TierFeeAboveThreshold!.Value,
            _ => throw new DomainException("Unsupported fee type.")
        };

        if (MinFee.HasValue && fee < MinFee.Value)
            fee = MinFee.Value;

        return decimal.Round(fee, 2, MidpointRounding.AwayFromZero);
    }

    public void Activate() => IsActive = true;

    public void Disable() => IsActive = false;
}
