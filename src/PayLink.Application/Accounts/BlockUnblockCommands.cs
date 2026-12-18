using PayLink.Domain.Enums;

namespace PayLink.Application.Accounts;

public sealed record BlockUserCommand(
    Guid TargetUserId,
    Guid ActorUserId,
    string Reason,
    DateTimeOffset? BlockedUntil = null);

public sealed record UnblockUserCommand(
    Guid TargetUserId,
    Guid ActorUserId,
    string Reason);

public sealed record UserStatusDto(
    Guid UserId,
    UserStatus Status,
    DateTimeOffset? BlockedUntil);

public interface IBlockUserHandler
{
    Task<UserStatusDto> HandleAsync(
        BlockUserCommand command,
        CancellationToken cancellationToken = default);
}

public interface IUnblockUserHandler
{
    Task<UserStatusDto> HandleAsync(
        UnblockUserCommand command,
        CancellationToken cancellationToken = default);
}
