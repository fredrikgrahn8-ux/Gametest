using System.Threading.Channels;
using Gametest.Rules;
using Gametest.Rules.Protocol;
using MessagePack;
using NATS.Client.Core;
using NATS.Net;

namespace Gametest.ServiceHost;

/// <summary>
/// Runs a <see cref="World"/> over NATS. The subscriptions only queue what they receive; the one loop is the only
/// place that touches the world, and it sends the replies, so the world stays single-threaded.
/// </summary>
public sealed class WorldHost(World world, string presetJson, INatsClient nats, TextWriter log)
{
    private readonly Channel<Incoming> queue = Channel.CreateUnbounded<Incoming>(new UnboundedChannelOptions { SingleReader = true });

    /// <summary>Runs until cancelled or until a part fails. Returns false on failure.</summary>
    public async Task<bool> RunAsync(CancellationToken cancellation)
    {
        using var linked = CancellationTokenSource.CreateLinkedTokenSource(cancellation);
        var tasks = new List<Task>
        {
            Task.Run(() => ListenAsync(linked.Token), CancellationToken.None),
            Task.Run(() => LoopAsync(linked.Token), CancellationToken.None),
        };

        await Task.WhenAny(tasks).ConfigureAwait(false);
        await linked.CancelAsync().ConfigureAwait(false);

        var healthy = true;
        foreach (var task in tasks)
        {
            try
            {
                await task.ConfigureAwait(false);
            }
            catch (OperationCanceledException) when (cancellation.IsCancellationRequested || linked.IsCancellationRequested)
            {
                // Ended with the token.
            }
            catch (Exception e)
            {
                healthy = false;
                await log.WriteLineAsync($"the service host stops because a part of it failed: {e.Message}").ConfigureAwait(false);
            }
        }

        if (healthy && !cancellation.IsCancellationRequested)
        {
            await log.WriteLineAsync("the service host stops because a part of it ended unexpectedly").ConfigureAwait(false);
            healthy = false;
        }

        return healthy;
    }

    /// <summary>One subscription for the whole world module, so NATS keeps the order of a player's join and left.</summary>
    private async Task ListenAsync(CancellationToken cancellation)
    {
        await foreach (var message in nats.SubscribeAsync<byte[]>("world.>", cancellationToken: cancellation).ConfigureAwait(false))
        {
            Kind? kind = message.Subject switch
            {
                Subjects.WorldJoin => Kind.Join,
                Subjects.WorldAssignment => Kind.Assignment,
                Subjects.WorldLeft => Kind.Left,
                _ => null,
            };
            if (kind is { } known && message.Data is { } data)
            {
                queue.Writer.TryWrite(new Incoming(known, data, message.ReplyTo));
            }
        }
    }

    private async Task LoopAsync(CancellationToken cancellation)
    {
        await foreach (var item in queue.Reader.ReadAllAsync(cancellation).ConfigureAwait(false))
        {
            switch (item.Kind)
            {
                case Kind.Join:
                    await HandleJoinAsync(item, cancellation).ConfigureAwait(false);
                    break;
                case Kind.Assignment:
                    if (Codec.TryDecodeInternal<AssignmentRequest>(item.Data) is not null)
                    {
                        await ReplyAsync(item, Codec.EncodeInternal(new AssignmentReply(presetJson)), cancellation).ConfigureAwait(false);
                    }

                    break;
                case Kind.Left:
                    if (TryDecodeLeft(item.Data) is { } playerId)
                    {
                        world.Leave(playerId);
                        await log.WriteLineAsync($"player left {playerId}").ConfigureAwait(false);
                    }

                    break;
            }
        }
    }

    private async Task HandleJoinAsync(Incoming item, CancellationToken cancellation)
    {
        if (Codec.TryDecodeInternal<JoinRequest>(item.Data) is not { } request)
        {
            return;
        }

        JoinReply reply;
        try
        {
            reply = world.Join(request.PlayerId);
        }
        catch (InvalidOperationException)
        {
            await log.WriteLineAsync($"player {request.PlayerId} joined twice; the second join is ignored").ConfigureAwait(false);
            return;
        }

        await ReplyAsync(item, Codec.EncodeInternal(reply), cancellation).ConfigureAwait(false);
        await log.WriteLineAsync($"player joined {request.PlayerId} on cell server {reply.Server}").ConfigureAwait(false);
    }

    private async Task ReplyAsync(Incoming item, byte[] bytes, CancellationToken cancellation)
    {
        if (item.ReplyTo is { Length: > 0 } replyTo)
        {
            await nats.PublishAsync(replyTo, bytes, cancellationToken: cancellation).ConfigureAwait(false);
        }
    }

    // The gateway announces a departure like it does to a cell server: an envelope naming the player.
    private static int? TryDecodeLeft(byte[] data)
    {
        try
        {
            var envelope = Codec.DecodeEnvelope(data);
            return envelope.PlayerId > 0 ? envelope.PlayerId : null;
        }
        catch (MessagePackSerializationException)
        {
            return null;
        }
    }

    private enum Kind
    {
        Join,
        Assignment,
        Left,
    }

    private readonly record struct Incoming(Kind Kind, byte[] Data, string? ReplyTo);
}
