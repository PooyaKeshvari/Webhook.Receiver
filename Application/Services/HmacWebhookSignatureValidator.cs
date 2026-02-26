using System.Security.Cryptography;
using System.Text;
using Microsoft.Extensions.Options;

namespace Webhook.Receiver.Application.Services;

public sealed class HmacWebhookSignatureValidator : IWebhookSignatureValidator
{
    private readonly string _secret;

    public HmacWebhookSignatureValidator(IOptions<WebhookOptions> options)
    {
        _secret = options.Value.Secret;
    }

    public bool IsValid(string payload, string? signatureHeader)
    {
        if (string.IsNullOrWhiteSpace(_secret) || string.IsNullOrWhiteSpace(signatureHeader))
        {
            return false;
        }

        var providedSignature = signatureHeader.StartsWith("sha256=", StringComparison.OrdinalIgnoreCase)
            ? signatureHeader[7..]
            : signatureHeader;

        var expectedSignature = ComputeSignature(payload, _secret);
        return FixedTimeHexCompare(expectedSignature, providedSignature);
    }

    private static string ComputeSignature(string payload, string secret)
    {
        var key = Encoding.UTF8.GetBytes(secret);
        var bytes = Encoding.UTF8.GetBytes(payload);

        using var hmac = new HMACSHA256(key);
        var hash = hmac.ComputeHash(bytes);
        return Convert.ToHexString(hash).ToLowerInvariant();
    }

    private static bool FixedTimeHexCompare(string expectedHex, string providedHex)
    {
        try
        {
            var expectedBytes = Convert.FromHexString(expectedHex);
            var providedBytes = Convert.FromHexString(providedHex);

            return expectedBytes.Length == providedBytes.Length &&
                   CryptographicOperations.FixedTimeEquals(expectedBytes, providedBytes);
        }
        catch (FormatException)
        {
            return false;
        }
    }
}
