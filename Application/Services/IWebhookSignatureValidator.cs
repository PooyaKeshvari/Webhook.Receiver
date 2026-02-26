namespace Webhook.Receiver.Application.Services;

public interface IWebhookSignatureValidator
{
    bool IsValid(string payload, string? signatureHeader);
}
