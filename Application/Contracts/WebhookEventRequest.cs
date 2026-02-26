using System.Text.Json;

namespace Webhook.Receiver.Application.Contracts;

public sealed class WebhookEventRequest
{
    public string EventId { get; set; } = string.Empty;
    public string EventType { get; set; } = string.Empty;
    public DateTimeOffset OccurredAt { get; set; }
    public JsonElement Payload { get; set; }
}
