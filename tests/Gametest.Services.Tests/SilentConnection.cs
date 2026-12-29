using System.Collections.Concurrent;
using System.Reflection;
using System.Threading.Channels;
using NATS.Client.Core;

namespace Gametest.Services.Tests;

/// <summary>A connection to NATS where one may subscribe, and hears nothing but what a test gives by hand (<see cref="Give"/>). It stands in for an <see cref="INatsConnection"/>, of which a cell server's inbox uses two methods.</summary>
public class SilentConnection : DispatchProxy
{
    private static int inboxes;

    private readonly ConcurrentQueue<SilentSub> subs = new();

    /// <summary>Gives a message to whoever subscribes to its subject, by the name or by a wildcard at the end of it.</summary>
    /// <param name="subject">The subject.</param>
    /// <param name="data">The message.</param>
    /// <param name="headers">Its headers; null for none.</param>
    public void Give(string subject, byte[] data, NatsHeaders? headers = null)
    {
        foreach (var sub in subs.Where(s => s.Subject == subject || (s.Subject.EndsWith('>') && subject.StartsWith(s.Subject[..^1], StringComparison.Ordinal))))
        {
            sub.Give(new NatsMsg<byte[]> { Subject = subject, Data = data, Headers = headers });
        }
    }

    protected override object? Invoke(MethodInfo? targetMethod, object?[]? args) => targetMethod?.Name switch
    {
        nameof(INatsConnection.NewInbox) => $"_INBOX.{Interlocked.Increment(ref inboxes)}",
        nameof(INatsConnection.SubscribeCoreAsync) => new ValueTask<INatsSub<byte[]>>(Subscribe((string)args![0]!)),
        _ => throw new NotSupportedException(targetMethod?.Name),
    };

    private SilentSub Subscribe(string subject)
    {
        var sub = new SilentSub(subject);
        subs.Enqueue(sub);
        return sub;
    }

    private sealed class SilentSub(string subject) : INatsSub<byte[]>
    {
        private readonly Channel<NatsMsg<byte[]>> messages = Channel.CreateUnbounded<NatsMsg<byte[]>>();

        public ChannelReader<NatsMsg<byte[]>> Msgs => messages.Reader;

        public string Subject => subject;

        public string? QueueGroup => null;

        public void Give(NatsMsg<byte[]> message) => messages.Writer.TryWrite(message);

        public ValueTask UnsubscribeAsync()
        {
            messages.Writer.TryComplete();
            return ValueTask.CompletedTask;
        }

        public ValueTask DrainAsync(CancellationToken cancellationToken = default) => UnsubscribeAsync();

        public ValueTask DisposeAsync() => UnsubscribeAsync();
    }
}
