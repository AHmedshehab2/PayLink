using PayLink.Application.Audit;
using PayLink.Application.Common.Exceptions;
using PayLink.Domain.Entities;
using PayLink.Domain.Enums;

namespace PayLink.Application.Accounts;

public sealed class BlockUserHandler : IBlockUserHandler
{
    private readonly IUserRepository _userRepository;
    private readonly IAuditLogRepository _auditLogRepository;

    public BlockUserHandler(
        IUserRepository userRepository,
        IAuditLogRepository auditLogRepository)
    {
        _userRepository = userRepository;
        _auditLogRepository = auditLogRepository;
    }

    public async Task<UserStatusDto> HandleAsync(
        BlockUserCommand command,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(command);
        if (command.TargetUserId == Guid.Empty || command.ActorUserId == Guid.Empty)
            throw new ApplicationValidationException("Target user and actor IDs are required.");
        if (string.IsNullOrWhiteSpace(command.Reason))
            throw new ApplicationValidationException("Block reason is required.");

        var actor = await _userRepository.GetByIdAsync(command.ActorUserId, cancellationToken)
            ?? throw new ApplicationNotFoundException("Actor user was not found.");

        if (actor.Status != UserStatus.Active ||
            actor.Role is not (UserRole.Admin or UserRole.Support))
            throw new ApplicationForbiddenException("Only an active support or admin user can block accounts.");

        var target = await _userRepository.GetByIdAsync(command.TargetUserId, cancellationToken)
            ?? throw new ApplicationNotFoundException("Target user was not found.");

        target.Block(command.BlockedUntil, command.Reason);
        await _userRepository.SaveAsync(target, cancellationToken);

        await _auditLogRepository.AddAsync(
            new AuditLog(
                Guid.NewGuid(),
                actor.Id,
                actor.Role == UserRole.Admin ? AuditActorType.Admin : AuditActorType.Support,
                "USER_BLOCKED",
                "User",
                target.Id.ToString(),
                command.Reason),
            cancellationToken);

        return new UserStatusDto(target.Id, target.Status, target.BlockedUntil);
    }
}

public sealed class UnblockUserHandler : IUnblockUserHandler
{
    private readonly IUserRepository _userRepository;
    private readonly IAuditLogRepository _auditLogRepository;

    public UnblockUserHandler(
        IUserRepository userRepository,
        IAuditLogRepository auditLogRepository)
    {
        _userRepository = userRepository;
        _auditLogRepository = auditLogRepository;
    }

    public async Task<UserStatusDto> HandleAsync(
        UnblockUserCommand command,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(command);
        if (command.TargetUserId == Guid.Empty || command.ActorUserId == Guid.Empty)
            throw new ApplicationValidationException("Target user and actor IDs are required.");
        if (string.IsNullOrWhiteSpace(command.Reason))
            throw new ApplicationValidationException("Unblock reason is required.");

        var actor = await _userRepository.GetByIdAsync(command.ActorUserId, cancellationToken)
            ?? throw new ApplicationNotFoundException("Actor user was not found.");

        if (actor.Status != UserStatus.Active ||
            actor.Role is not (UserRole.Admin or UserRole.Support))
            throw new ApplicationForbiddenException("Only an active support or admin user can unblock accounts.");

        var target = await _userRepository.GetByIdAsync(command.TargetUserId, cancellationToken)
            ?? throw new ApplicationNotFoundException("Target user was not found.");

        target.Unblock();
        await _userRepository.SaveAsync(target, cancellationToken);

        await _auditLogRepository.AddAsync(
            new AuditLog(
                Guid.NewGuid(),
                actor.Id,
                actor.Role == UserRole.Admin ? AuditActorType.Admin : AuditActorType.Support,
                "USER_UNBLOCKED",
                "User",
                target.Id.ToString(),
                command.Reason),
            cancellationToken);

        return new UserStatusDto(target.Id, target.Status, target.BlockedUntil);
    }
}
