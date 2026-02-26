namespace Webhook.Receiver.Application.Services;

public sealed class WebhookOptions
{
    public const string SectionName = "Webhook";
    public string Secret { get; set; } = string.Empty;
}
