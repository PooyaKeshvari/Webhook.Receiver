namespace Webhook.Receiver.Application.Contracts;

public sealed class ProcessedEventRecord
{
    public string EventId { get; init; } = string.Empty;
    public DateTimeOffset ReceivedAtUtc { get; init; }
}
