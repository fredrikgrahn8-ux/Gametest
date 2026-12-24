using System.Collections.Concurrent;
using System.Reflection;
using System.Runtime.CompilerServices;
using System.Threading.Channels;
using NATS.Client.Core;

namespace Gametest.Services.Tests;

/// <summary>
/// NATS as a host sees it, without a server: what is published is given, in order, to those who subscribe to just that subject
/// and to <see cref="Published"/>, and a request is answered by <see cref="Answer"/>. Only what the hosts under test use.
/// </summary>
internal sealed class FakeNats : INatsClient
{
    private readonly ConcurrentDictionary<string, Channel<byte[]>> subscribed = new();

    /// <summary>Gets or sets what hears of everything published: the subject and the bytes.</summary>
    public Action<string, byte[]> Published { get; set; } = (_, _) => { };

    /// <summary>Gets or sets who answers a request: the subject and the bytes.</summary>
    public Func<string, byte[], Task<byte[]>> Answer { get; set; } = (_, _) => throw new NatsNoRespondersException();

    /// <summary>Gets a connection that a cell server can open its inbox on: nothing ever comes there.</summary>
    public INatsConnection Connection { get; } = DispatchProxy.Create<INatsConnection, SilentConnection>();

    public ValueTask PublishAsync<T>(
        string subject, T data, NatsHeaders? headers = null, string? replyTo = null, INatsSerialize<T>? serializer = null, NatsPubOpts? opts = null, CancellationToken cancellationToken = default)
    {
        var bytes = (byte[])(object)data!;
        subscribed.GetOrAdd(subject, _ => Channel.CreateUnbounded<byte[]>()).Writer.TryWrite(bytes);
        Published(subject, bytes);
        return ValueTask.CompletedTask;
    }

    public async IAsyncEnumerable<NatsMsg<T>> SubscribeAsync<T>(
        string subject, string? queueGroup = null, INatsDeserialize<T>? serializer = null, NatsSubOpts? opts = null, [EnumeratorCancellation] CancellationToken cancellationToken = default)
    {
        await foreach (var bytes in subscribed.GetOrAdd(subject, _ => Channel.CreateUnbounded<byte[]>()).Reader.ReadAllAsync(cancellationToken))
        {
            yield return Message<T>(subject, bytes);
        }
    }

    public async ValueTask<NatsMsg<TReply>> RequestAsync<TRequest, TReply>(
        string subject, TRequest? data, NatsHeaders? headers = null, INatsSerialize<TRequest>? requestSerializer = null, INatsDeserialize<TReply>? replySerializer = null, NatsPubOpts? requestOpts = null, NatsSubOpts? replyOpts = null, CancellationToken cancellationToken = default) =>
        Message<TReply>(subject, await Answer(subject, (byte[])(object)data!));

    public ValueTask PublishAsync(string subject, NatsHeaders? headers = null, string? replyTo = null, NatsPubOpts? opts = null, CancellationToken cancellationToken = default) =>
        throw new NotSupportedException();

    public ValueTask<NatsMsg<TReply>> RequestAsync<TReply>(string subject, INatsDeserialize<TReply>? replySerializer = null, NatsSubOpts? replyOpts = null, CancellationToken cancellationToken = default) =>
        throw new NotSupportedException();

    public ValueTask ConnectAsync() => ValueTask.CompletedTask;

    public ValueTask ReconnectAsync() => ValueTask.CompletedTask;

    public ValueTask<TimeSpan> PingAsync(CancellationToken cancellationToken = default) => ValueTask.FromResult(TimeSpan.Zero);

    public ValueTask DisposeAsync() => ValueTask.CompletedTask;

    private static NatsMsg<T> Message<T>(string subject, byte[] bytes) =>
        new() { Subject = subject, Data = (T)(object)bytes };
}
