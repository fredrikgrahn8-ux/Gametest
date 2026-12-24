using System.Reflection;
using System.Threading.Channels;
using NATS.Client.Core;

namespace Gametest.Services.Tests;

/// <summary>A connection to NATS where one may subscribe, and hears nothing. It stands in for an <see cref="INatsConnection"/>, of which a cell server's inbox uses two methods.</summary>
public class SilentConnection : DispatchProxy
{
    private static int inboxes;

    protected override object? Invoke(MethodInfo? targetMethod, object?[]? args) => targetMethod?.Name switch
    {
        nameof(INatsConnection.NewInbox) => $"_INBOX.{Interlocked.Increment(ref inboxes)}",
        nameof(INatsConnection.SubscribeCoreAsync) => new ValueTask<INatsSub<byte[]>>(new SilentSub((string)args![0]!)),
        _ => throw new NotSupportedException(targetMethod?.Name),
    };

    private sealed class SilentSub(string subject) : INatsSub<byte[]>
    {
        private readonly Channel<NatsMsg<byte[]>> messages = Channel.CreateUnbounded<NatsMsg<byte[]>>();

        public ChannelReader<NatsMsg<byte[]>> Msgs => messages.Reader;

        public string Subject => subject;

        public string? QueueGroup => null;

        public ValueTask UnsubscribeAsync()
        {
            messages.Writer.TryComplete();
            return ValueTask.CompletedTask;
        }

        public ValueTask DrainAsync(CancellationToken cancellationToken = default) => UnsubscribeAsync();

        public ValueTask DisposeAsync() => UnsubscribeAsync();
    }
}
