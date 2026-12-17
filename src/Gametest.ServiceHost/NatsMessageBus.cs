using System.Runtime.CompilerServices;
using Gametest.Rules.Services;
using NATS.Client.Core;

namespace Gametest.ServiceHost;

/// <summary>The message bus over NATS. An adapter only: every loop and every rule is in the runner.</summary>
internal sealed class NatsMessageBus(INatsClient nats) : IMessageBus
{
    public async Task<IBusSubscription> SubscribeAsync(string subject, CancellationToken cancellation) =>
        new Subscription(await nats.Connection.SubscribeCoreAsync<byte[]>(subject, cancellationToken: cancellation).ConfigureAwait(false));

    public async Task<byte[]?> AskAsync(string subject, byte[] request, TimeSpan timeout, CancellationToken cancellation)
    {
        try
        {
            var reply = await nats.RequestAsync<byte[], byte[]>(subject, request, replyOpts: new NatsSubOpts { Timeout = timeout }, cancellationToken: cancellation).ConfigureAwait(false);
            return reply.Data;
        }
        catch (Exception e) when (e is NatsNoReplyException or NatsNoRespondersException)
        {
            return null;
        }
    }

    private sealed class Subscription(INatsSub<byte[]> sub) : IBusSubscription
    {
        public async IAsyncEnumerable<BusRequest> ReadAllAsync([EnumeratorCancellation] CancellationToken cancellation)
        {
            await foreach (var msg in sub.Msgs.ReadAllAsync(cancellation).ConfigureAwait(false))
            {
                yield return new BusRequest(msg.Data ?? [], (bytes, token) => msg.ReplyAsync(bytes, cancellationToken: token));
            }
        }

        public ValueTask DisposeAsync() => sub.DisposeAsync();
    }
}
