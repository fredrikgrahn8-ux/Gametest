using System.Threading.Channels;
using Gametest.Rules;
using Gametest.Rules.Protocol;
using MessagePack;
using NATS.Client.Core;
using NATS.Net;

namespace Gametest.CellServer;

/// <summary>
/// Runs a <see cref="Cell"/> over NATS. The subscriptions only queue what they receive; the turn loop is the
/// one place that touches the cell, so the cell stays single-threaded.
/// </summary>
public sealed class CellHost(Cell cell, string serverCommit, INatsClient nats, TextWriter log)
{
    private static readonly TimeSpan TurnLength = TimeSpan.FromMilliseconds(100);

    private readonly Channel<Incoming> queue = Channel.CreateUnbounded<Incoming>(new UnboundedChannelOptions { SingleReader = true });

    public async Task RunAsync(CancellationToken cancellation)
    {
        using var linked = CancellationTokenSource.CreateLinkedTokenSource(cancellation);
        var subscriptions = new[]
        {
            Task.Run(() => ListenAsync(Subjects.Joined, Kind.Joined, linked.Token), CancellationToken.None),
            Task.Run(() => ListenAsync(Subjects.Left, Kind.Left, linked.Token), CancellationToken.None),
            Task.Run(() => ListenAsync(Subjects.State, Kind.State, linked.Token), CancellationToken.None),
        };

        try
        {
            using var timer = new PeriodicTimer(TurnLength);
            while (await timer.WaitForNextTickAsync(linked.Token).ConfigureAwait(false))
            {
                await TurnAsync(linked.Token).ConfigureAwait(false);
            }
        }
        catch (OperationCanceledException) when (cancellation.IsCancellationRequested)
        {
            // Stopped on request.
        }
        finally
        {
            await linked.CancelAsync().ConfigureAwait(false);
            try
            {
                await Task.WhenAll(subscriptions).ConfigureAwait(false);
            }
            catch (OperationCanceledException)
            {
                // The listeners end with the token.
            }
        }
    }

    private async Task ListenAsync(string subject, Kind kind, CancellationToken cancellation)
    {
        await foreach (var message in nats.SubscribeAsync<byte[]>(subject, cancellationToken: cancellation).ConfigureAwait(false))
        {
            if (message.Data is { } data)
            {
                queue.Writer.TryWrite(new Incoming(kind, data));
            }
        }
    }

    private async Task TurnAsync(CancellationToken cancellation)
    {
        var outgoing = new List<(int PlayerId, bool Reliable, IMessage Message)>();
        while (queue.Reader.TryRead(out var item))
        {
            Handle(item, outgoing);
        }

        foreach (var (playerId, message) in cell.Tick())
        {
            outgoing.Add((playerId, false, message));
        }

        foreach (var (playerId, reliable, message) in outgoing)
        {
            var envelope = new Envelope(playerId, reliable, Codec.Encode(message));
            await nats.PublishAsync(Subjects.ToPlayer, Codec.EncodeEnvelope(envelope), cancellationToken: cancellation).ConfigureAwait(false);
        }
    }

    private void Handle(Incoming item, List<(int PlayerId, bool Reliable, IMessage Message)> outgoing)
    {
        Envelope envelope;
        try
        {
            envelope = Codec.DecodeEnvelope(item.Data);
        }
        catch (MessagePackSerializationException)
        {
            return;
        }

        switch (item.Kind)
        {
            case Kind.Joined:
                try
                {
                    var welcome = cell.Join(envelope.PlayerId, serverCommit);
                    log.WriteLine($"client joined {envelope.PlayerId}");
                    outgoing.Add((envelope.PlayerId, true, welcome));
                }
                catch (InvalidOperationException)
                {
                    log.WriteLine($"client {envelope.PlayerId} joined twice; the second join is ignored");
                }

                break;
            case Kind.Left:
                log.WriteLine($"client left {envelope.PlayerId}");
                foreach (var (playerId, message) in cell.Leave(envelope.PlayerId))
                {
                    outgoing.Add((playerId, true, message));
                }

                break;
            case Kind.State:
                if (TryDecodeState(envelope.Payload) is { } state)
                {
                    cell.Update(envelope.PlayerId, state);
                }

                break;
        }
    }

    private static PlayerState? TryDecodeState(byte[] payload)
    {
        try
        {
            return Codec.Decode(payload) as PlayerState;
        }
        catch (MessagePackSerializationException)
        {
            return null;
        }
    }

    private enum Kind
    {
        Joined,
        Left,
        State,
    }

    private readonly record struct Incoming(Kind Kind, byte[] Data);
}
