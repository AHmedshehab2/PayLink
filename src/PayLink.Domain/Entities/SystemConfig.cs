using PayLink.Domain.Enums;
using PayLink.Domain.Exceptions;

namespace PayLink.Domain.Entities;

public class SystemConfig
{
    public string ConfigKey { get; private set; } = null!;
    public string ConfigValue { get; private set; } = null!;
    public string ValueType { get; private set; } = null!;
    public string Description { get; private set; } = null!;
    public Guid? UpdatedBy { get; private set; }
    public DateTimeOffset UpdatedAt { get; private set; }

    public User? UpdatedByUser { get; private set; }

    private SystemConfig() { }

    public SystemConfig(string configKey, string configValue, string valueType, string description, Guid? updatedBy = null)
    {
        if (string.IsNullOrWhiteSpace(configKey))
            throw new DomainValidationException("Config key is required.");
        if (string.IsNullOrWhiteSpace(configValue))
            throw new DomainValidationException("Config value is required.");
        if (string.IsNullOrWhiteSpace(valueType))
            throw new DomainValidationException("Value type is required.");

        ConfigKey = configKey.Trim();
        ConfigValue = configValue.Trim();
        ValueType = valueType.Trim();
        Description = description?.Trim() ?? string.Empty;
        UpdatedBy = updatedBy;
        UpdatedAt = DateTimeOffset.UtcNow;
    }

    public void UpdateValue(string value, Guid updatedBy, string? description = null)
    {
        if (string.IsNullOrWhiteSpace(value))
            throw new DomainValidationException("Config value is required.");
        if (updatedBy == Guid.Empty)
            throw new DomainValidationException("Updated by user id is required.");

        ConfigValue = value.Trim();
        UpdatedBy = updatedBy;
        if (description is not null)
            Description = description.Trim();
        UpdatedAt = DateTimeOffset.UtcNow;
    }
}