using System.Collections.Concurrent;
using Webhook.Receiver.Application.Contracts;

namespace Webhook.Receiver.Application.Services;

public sealed class InMemoryProcessedEventStore : IProcessedEventStore
{
    private readonly ConcurrentDictionary<string, DateTimeOffset> _seenEvents =
        new(StringComparer.OrdinalIgnoreCase);

    public bool TryRegister(string eventId)
    {
        var normalized = eventId.Trim();
        return _seenEvents.TryAdd(normalized, DateTimeOffset.UtcNow);
    }

    public bool IsProcessed(string eventId, out DateTimeOffset receivedAtUtc)
    {
        var normalized = eventId.Trim();
        return _seenEvents.TryGetValue(normalized, out receivedAtUtc);
    }

    public IReadOnlyList<ProcessedEventRecord> GetRecent(int take)
    {
        var limitedTake = Math.Clamp(take, 1, 200);
        return _seenEvents
            .Select(pair => new ProcessedEventRecord
            {
                EventId = pair.Key,
                ReceivedAtUtc = pair.Value
            })
            .OrderByDescending(item => item.ReceivedAtUtc)
            .Take(limitedTake)
            .ToList();
    }
}
