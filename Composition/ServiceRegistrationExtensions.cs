using Microsoft.OpenApi.Models;
using Webhook.Receiver.Application.Configuration;
using Webhook.Receiver.Application.Services;

namespace Webhook.Receiver.Composition;

public static class ServiceRegistrationExtensions
{
    public static IServiceCollection AddWebhookReceiver(this IServiceCollection services, IConfiguration configuration)
    {
        services.AddControllers();
        services.AddEndpointsApiExplorer();
        services.AddSwaggerGen(options =>
        {
            options.SwaggerDoc("v1", new OpenApiInfo
            {
                Title = "Webhook Receiver",
                Version = "v1",
                Description = "Validates webhook signatures, handles idempotency, and processes events asynchronously."
            });
        });
        services.AddProblemDetails();
        services.AddHealthChecks();

        services.AddOptions<WebhookOptions>()
            .Bind(configuration.GetSection(WebhookOptions.SectionName))
            .Validate(
                static options => !string.IsNullOrWhiteSpace(options.Secret) && options.Secret.Length >= 16,
                "Webhook:Secret must be at least 16 characters.")
            .ValidateOnStart();

        services.AddOptions<WebhookProcessingOptions>()
            .Bind(configuration.GetSection(WebhookProcessingOptions.SectionName))
            .Validate(static options => options.QueueCapacity is >= 10 and <= 5000, "WebhookProcessing:QueueCapacity must be between 10 and 5000.")
            .Validate(static options => options.SimulatedProcessingDelayMs is >= 0 and <= 10000, "WebhookProcessing:SimulatedProcessingDelayMs must be between 0 and 10000.")
            .ValidateOnStart();

        services.AddSingleton<IWebhookSignatureValidator, HmacWebhookSignatureValidator>();
        services.AddSingleton<IProcessedEventStore, InMemoryProcessedEventStore>();
        services.AddSingleton<WebhookQueue>();
        services.AddHostedService<WebhookProcessingWorker>();

        return services;
    }
}
