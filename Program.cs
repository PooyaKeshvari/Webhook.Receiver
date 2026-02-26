using Webhook.Receiver.Composition;

var builder = WebApplication.CreateBuilder(args);
builder.Services.AddWebhookReceiver(builder.Configuration);

var app = builder.Build();
app.UseWebhookReceiver();

app.Run();
