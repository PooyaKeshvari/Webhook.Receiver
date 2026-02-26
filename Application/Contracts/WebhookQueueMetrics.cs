namespace Webhook.Receiver.Application.Contracts;

public sealed class WebhookQueueMetrics
{
    public long PendingItems { get; init; }
    public long TotalEnqueued { get; init; }
    public long TotalDequeued { get; init; }
}
