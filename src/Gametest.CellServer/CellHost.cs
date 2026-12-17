using System.Globalization;
using System.Threading.Channels;
using Gametest.Rules;
using Gametest.Rules.Protocol;
using MessagePack;
using NATS.Client.Core;
using NATS.Net;

namespace Gametest.CellServer;

/// <summary>
/// Runs a <see cref="Cell"/> over NATS as cell server <c>server</c>. It hands a player that walks into a
/// neighbour's cells over to that neighbour, takes over the players a neighbour hands to it, and sends each
/// neighbour shadows of its players near the border. The subscription only queues what it receives; the turn
/// loop is the one place that touches the cell, so the cell stays single-threaded.
/// </summary>
public sealed class CellHost(Cell cell, Preset preset, int server, string serverCommit, INatsClient nats, TextWriter log)
{
    /// <summary>The NATS header that names the cell server a hand-over comes from.</summary>
    public const string FromServerHeader = "Gametest-From-Server";

    /// <summary>
    /// For this many turns after a hand-over, the player's states that still arrive here are sent on to the new
    /// owner, until the gateway has switched the route.
    /// </summary>
    public const uint ForwardTurns = 10;

    private static readonly TimeSpan TurnLength = TimeSpan.FromMilliseconds(TurnClock.TurnMilliseconds);

    private readonly string joinedSubject = Subjects.Cell(server, "joined");
    private readonly string leftSubject = Subjects.Cell(server, "left");
    private readonly string stateSubject = Subjects.Cell(server, "state");
    private readonly string handOverSubject = Subjects.Cell(server, "handover");
    private readonly string shadowsSubject = Subjects.Cell(server, "shadows");
    private readonly int[] neighbours = [.. preset.Partition.Servers.Where(s => s != server).Order()];

    // Players handed over lately: the cell server they went to, and the last turn their states are sent on.
    private readonly Dictionary<int, (int Server, uint Until)> forwards = [];

    private readonly Channel<Incoming> queue = Channel.CreateUnbounded<Incoming>(new UnboundedChannelOptions { SingleReader = true });

    /// <summary>Runs until cancelled or until a listener or the turn loop fails. Returns false on failure.</summary>
    public async Task<bool> RunAsync(CancellationToken cancellation)
    {
        using var linked = CancellationTokenSource.CreateLinkedTokenSource(cancellation);
        var tasks = new List<Task>
        {
            Task.Run(() => ListenAsync(linked.Token), CancellationToken.None),
            Task.Run(() => TurnLoopAsync(linked.Token), CancellationToken.None),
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
                await log.WriteLineAsync($"the cell server stops because a part of it failed: {e.Message}").ConfigureAwait(false);
            }
        }

        if (healthy && !cancellation.IsCancellationRequested)
        {
            await log.WriteLineAsync("the cell server stops because a part of it ended unexpectedly").ConfigureAwait(false);
            healthy = false;
        }

