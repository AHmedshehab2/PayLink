using PayLink.Application.Accounts;
using PayLink.Application.Audit;
using PayLink.Application.Common.Exceptions;
using PayLink.Domain.Entities;
using PayLink.Domain.Enums;

namespace PayLink.Application.Billers;

public sealed class CreateBillerHandler : ICreateBillerHandler
{
    private readonly IBillerRepository _billerRepository;
    private readonly IUserRepository _userRepository;
    private readonly IAuditLogRepository _auditLogRepository;

    public CreateBillerHandler(
        IBillerRepository billerRepository,
        IUserRepository userRepository,
        IAuditLogRepository auditLogRepository)
    {
        _billerRepository = billerRepository;
        _userRepository = userRepository;
        _auditLogRepository = auditLogRepository;
    }

    public async Task<BillerCreatedDto> HandleAsync(
        CreateBillerCommand command,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(command);
        await EnsureAdminAsync(_userRepository, command.AdminUserId, cancellationToken);

        var normalizedCode = (command.Code ?? string.Empty).Trim().ToUpperInvariant();
        if (string.IsNullOrWhiteSpace(normalizedCode))
            throw new ApplicationValidationException("Biller code is required.");

        if (await _billerRepository.ExistsByCodeAsync(normalizedCode, cancellationToken))
            throw new ApplicationConflictException($"Biller with code '{normalizedCode}' already exists.");

        var biller = new Biller(
            Guid.NewGuid(),
            normalizedCode,
            command.Name,
            command.Category,
            command.AdapterType,
            command.BaseUrl);

        await _billerRepository.AddAsync(biller, cancellationToken);

        await _auditLogRepository.AddAsync(
            new AuditLog(
                Guid.NewGuid(),
                command.AdminUserId,
                AuditActorType.Admin,
                "BILLER_CREATED",
                "Biller",
                biller.Id.ToString(),
                $"Created biller {biller.Code}."),
            cancellationToken);

        return new BillerCreatedDto(
            biller.Id,
            biller.Code,
            biller.Name,
            biller.Category.ToString(),
            biller.AdapterType,
            biller.IsActive);
    }

    internal static async Task EnsureAdminAsync(
        IUserRepository userRepository,
        Guid adminUserId,
        CancellationToken cancellationToken)
    {
        if (adminUserId == Guid.Empty)
            throw new ApplicationValidationException("Admin user ID is required.");

        var actor = await userRepository.GetByIdAsync(adminUserId, cancellationToken)
            ?? throw new ApplicationNotFoundException("Admin user was not found.");

        if (actor.Status != UserStatus.Active || actor.Role != UserRole.Admin)
            throw new ApplicationForbiddenException("Only an active administrator can manage billers.");
    }
}

public sealed class AddBillerServiceHandler : IAddBillerServiceHandler
{
    private readonly IBillerRepository _billerRepository;
    private readonly IUserRepository _userRepository;
    private readonly IAuditLogRepository _auditLogRepository;

    public AddBillerServiceHandler(
        IBillerRepository billerRepository,
        IUserRepository userRepository,
        IAuditLogRepository auditLogRepository)
    {
        _billerRepository = billerRepository;
        _userRepository = userRepository;
        _auditLogRepository = auditLogRepository;
    }

    public async Task<BillerServiceCreatedDto> HandleAsync(
        AddBillerServiceCommand command,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(command);
        await CreateBillerHandler.EnsureAdminAsync(_userRepository, command.AdminUserId, cancellationToken);

        var biller = await _billerRepository.GetByIdWithServicesAsync(command.BillerId, cancellationToken)
            ?? throw new ApplicationNotFoundException("Biller was not found.");

        var normalizedCode = (command.Code ?? string.Empty).Trim().ToUpperInvariant();
        if (biller.Services.Any(s => s.Code == normalizedCode))
            throw new ApplicationConflictException($"Service code '{normalizedCode}' already exists for this biller.");

        var service = new BillerService(
            Guid.NewGuid(),
            biller.Id,
            normalizedCode,
            command.Name,
            command.RequiredFieldsJson,
            command.MinAmount,
            command.MaxAmount,
            command.FeeType,
            command.FeeValue,
            command.MinFee,
            command.TierThreshold,
            command.TierFeeAboveThreshold);

        await _billerRepository.AddServiceAsync(service, cancellationToken);

        await _auditLogRepository.AddAsync(
            new AuditLog(
                Guid.NewGuid(),
                command.AdminUserId,
                AuditActorType.Admin,
                "BILLER_SERVICE_CREATED",
                "BillerService",
                service.Id.ToString(),
                $"Added service {service.Code} to biller {biller.Code}."),
            cancellationToken);

        return new BillerServiceCreatedDto(
            service.Id,
            service.BillerId,
            service.Code,
            service.Name,
            service.MinAmount,
            service.MaxAmount,
            service.FeeType.ToString(),
            service.FeeValue,
            service.IsActive);
    }
}

public sealed class SetBillerStatusHandler : ISetBillerStatusHandler
{
    private readonly IBillerRepository _billerRepository;
    private readonly IUserRepository _userRepository;
    private readonly IAuditLogRepository _auditLogRepository;

    public SetBillerStatusHandler(
        IBillerRepository billerRepository,
        IUserRepository userRepository,
        IAuditLogRepository auditLogRepository)
    {
        _billerRepository = billerRepository;
        _userRepository = userRepository;
        _auditLogRepository = auditLogRepository;
    }

    public async Task<BillerCreatedDto> HandleAsync(
        SetBillerStatusCommand command,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(command);
        await CreateBillerHandler.EnsureAdminAsync(_userRepository, command.AdminUserId, cancellationToken);

        var biller = await _billerRepository.GetByIdWithServicesAsync(command.BillerId, cancellationToken)
            ?? throw new ApplicationNotFoundException("Biller was not found.");

        if (command.IsActive)
            biller.Activate();
        else
            biller.Disable();

        await _billerRepository.SaveAsync(cancellationToken);

        await _auditLogRepository.AddAsync(
            new AuditLog(
                Guid.NewGuid(),
                command.AdminUserId,
                AuditActorType.Admin,
                command.IsActive ? "BILLER_ACTIVATED" : "BILLER_DISABLED",
                "Biller",
                biller.Id.ToString(),
                $"Set biller {biller.Code} active={command.IsActive}."),
            cancellationToken);

        return new BillerCreatedDto(
            biller.Id,
            biller.Code,
            biller.Name,
            biller.Category.ToString(),
            biller.AdapterType,
            biller.IsActive);
    }
}
