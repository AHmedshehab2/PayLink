using System.Net.Http.Json;
using Microsoft.Extensions.Configuration;
using PayLink.Application.Notifications;
using PayLink.Domain.Entities;

namespace PayLink.Infrastructure.Notifications;

/// <summary>Sends notifications to provider endpoints configured per channel.</summary>
public sealed class HttpNotificationSender : INotificationSender
{
    private static readonly HttpClient HttpClient = new()
    {
        Timeout = TimeSpan.FromSeconds(15)
    };
    private readonly HttpClient _httpClient;
    private readonly IConfiguration _configuration;

    public HttpNotificationSender(IConfiguration configuration, HttpClient? httpClient = null)
    {
        _configuration = configuration;
        _httpClient = httpClient ?? HttpClient;
    }

    public async Task SendAsync(
        Notification notification,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(notification);
        var channel = notification.Channel.ToString();
        var endpoint = _configuration[$"Notifications:{channel}:Endpoint"];
        if (!Uri.TryCreate(endpoint, UriKind.Absolute, out var endpointUri) ||
            endpointUri.Scheme is not ("http" or "https"))
        {
            throw new InvalidOperationException(
                $"No valid notification provider endpoint is configured for {channel}.");
        }

        using var request = new HttpRequestMessage(HttpMethod.Post, endpointUri)
        {
            Content = JsonContent.Create(new NotificationProviderRequest(
                notification.Id,
                notification.UserId,
                notification.PaymentId,
                notification.Channel.ToString(),
                notification.TemplateCode,
                notification.Recipient,
                notification.Body))
        };
        request.Headers.TryAddWithoutValidation("Idempotency-Key", notification.Id.ToString("N"));

        var apiKey = _configuration[$"Notifications:{channel}:ApiKey"];
        if (!string.IsNullOrWhiteSpace(apiKey))
            request.Headers.TryAddWithoutValidation("X-Api-Key", apiKey);

        using var response = await _httpClient.SendAsync(request, cancellationToken);
        response.EnsureSuccessStatusCode();
    }

    private sealed record NotificationProviderRequest(
        Guid NotificationId,
        Guid UserId,
        Guid? PaymentId,
        string Channel,
        string TemplateCode,
        string Recipient,
        string Body);
}
