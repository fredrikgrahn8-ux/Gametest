using System.Collections.Concurrent;
using System.Runtime.CompilerServices;
using System.Threading.Channels;
using Gametest.Rules.Services;

namespace Gametest.Rules.Tests.Services;

/// <summary>A bus that carries only bytes, copied on the way, as a wire would.</summary>
internal sealed class MemoryMessageBus : IMessageBus
{
    private readonly ConcurrentDictionary<string, Channel<BusRequest>> _listeners = new();
    private readonly ConcurrentDictionary<string, int> _asks = new();
    private readonly ConcurrentQueue<string> _events = new();

    /// <summary>"subscribe" or "ask", in the order they happened.</summary>
    public IReadOnlyList<string> Events => [.. _events];

    public int SubscribeCount => _events.Count(e => e == "subscribe");

    public int Asks(string subject) => _asks.GetValueOrDefault(subject);

    /// <summary>When set, the subscription it returns ends by itself, as a dropped connection would end it.</summary>
    public bool CompleteSubscriptions { get; set; }

    public async Task<IBusSubscription> SubscribeAsync(string subject, CancellationToken cancellation)
    {
        await Task.Yield();
        var channel = Channel.CreateUnbounded<BusRequest>();
        _listeners[subject] = channel;
        _events.Enqueue("subscribe");
        if (CompleteSubscriptions)
        {
            channel.Writer.TryComplete();
        }

        return new Subscription(channel);
    }

    /// <summary>Puts a request as it is on a subject, as a wire would deliver one whose reply cannot be sent.</summary>
    public bool Deliver(string subject, BusRequest request) =>
        _listeners.TryGetValue(subject, out var channel) && channel.Writer.TryWrite(request);

    public async Task<byte[]?> AskAsync(string subject, byte[] request, TimeSpan timeout, CancellationToken cancellation)
    {
        _events.Enqueue("ask");
        _asks.AddOrUpdate(subject, 1, (_, n) => n + 1);
        if (!_listeners.TryGetValue(subject, out var channel))
        {
            return null;
        }

        var reply = new TaskCompletionSource<byte[]>(TaskCreationOptions.RunContinuationsAsynchronously);
        var data = (byte[])request.Clone();
        var sent = channel.Writer.TryWrite(
            new BusRequest(data, (bytes, _) =>
            {
                reply.TrySetResult((byte[])bytes.Clone());
                return ValueTask.CompletedTask;
            }));
        if (!sent)
        {
            return null;
        }

        try
        {
            return await reply.Task.WaitAsync(timeout, cancellation);
        }
        catch (TimeoutException)
        {
            return null;
        }
    }

    private sealed class Subscription(Channel<BusRequest> channel) : IBusSubscription
    {
        public async IAsyncEnumerable<BusRequest> ReadAllAsync([EnumeratorCancellation] CancellationToken cancellation)
        {
            await foreach (var request in channel.Reader.ReadAllAsync(cancellation))
            {
                yield return request;
            }
        }

        public ValueTask DisposeAsync()
        {
            channel.Writer.TryComplete();
            return ValueTask.CompletedTask;
        }
    }
}
