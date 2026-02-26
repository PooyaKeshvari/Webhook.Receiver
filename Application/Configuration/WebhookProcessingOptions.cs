namespace Webhook.Receiver.Application.Configuration;

public sealed class WebhookProcessingOptions
{
    public const string SectionName = "WebhookProcessing";

    public int QueueCapacity { get; set; } = 200;
    public int SimulatedProcessingDelayMs { get; set; } = 500;
}
