namespace PayLink.Application.SystemConfigs;

public sealed record SystemConfigDto(
    string ConfigKey,
    string ConfigValue,
    string ValueType,
    string Description,
    Guid? UpdatedBy,
    DateTimeOffset UpdatedAt);

public interface ISystemConfigService
{
    Task<string?> GetValueAsync(
        string configKey,
        CancellationToken cancellationToken = default);

    Task<IReadOnlyList<SystemConfigDto>> GetAllAsync(
        CancellationToken cancellationToken = default);

    Task SetValueAsync(
        string configKey,
        string configValue,
        Guid updatedBy,
        CancellationToken cancellationToken = default);
}
