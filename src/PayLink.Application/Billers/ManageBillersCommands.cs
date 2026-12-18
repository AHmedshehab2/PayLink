using PayLink.Domain.Enums;

namespace PayLink.Application.Billers;

public sealed record CreateBillerCommand(
    Guid AdminUserId,
    string Code,
    string Name,
    BillerCategory Category,
    string AdapterType,
    string BaseUrl);

public sealed record AddBillerServiceCommand(
    Guid AdminUserId,
    Guid BillerId,
    string Code,
    string Name,
    string RequiredFieldsJson,
    decimal MinAmount,
    decimal MaxAmount,
    FeeType FeeType,
    decimal FeeValue,
    decimal? MinFee = null,
    decimal? TierThreshold = null,
    decimal? TierFeeAboveThreshold = null);

public sealed record SetBillerStatusCommand(
    Guid AdminUserId,
    Guid BillerId,
    bool IsActive);

public sealed record BillerCreatedDto(
    Guid Id,
    string Code,
    string Name,
    string Category,
    string AdapterType,
    bool IsActive);

public sealed record BillerServiceCreatedDto(
    Guid Id,
    Guid BillerId,
    string Code,
    string Name,
    decimal MinAmount,
    decimal MaxAmount,
    string FeeType,
    decimal FeeValue,
    bool IsActive);

public interface ICreateBillerHandler
{
    Task<BillerCreatedDto> HandleAsync(
        CreateBillerCommand command,
        CancellationToken cancellationToken = default);
}

public interface IAddBillerServiceHandler
{
    Task<BillerServiceCreatedDto> HandleAsync(
        AddBillerServiceCommand command,
        CancellationToken cancellationToken = default);
}

public interface ISetBillerStatusHandler
{
    Task<BillerCreatedDto> HandleAsync(
        SetBillerStatusCommand command,
        CancellationToken cancellationToken = default);
}
