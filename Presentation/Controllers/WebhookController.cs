using System.Text.Json;
using Microsoft.AspNetCore.Mvc;
using Webhook.Receiver.Application.Contracts;
using Webhook.Receiver.Application.Services;

namespace Webhook.Receiver.Presentation.Controllers;

[ApiController]
[Route("api/webhooks/orders")]
public sealed class WebhookController : ControllerBase
{
    private static readonly JsonSerializerOptions SerializerOptions = new()
    {
        PropertyNameCaseInsensitive = true
    };

    private readonly IWebhookSignatureValidator _signatureValidator;
    private readonly IProcessedEventStore _processedEventStore;
    private readonly WebhookQueue _queue;
    private readonly ILogger<WebhookController> _logger;

    public WebhookController(
        IWebhookSignatureValidator signatureValidator,
        IProcessedEventStore processedEventStore,
        WebhookQueue queue,
        ILogger<WebhookController> logger)
    {
        _signatureValidator = signatureValidator;
        _processedEventStore = processedEventStore;
        _queue = queue;
        _logger = logger;
    }

    [HttpPost]
    public async Task<IActionResult> Receive(CancellationToken cancellationToken)
    {
        Request.EnableBuffering();

        string rawBody;
        using (var reader = new StreamReader(Request.Body, leaveOpen: true))
        {
            rawBody = await reader.ReadToEndAsync(cancellationToken);
            Request.Body.Position = 0;
        }

        var signature = Request.Headers["X-Signature"].FirstOrDefault();
        if (!_signatureValidator.IsValid(rawBody, signature))
        {
            _logger.LogWarning("Invalid webhook signature.");
            return Unauthorized(new ProblemDetails
            {
                Title = "Invalid Signature",
                Detail = "Webhook signature validation failed.",
                Status = StatusCodes.Status401Unauthorized
            });
        }

        WebhookEventRequest? request;
        try
        {
            request = JsonSerializer.Deserialize<WebhookEventRequest>(rawBody, SerializerOptions);
        }
        catch (JsonException)
        {
            return BadRequest(new ProblemDetails
            {
                Title = "Invalid JSON",
                Detail = "Request body is not valid JSON.",
                Status = StatusCodes.Status400BadRequest
            });
        }

        if (request is null || string.IsNullOrWhiteSpace(request.EventId) || string.IsNullOrWhiteSpace(request.EventType))
        {
            return BadRequest(new ProblemDetails
            {
                Title = "Invalid Payload",
                Detail = "eventId and eventType are required.",
                Status = StatusCodes.Status400BadRequest
            });
        }

        request.EventId = request.EventId.Trim();
        if (!_processedEventStore.TryRegister(request.EventId))
        {
            _logger.LogInformation("Duplicate webhook event ignored: {EventId}", request.EventId);
            return Ok(new { message = "Duplicate event ignored." });
        }

        await _queue.EnqueueAsync(new WebhookEventEnvelope(request, DateTimeOffset.UtcNow), cancellationToken);

        return Accepted(new
        {
            message = "Webhook received and queued for processing.",
            eventId = request.EventId
        });
    }

    [HttpPost("simulate")]
    public async Task<IActionResult> Simulate([FromBody] WebhookEventRequest request, CancellationToken cancellationToken)
    {
        if (request is null || string.IsNullOrWhiteSpace(request.EventId) || string.IsNullOrWhiteSpace(request.EventType))
        {
            return BadRequest(new ProblemDetails
            {
                Title = "Invalid Payload",
                Detail = "eventId and eventType are required.",
                Status = StatusCodes.Status400BadRequest
            });
        }

        request.EventId = request.EventId.Trim();
        if (!_processedEventStore.TryRegister(request.EventId))
        {
            return Conflict(new ProblemDetails
            {
                Title = "Duplicate Event",
                Detail = $"Event '{request.EventId}' is already registered.",
                Status = StatusCodes.Status409Conflict
            });
        }

        await _queue.EnqueueAsync(new WebhookEventEnvelope(request, DateTimeOffset.UtcNow), cancellationToken);

        return Accepted(new
        {
            message = "Simulated webhook queued for processing.",
            eventId = request.EventId,
            simulated = true
        });
    }

    [HttpGet("events/{eventId}")]
    public IActionResult GetEventStatus(string eventId)
    {
        if (string.IsNullOrWhiteSpace(eventId))
        {
            return BadRequest(new ProblemDetails
            {
                Title = "Invalid eventId",
                Detail = "A non-empty eventId is required.",
                Status = StatusCodes.Status400BadRequest
            });
        }

        if (!_processedEventStore.IsProcessed(eventId, out var receivedAtUtc))
        {
            return NotFound(new ProblemDetails
            {
                Title = "Event not found",
                Detail = $"Event '{eventId}' has not been received by this node.",
                Status = StatusCodes.Status404NotFound
            });
        }

        return Ok(new
        {
            eventId = eventId.Trim(),
            processed = true,
            receivedAtUtc
        });
    }

    [HttpGet("processed")]
    public IActionResult GetProcessed([FromQuery] int take = 20)
    {
        var events = _processedEventStore.GetRecent(take);
        return Ok(new
        {
            count = events.Count,
            items = events
        });
    }

    [HttpGet("metrics")]
    public IActionResult GetMetrics()
    {
        return Ok(_queue.GetMetrics());
    }
}
