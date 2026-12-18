using PayLink.Domain.Enums;

namespace PayLink.API.Endpoints;

public sealed record TopUpCardRequest(decimal Amount);

public sealed record AgentCashTopUpRequest(
    Guid CustomerId,
    decimal Amount,
    string ExternalReference);

public sealed record BlockUserRequest(
    string Reason,
    DateTimeOffset? BlockedUntil = null);

public sealed record UnblockUserRequest(string Reason);

public sealed record BillInquiryRequest(
    string AccountIdentifier,
    decimal BillAmount);

public sealed record CreatePaymentRequest(
    Guid CustomerWalletId,
    Guid BillerServiceId,
    string AccountIdentifier,
    decimal BillAmount,
    string? IdempotencyKey = null);

public sealed record CreateBillerRequest(
    string Code,
    string Name,
    BillerCategory Category,
    string AdapterType,
    string BaseUrl);

public sealed record AddBillerServiceRequest(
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

public sealed record RequestRefundRequest(string Reason);

public sealed record UpdateSystemConfigRequest(string ConfigValue);
