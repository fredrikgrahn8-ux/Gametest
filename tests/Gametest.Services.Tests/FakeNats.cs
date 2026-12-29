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
    private readonly ConcurrentDictionary<string, Channel<(string Subject, byte[] Data, string? ReplyTo)>> subscribed = new();

    /// <summary>Gets or sets what hears of everything published: the subject and the bytes.</summary>
    public Action<string, byte[]> Published { get; set; } = (_, _) => { };

    /// <summary>Gets or sets what hears of everything published with headers: the subject, the bytes and the headers.</summary>
    public Action<string, byte[], NatsHeaders> Headed { get; set; } = (_, _, _) => { };

    /// <summary>Gets or sets what hears of everything published that wants an answer on a subject of its own: the subject, the bytes and that subject.</summary>
    public Action<string, byte[], string> Asked { get; set; } = (_, _, _) => { };

    /// <summary>Gets or sets who answers a request: the subject and the bytes.</summary>
    public Func<string, byte[], Task<byte[]>> Answer { get; set; } = (_, _) => throw new NatsNoRespondersException();

    /// <summary>Gets a connection that a cell server can open its inbox on: nothing comes there but what a test gives it (<see cref="Give"/>).</summary>
    public INatsConnection Connection { get; } = DispatchProxy.Create<INatsConnection, SilentConnection>();

    public ValueTask PublishAsync<T>(
        string subject, T data, NatsHeaders? headers = null, string? replyTo = null, INatsSerialize<T>? serializer = null, NatsPubOpts? opts = null, CancellationToken cancellationToken = default)
    {
        var bytes = (byte[])(object)data!;
        Say(subject, subject, bytes, null);
        Published(subject, bytes);
        if (headers is not null)
        {
            Headed(subject, bytes, headers);
        }

        if (replyTo is not null)
        {
            Asked(subject, bytes, replyTo);
        }

        return ValueTask.CompletedTask;
    }

    /// <summary>Puts a message by hand in the inbox that a cell server has opened on <see cref="Connection"/>.</summary>
    /// <param name="subject">Where it comes.</param>
    /// <param name="bytes">The message.</param>
    /// <param name="headers">Its headers; null for none.</param>
    public void Give(string subject, byte[] bytes, NatsHeaders? headers = null) => ((SilentConnection)(object)Connection).Give(subject, bytes, headers);

    /// <summary>Says something to whoever subscribes, now or later, to a wildcard.</summary>
    /// <param name="wildcard">What is subscribed to.</param>
    /// <param name="subject">The subject.</param>
    /// <param name="bytes">The message.</param>
    /// <param name="replyTo">Where an answer goes; null when none is wanted.</param>
    public void Say(string wildcard, string subject, byte[] bytes, string? replyTo) => Heard(wildcard).Writer.TryWrite((subject, bytes, replyTo));

    public async IAsyncEnumerable<NatsMsg<T>> SubscribeAsync<T>(
        string subject, string? queueGroup = null, INatsDeserialize<T>? serializer = null, NatsSubOpts? opts = null, [EnumeratorCancellation] CancellationToken cancellationToken = default)
    {
        await foreach (var (said, bytes, replyTo) in Heard(subject).Reader.ReadAllAsync(cancellationToken))
        {
            yield return Message<T>(said, bytes) with { ReplyTo = replyTo };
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

    private Channel<(string Subject, byte[] Data, string? ReplyTo)> Heard(string subject) =>
        subscribed.GetOrAdd(subject, _ => Channel.CreateUnbounded<(string Subject, byte[] Data, string? ReplyTo)>());

    private static NatsMsg<T> Message<T>(string subject, byte[] bytes) =>
        new() { Subject = subject, Data = (T)(object)bytes };
}
