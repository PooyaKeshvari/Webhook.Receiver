using Webhook.Receiver.Application.Contracts;

namespace Webhook.Receiver.Application.Services;

public interface IProcessedEventStore
{
    bool TryRegister(string eventId);
    bool IsProcessed(string eventId, out DateTimeOffset receivedAtUtc);
    IReadOnlyList<ProcessedEventRecord> GetRecent(int take);
}
