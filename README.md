# Webhook Receiver

Webhook ingestion API with signature validation, idempotency, and async processing.

## Features
- Endpoint: `POST /api/webhooks/orders`.
- HMAC SHA-256 signature validation from `X-Signature`.
- Idempotency guard by tracking processed `eventId`.
- Channel-based in-memory queue to decouple receive vs process.
- Background worker for asynchronous processing.
- Startup validation for webhook secret.
- Health endpoint: `GET /health`.

## Sample Payload
```json
{
  "eventId": "evt_1001",
  "eventType": "invoice.paid",
  "occurredAt": "2026-02-23T12:00:00Z",
  "payload": {
    "invoiceId": "INV-77",
    "amount": 149.95,
    "currency": "USD"
  }
}
```

## Run
```bash
dotnet run --project src/Webhook-Receiver/Webhook.Receiver.csproj
```

## Key Files
- `Controllers/WebhookController.cs`
- `Services/HmacWebhookSignatureValidator.cs`
- `Services/InMemoryProcessedEventStore.cs`
- `Services/WebhookQueue.cs`
- `Services/WebhookProcessingWorker.cs`
