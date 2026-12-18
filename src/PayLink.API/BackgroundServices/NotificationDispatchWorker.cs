using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using PayLink.Application.Notifications;
using PayLink.Domain.Enums;

namespace PayLink.API.BackgroundServices;

public sealed class NotificationDispatchWorker : BackgroundService
{
    private static readonly TimeSpan PollInterval = TimeSpan.FromSeconds(30);
    private const int BatchSize = 100;

    private readonly IServiceScopeFactory _scopeFactory;
    private readonly ILogger<NotificationDispatchWorker> _logger;

    public NotificationDispatchWorker(
        IServiceScopeFactory scopeFactory,
        ILogger<NotificationDispatchWorker> logger)
    {
        _scopeFactory = scopeFactory;
        _logger = logger;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        await Task.Delay(PollInterval, stoppingToken);
        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                await DispatchBatchAsync(stoppingToken);
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
            {
                break;
            }
            catch (Exception exception)
            {
                _logger.LogError(exception, "Notification dispatch batch failed.");
            }

            await Task.Delay(PollInterval, stoppingToken);
        }
    }

    private async Task DispatchBatchAsync(CancellationToken cancellationToken)
    {
        await using var scope = _scopeFactory.CreateAsyncScope();
        var repository = scope.ServiceProvider.GetRequiredService<INotificationRepository>();
        var handler = scope.ServiceProvider.GetRequiredService<IDispatchNotificationHandler>();
        var ids = await repository.GetDispatchableNotificationIdsAsync(BatchSize, cancellationToken);

        foreach (var id in ids)
        {
            cancellationToken.ThrowIfCancellationRequested();
            var result = await handler.HandleAsync(
                new DispatchNotificationCommand(id), cancellationToken);
            if (result.Status is NotificationStatus.Failed or NotificationStatus.Undelivered)
                _logger.LogWarning(
                    "Notification {NotificationId} delivery status is {Status} after {Attempts} failed attempts.",
                    result.NotificationId, result.Status, result.RetryCount);
        }
    }
}
