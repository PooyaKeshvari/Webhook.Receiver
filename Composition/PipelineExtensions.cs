namespace Webhook.Receiver.Composition;

public static class PipelineExtensions
{
    public static WebApplication UseWebhookReceiver(this WebApplication app)
    {
        app.UseExceptionHandler();

        if (app.Environment.IsDevelopment())
        {
            app.UseSwagger();
            app.UseSwaggerUI();
        }

        app.UseHttpsRedirection();
        app.MapGet("/", () => Results.Ok(new { service = "Webhook.Receiver", status = "Running" }));
        app.MapHealthChecks("/health");
        app.MapControllers();

        return app;
    }
}
