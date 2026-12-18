
namespace PayLink.Application.Payments;

public interface IPaymentLimitService
{
    Task EnsureDailyLimitAsync(
        Guid userId,
        decimal paymentAmount,
        CancellationToken cancellationToken = default);
}
