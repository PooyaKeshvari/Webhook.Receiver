namespace Webhook.Receiver.Application.Contracts;

public sealed record WebhookEventEnvelope(
    WebhookEventRequest Event,
    DateTimeOffset ReceivedAtUtc);
