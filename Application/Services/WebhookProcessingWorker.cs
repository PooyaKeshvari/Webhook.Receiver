using Webhook.Receiver.Application.Contracts;
using Webhook.Receiver.Application.Configuration;
using Microsoft.Extensions.Options;

namespace Webhook.Receiver.Application.Services;

public sealed class WebhookProcessingWorker : BackgroundService
{
    private readonly WebhookQueue _queue;
    private readonly ILogger<WebhookProcessingWorker> _logger;
    private readonly WebhookProcessingOptions _options;

    public WebhookProcessingWorker(
        WebhookQueue queue,
        ILogger<WebhookProcessingWorker> logger,
        IOptions<WebhookProcessingOptions> options)
    {
        _queue = queue;
        _logger = logger;
        _options = options.Value;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        await foreach (WebhookEventEnvelope envelope in _queue.ReadAllAsync(stoppingToken))
        {
            _logger.LogInformation(
                "Processing webhook event {EventId} ({EventType}) received at {ReceivedAtUtc}",
                envelope.Event.EventId,
                envelope.Event.EventType,
                envelope.ReceivedAtUtc);

            await Task.Delay(_options.SimulatedProcessingDelayMs, stoppingToken);

            _logger.LogInformation(
                "Webhook event {EventId} processed successfully.",
                envelope.Event.EventId);
        }
    }
}
