
namespace PayLink.Application.SystemConfigs;

public interface ISystemConfigService
{
    Task<string?> GetValueAsync(
        string configKey,
        CancellationToken cancellationToken = default);

    Task SetValueAsync(
        string configKey,
        string configValue,
        Guid updatedBy,
        CancellationToken cancellationToken = default);
}
