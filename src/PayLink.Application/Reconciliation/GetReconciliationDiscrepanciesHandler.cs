using PayLink.Application.Accounts;
using PayLink.Application.Common.Exceptions;
using PayLink.Domain.Enums;

namespace PayLink.Application.Reconciliation;

public sealed class GetReconciliationDiscrepanciesHandler : IGetReconciliationDiscrepanciesHandler
{
    private readonly IReconciliationRepository _reconciliationRepository;
    private readonly IUserRepository _userRepository;

    public GetReconciliationDiscrepanciesHandler(
        IReconciliationRepository reconciliationRepository,
        IUserRepository userRepository)
    {
        _reconciliationRepository = reconciliationRepository;
        _userRepository = userRepository;
    }

    public async Task<IReadOnlyList<DiscrepancyDto>> HandleAsync(
        Guid actorUserId,
        DiscrepancyResolutionStatus? status = null,
        CancellationToken cancellationToken = default)
    {
        if (actorUserId == Guid.Empty)
            throw new ApplicationValidationException("Actor user ID is required.");

        var actor = await _userRepository.GetByIdAsync(actorUserId, cancellationToken)
            ?? throw new ApplicationNotFoundException("User was not found.");

        if (actor.Status != UserStatus.Active ||
            actor.Role is not (UserRole.Support or UserRole.Admin))
            throw new ApplicationForbiddenException("Only an active support or admin user can view reconciliation discrepancies.");

        var items = await _reconciliationRepository.GetDiscrepanciesAsync(status, cancellationToken);

        return items.Select(d => new DiscrepancyDto(
            d.Id,
            d.SettlementFileId,
            d.PaymentId,
            d.BillerTxRef,
            d.DiscrepancyType,
            d.PaylinkState,
            d.BillerStatus,
            d.ResolutionStatus,
            d.ResolvedBy,
            d.CreatedAt)).ToArray();
    }
}