        return healthy;
    }

    private async Task TurnLoopAsync(CancellationToken cancellation)
    {
        using var timer = new PeriodicTimer(TurnLength);
        while (await timer.WaitForNextTickAsync(cancellation).ConfigureAwait(false))
        {
            await TurnAsync(cancellation).ConfigureAwait(false);
        }
    }

    /// <summary>One subscription for the whole cell, so NATS keeps the order of a player's joined, state and left.</summary>
    private async Task ListenAsync(CancellationToken cancellation)
    {
        var all = $"cell.{server.ToString(CultureInfo.InvariantCulture)}.>";
        await foreach (var message in nats.SubscribeAsync<byte[]>(all, cancellationToken: cancellation).ConfigureAwait(false))
        {
            Kind? kind = message.Subject switch
            {
                var s when s == joinedSubject => Kind.Joined,
                var s when s == leftSubject => Kind.Left,
                var s when s == stateSubject => Kind.State,
                var s when s == handOverSubject => Kind.HandOver,
                var s when s == shadowsSubject => Kind.Shadows,
                _ => null,
            };
            if (kind is { } known && message.Data is { } data)
            {
                queue.Writer.TryWrite(new Incoming(known, data, FromServer(message.Headers)));
            }
        }
    }

    /// <summary>
    /// One turn: what has arrived, then the hand-overs of players now in a neighbour's cells, then the shadows
    /// for each neighbour, then the tick, all on the one clock every server shares.
    /// </summary>
    private async Task TurnAsync(CancellationToken cancellation)
    {
        var turn = TurnClock.TurnAt(DateTimeOffset.UtcNow);
        var toPlayers = new List<(int PlayerId, bool Reliable, IMessage Message)>();
        var toServers = new List<(string Subject, byte[] Data, NatsHeaders? Headers)>();

        foreach (var expired in forwards.Where(f => f.Value.Until < turn).Select(f => f.Key).ToList())
        {
            forwards.Remove(expired);
        }

        while (queue.Reader.TryRead(out var item))
        {
            Handle(item, turn, toPlayers, toServers);
        }

        HandOverLeavers(turn, toServers);
        CastShadows(toServers);

        foreach (var (playerId, message) in cell.Tick(turn))
        {
            toPlayers.Add((playerId, false, message));
        }

        foreach (var (subject, data, headers) in toServers)
        {
            await nats.PublishAsync(subject, data, headers, cancellationToken: cancellation).ConfigureAwait(false);
        }

        foreach (var (playerId, reliable, message) in toPlayers)
        {
            var envelope = new Envelope(playerId, reliable, Codec.Encode(message));
            await nats.PublishAsync(Subjects.ToPlayer, Codec.EncodeEnvelope(envelope), cancellationToken: cancellation).ConfigureAwait(false);
        }
    }

    private void Handle(
        Incoming item,
        uint turn,
        List<(int PlayerId, bool Reliable, IMessage Message)> toPlayers,
        List<(string Subject, byte[] Data, NatsHeaders? Headers)> toServers)
    {
        switch (item.Kind)
        {
            case Kind.Joined:
                if (TryDecodeEnvelope(item.Data) is { Payload: { } payload } joined && Codec.TryDecodeInternal<JoinReply>(payload) is { } reply)
                {
                    Join(joined.PlayerId, reply.Place, toPlayers);
                }

                break;
            case Kind.Left:
                if (TryDecodeEnvelope(item.Data) is { } left)
                {
                    log.WriteLine($"client left {left.PlayerId}");
                    forwards.Remove(left.PlayerId);
                    foreach (var (playerId, message) in cell.Leave(left.PlayerId))
                    {
                        toPlayers.Add((playerId, true, message));
                    }
                }

                break;
            case Kind.State:
                if (TryDecodeEnvelope(item.Data) is { } envelope && TryDecodeState(envelope.Payload) is { } state)
                {
                    // Sent after the hand-over, so the new owner gets it after it has adopted the player. The bridge
                    // here moves with it, so this side's watchers see no hold until the new owner's shadow comes.
                    if (forwards.TryGetValue(envelope.PlayerId, out var forward))
                    {
                        toServers.Add((Subjects.Cell(forward.Server, "state"), item.Data, null));
                        cell.UpdateBridge(envelope.PlayerId, state);
                    }
                    else
                    {
                        cell.Update(envelope.PlayerId, state);
                    }
                }

                break;
            case Kind.HandOver:
                if (Codec.TryDecodeInternal<HandOver>(item.Data) is { } handOver)
                {
                    Adopt(handOver, item.FromServer, toPlayers, toServers);
                }

                break;
            case Kind.Shadows:
                if (Codec.TryDecodeInternal<ShadowCopies>(item.Data) is { } copies && copies.FromServer != server)
                {
                    cell.SetShadows(copies.FromServer, copies.Players, turn);
                }

                break;
        }
    }

    private void Join(int playerId, State place, List<(int PlayerId, bool Reliable, IMessage Message)> toPlayers)
    {
        Welcome welcome;
        try
        {
            welcome = cell.Join(playerId, place, serverCommit);
        }
        catch (InvalidOperationException)
        {
            log.WriteLine($"client {playerId} joined twice; the second join is ignored");
            return;
        }

        log.WriteLine($"client joined {playerId}");
        toPlayers.Add((playerId, true, welcome));
        AddTestInfo(playerId, toPlayers);
    }

    private void Adopt(
        HandOver handOver,
        int? fromServer,
        List<(int PlayerId, bool Reliable, IMessage Message)> toPlayers,
        List<(string Subject, byte[] Data, NatsHeaders? Headers)> toServers)
    {
        try
        {
            cell.Adopt(handOver);
            forwards.Remove(handOver.PlayerId);
        }
        catch (InvalidOperationException)
        {
            log.WriteLine($"player {handOver.PlayerId} was handed over but is already here; the hand-over is ignored");
            return;
        }

        toServers.Add((Subjects.GatewayRoute, Codec.EncodeInternal(new Route(handOver.PlayerId, server)), null));
        var from = fromServer is { } n ? n.ToString(CultureInfo.InvariantCulture) : "an unknown cell server";
        log.WriteLine($"adopted {handOver.PlayerId} from {from}");
        AddTestInfo(handOver.PlayerId, toPlayers);
    }

    /// <summary>Releases each player now owned by a neighbour, with the inertia band, and sends it there.</summary>
    private void HandOverLeavers(uint turn, List<(string Subject, byte[] Data, NatsHeaders? Headers)> toServers)
    {
        foreach (var (playerId, state) in cell.Members)
        {
            var owner = preset.Partition.OwnerWithInertia(server, state.XCm, state.ZCm);
            if (owner == server || cell.Release(playerId) is not { } handOver)
            {
                continue;
            }

            var headers = new NatsHeaders { [FromServerHeader] = server.ToString(CultureInfo.InvariantCulture) };
            toServers.Add((Subjects.Cell(owner, "handover"), Codec.EncodeInternal(handOver), headers));
            forwards[playerId] = (owner, turn + ForwardTurns);
            log.WriteLine($"handed over {playerId} to {owner}");
        }
    }

    /// <summary>Sends each neighbour its shadows every turn, an empty list too, so a shadow that has left goes at once.</summary>
    private void CastShadows(List<(string Subject, byte[] Data, NatsHeaders? Headers)> toServers)
    {
        var members = cell.Members;
        foreach (var neighbour in neighbours)
        {
            Other[] near =
            [
                .. members
                    .Where(m => preset.Partition.NeighboursWithin(server, m.State.XCm, m.State.ZCm, Partition.ShadowRangeCm).Contains(neighbour))
                    .Select(m => new Other(m.PlayerId, m.State)),
            ];
            toServers.Add((Subjects.Cell(neighbour, "shadows"), Codec.EncodeInternal(new ShadowCopies(server, near)), null));
        }
    }

    private void AddTestInfo(int playerId, List<(int PlayerId, bool Reliable, IMessage Message)> toPlayers)
    {
        if (preset.ShowBorder)
        {
            toPlayers.Add((playerId, true, new TestInfo(server, [.. preset.Partition.Borders()])));
        }
    }

    private static int? FromServer(NatsHeaders? headers) =>
        headers is not null
        && headers.TryGetValue(FromServerHeader, out var values)
        && int.TryParse(values.ToString(), NumberStyles.None, CultureInfo.InvariantCulture, out var n)
        && n > 0
            ? n
            : null;

    private static Envelope? TryDecodeEnvelope(byte[] data)
    {
        try
        {
            return Codec.DecodeEnvelope(data);
        }
        catch (MessagePackSerializationException)
        {
            return null;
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
        HandOver,
        Shadows,
    }

    private readonly record struct Incoming(Kind Kind, byte[] Data, int? FromServer);
}
