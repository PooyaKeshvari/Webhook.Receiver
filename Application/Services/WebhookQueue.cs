using System.Runtime.CompilerServices;
using System.Threading.Channels;
using Microsoft.Extensions.Options;
using Webhook.Receiver.Application.Configuration;
using Webhook.Receiver.Application.Contracts;

namespace Webhook.Receiver.Application.Services;

public sealed class WebhookQueue
{
    private readonly Channel<WebhookEventEnvelope> _channel;
    private long _pendingItems;
    private long _totalEnqueued;
    private long _totalDequeued;

    public WebhookQueue(IOptions<WebhookProcessingOptions> options)
    {
        var config = options.Value;
        _channel = Channel.CreateBounded<WebhookEventEnvelope>(new BoundedChannelOptions(config.QueueCapacity)
        {
            FullMode = BoundedChannelFullMode.Wait,
            SingleReader = true,
            SingleWriter = false
        });
    }

    public async ValueTask EnqueueAsync(WebhookEventEnvelope item, CancellationToken cancellationToken)
    {
        await _channel.Writer.WriteAsync(item, cancellationToken);
        Interlocked.Increment(ref _pendingItems);
        Interlocked.Increment(ref _totalEnqueued);
    }

    public async IAsyncEnumerable<WebhookEventEnvelope> ReadAllAsync([EnumeratorCancellation] CancellationToken cancellationToken)
    {
        await foreach (var item in _channel.Reader.ReadAllAsync(cancellationToken))
        {
            Interlocked.Decrement(ref _pendingItems);
            Interlocked.Increment(ref _totalDequeued);
            yield return item;
        }
    }

    public WebhookQueueMetrics GetMetrics()
    {
        return new WebhookQueueMetrics
        {
            PendingItems = Interlocked.Read(ref _pendingItems),
            TotalEnqueued = Interlocked.Read(ref _totalEnqueued),
            TotalDequeued = Interlocked.Read(ref _totalDequeued)
        };
    }
}
