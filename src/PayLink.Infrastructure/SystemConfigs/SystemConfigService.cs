using Microsoft.EntityFrameworkCore;
using PayLink.Application.SystemConfigs;
using PayLink.Domain.Exceptions;
using PayLink.Infrastructure.Data;

namespace PayLink.Infrastructure.SystemConfigs;

public sealed class SystemConfigService : ISystemConfigService
{
    private readonly PayLinkDbContext _context;

    public SystemConfigService(PayLinkDbContext context)
    {
        _context = context;
    }

    public async Task<string?> GetValueAsync(
        string configKey,
        CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(configKey))
            throw new DomainValidationException("Config key is required.");

        var config = await _context.SystemConfigs
            .AsNoTracking()
            .FirstOrDefaultAsync(
                x => x.ConfigKey == configKey.Trim(),
                cancellationToken);

        return config?.ConfigValue;
    }

    public async Task<IReadOnlyList<SystemConfigDto>> GetAllAsync(
        CancellationToken cancellationToken = default)
    {
        return await _context.SystemConfigs
            .AsNoTracking()
            .OrderBy(c => c.ConfigKey)
            .Select(c => new SystemConfigDto(
                c.ConfigKey,
                c.ConfigValue,
                c.ValueType,
                c.Description,
                c.UpdatedBy,
                c.UpdatedAt))
            .ToListAsync(cancellationToken);
    }

    public async Task SetValueAsync(
        string configKey,
        string configValue,
        Guid updatedBy,
        CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(configKey))
            throw new DomainValidationException("Config key is required.");

        if (updatedBy == Guid.Empty)
            throw new DomainValidationException("Updated by user id is required.");

        var config = await _context.SystemConfigs
            .FirstOrDefaultAsync(
                x => x.ConfigKey == configKey.Trim(),
                cancellationToken);

        if (config is null)
            throw new DomainValidationException("System config was not found.");

        config.UpdateValue(configValue, updatedBy);

        await _context.SaveChangesAsync(cancellationToken);
    }
}
