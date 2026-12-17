using System.Diagnostics;
using System.Globalization;
using System.Threading.Channels;
using Gametest.Rules;
using Gametest.Rules.Protocol;
using MessagePack;
using NATS.Client.Core;
using NATS.Net;

namespace Gametest.CellServer;

/// <summary>
/// Runs a <see cref="Cell"/> over NATS as cell server <c>server</c>, under the fencing number and partition map the
/// world module gave it. It hands a player that walks into a neighbour's cells over to that neighbour once the world
/// module has accepted a report without the player, takes over the players a neighbour hands to it, sends each
/// neighbour shadows of its players near the border, and reports its players to the world module in the turn they
/// change, in every turn a hand-over is held, and every second besides. It takes a new number or map when told,
/// takes up a fallen server's players from their next state, and stops when it was replaced. Its
/// <see cref="CellInbox"/>, opened before the assignment was asked for, only queues what it receives, the verdicts on
/// the reports too; the turn loop is the one place that touches the cell, the number and the map, so they stay
/// single-threaded.
/// </summary>
public sealed class CellHost
{
    /// <summary>The NATS header that names the cell server a hand-over comes from.</summary>
    public const string FromServerHeader = "Gametest-From-Server";

    /// <summary>
    /// For this many turns after a hand-over, the player's states that still arrive here are sent on to the new
    /// owner, until the gateway has switched the route.
    /// </summary>
    public const uint ForwardTurns = 10;

    private static readonly TimeSpan TurnLength = TimeSpan.FromMilliseconds(TurnClock.TurnMilliseconds);
    private static readonly TimeSpan ReportEvery = TimeSpan.FromSeconds(1);

    // In a turn with a held hand-over, the report's reply, and one report again after a Stale, are awaited this long in all.
    private static readonly TimeSpan ReportWait = TimeSpan.FromMilliseconds(40);

    // A hand-over held longer than this is said once.
    private const uint HeldTooLongTurns = 10;

    private readonly Cell cell;
    private readonly Preset preset;
    private readonly int server;
    private readonly string serverCommit;
    private readonly INatsClient nats;
    private readonly TextWriter log;

    private readonly CellInbox inbox;

    // Players handed over lately: the cell server they went to, and the last turn their states are sent on.
    private readonly Dictionary<int, (int Server, uint Until)> forwards = [];

    // Players released but not yet sent, each waiting for an accepted report without it.
    private readonly HandOverHold hold = new();

    // Each refused sender and number is said once.
    private readonly HashSet<(IncomingKind Kind, int Server, long Fence)> refusedSaid = [];

    // Touched only by the turn loop.
    private long fence;
    private PartitionMap map;
    private Partition partition;
    private int[] neighbours;
    private bool replaced;

    // A newer map was taken this turn: the members still here are told the new borders once the leavers are gone.
    private bool mapTaken;

    // The players and number of the last report, and when it went out; when the last verdict came back.
    private int[]? reportedPlayers;
    private long reportedFence;
    private DateTimeOffset reportedAt;
    private long reportNumber;
    private DateTimeOffset verdictAt = DateTimeOffset.UtcNow;
    private bool silentSaid;

    public CellHost(Cell cell, Preset preset, int server, long fence, PartitionMap map, string serverCommit, INatsClient nats, CellInbox inbox, TextWriter log)
    {
        ArgumentNullException.ThrowIfNull(map);
        ArgumentNullException.ThrowIfNull(inbox);
        this.cell = cell;
        this.preset = preset;
        this.server = server;
        this.serverCommit = serverCommit;
        this.nats = nats;
        this.inbox = inbox;
        this.log = log;
        this.fence = fence;
        this.map = map;
        partition = Partition.FromMap(map);
        neighbours = NeighboursIn(partition);
    }

    /// <summary>
    /// The direct shadow route, when <c>SHADOWS=direct</c>: the shadows go to the neighbours through it instead of
    /// NATS. What it receives was posted to the inbox, so it meets the same fencing check as shadows from NATS.
    /// </summary>
    internal DirectShadows? Direct { get; init; }

    /// <summary>
    /// Runs until cancelled, until a part fails, or until the world module says this server was replaced. Returns
    /// false on failure and when it was replaced.
    /// </summary>
    public async Task<bool> RunAsync(CancellationToken cancellation)
    {
        using var stopping = CancellationTokenSource.CreateLinkedTokenSource(cancellation);
        List<Func<CancellationToken, Task>> parts = [inbox.ListenAsync, token => TurnLoopAsync(stopping, token)];
        if (Direct is { } direct)
        {
            parts.Add(direct.ListenAsync);
        }

        var healthy = await Supervisor.RunAsync("the cell server", log, stopping.Token, [.. parts]).ConfigureAwait(false);
        return healthy && !replaced;
    }

    private async Task TurnLoopAsync(CancellationTokenSource stopping, CancellationToken cancellation)
    {
        using var timer = new PeriodicTimer(TurnLength);
        while (await timer.WaitForNextTickAsync(cancellation).ConfigureAwait(false))
        {
            await TurnAsync(cancellation).ConfigureAwait(false);
            if (replaced)
            {
                await stopping.CancelAsync().ConfigureAwait(false);
                return;
            }
        }
    }

    /// <summary>
    /// One turn: what has arrived, then the release of players now in a neighbour's cells, then the shadows for
    /// each neighbour, then the tick, all on the one clock every server shares. The report of the players owned after
    /// the turn goes out before anything else the turn sends, on the same connection. A released player's hand-over
    /// is held until a report without it is accepted, so the world module has written the giver's claim without the
    /// player before the taker can claim it.
    /// </summary>
    private async Task TurnAsync(CancellationToken cancellation)
    {
        var turn = TurnClock.TurnAt(DateTimeOffset.UtcNow);
        var toPlayers = new List<(int PlayerId, bool Reliable, IMessage Message)>();
        var toServers = new List<(string Subject, byte[] Data, NatsHeaders? Headers)>();
        var directShadows = new List<(int Neighbour, byte[] Data)>();

        foreach (var expired in forwards.Where(f => f.Value.Until < turn).Select(f => f.Key).ToList())
        {
            forwards.Remove(expired);
        }

        while (inbox.TryRead(out var item))
        {
            Handle(item, turn, toPlayers, toServers);
            if (replaced)
            {
                // Nothing more is sent under the old number.
                return;
            }
        }

        HandOverLeavers(turn);
        if (mapTaken)
        {
            mapTaken = false;
            log.WriteLine($"the map is now version {map.Version}: {partition.Leaves.Count} leaves, {partition.Leaves.Values.Count(o => o == server)} of them mine");
            foreach (var (playerId, _) in cell.Members)
            {
                AddTestInfo(playerId, toPlayers);
            }
        }

        CastShadows(toServers, directShadows);

        foreach (var (playerId, message) in cell.Tick(turn))
        {
            toPlayers.Add((playerId, false, message));
        }

        // The report goes out before the hand-overs, on the same connection. That the world module then sees a giver's
        // claim without a player before the taker's claim with it relies on the cluster's one NATS server and on the
        // world module reading all reports through its one queue; a NATS cluster or a second world subscription would
        // need another guarantee, or the bot check's "twice" may count a hand-over.
        var released = await ReportAsync(cancellation).ConfigureAwait(false);
        if (replaced)
        {
            return;
        }

        foreach (var playerId in hold.HeldLongerThan(turn, HeldTooLongTurns))
        {
            log.WriteLine($"cell server {server} holds the hand-over of {playerId}: no accepted report");
        }

        // The hand-overs the report released go right after it, and before the turn's shadows, so the taker never
        // gets a shadow list without the player before the player itself.
        var handOvers = new List<(string Subject, byte[] Data, NatsHeaders? Headers)>();
        SendHandOvers(released, turn, handOvers);
        foreach (var (subject, data, headers) in handOvers.Concat(toServers))
        {
            await nats.PublishAsync(subject, data, headers, cancellationToken: cancellation).ConfigureAwait(false);
        }

        // Direct shadows leave after the turn's hand-overs, as they do on NATS, where both go in this one loop. Sent
        // earlier, the taker could get a shadow list without the player just handed to it before the hand-over, and
        // the player would vanish there for a turn: more would change than the carrier.
        foreach (var (neighbour, data) in directShadows)
        {
            Direct?.Send(neighbour, data);
        }

        foreach (var (playerId, reliable, message) in toPlayers)
        {
            var envelope = new Envelope(playerId, reliable, Codec.Encode(message), server, fence);
            await nats.PublishAsync(Subjects.ToPlayer, Codec.EncodeEnvelope(envelope), cancellationToken: cancellation).ConfigureAwait(false);
        }
    }

    /// <summary>
    /// Reports the players this server owns, under its fencing number, when they or the number changed since the last
    /// report, when a hand-over is held, and every second besides. A released player is not a member, so it is not
    /// owned. With no hand-over held the verdict comes back through the inbox; with one held the reply is awaited
    /// (see <see cref="RequestReportAsync"/>). Returns the hand-overs an accepted report released.
    /// </summary>
    private async Task<IReadOnlyList<(int Target, HandOver HandOver)>> ReportAsync(CancellationToken cancellation)
    {
        var now = DateTimeOffset.UtcNow;
        int[] players = [.. cell.Members.Select(m => m.PlayerId).Order()];
        if (hold.IsEmpty
            && reportedPlayers is not null
            && players.SequenceEqual(reportedPlayers)
            && fence == reportedFence
            && now - reportedAt < ReportEvery)
        {
            return [];
        }

        if (now - verdictAt > ReportEvery + ReportEvery && !silentSaid)
        {
            await log.WriteLineAsync("the world module does not answer the report").ConfigureAwait(false);
            silentSaid = true;
        }

        if (!hold.IsEmpty)
        {
            return await RequestReportAsync(players, cancellation).ConfigureAwait(false);
        }

        await nats.PublishAsync(Subjects.WorldOwned, NextReport(players), replyTo: inbox.VerdictSubject, cancellationToken: cancellation).ConfigureAwait(false);
        return [];
    }

    /// <summary>
    /// Sends the report as a request and awaits its reply, within <see cref="ReportWait"/> in all. After a Stale the
    /// new number and map are taken and the players are reported once more, if the time allows. No reply in time
    /// leaves the hand-overs held; the next turn reports again.
    /// </summary>
    private async Task<IReadOnlyList<(int Target, HandOver HandOver)>> RequestReportAsync(int[] players, CancellationToken cancellation)
    {
        var waited = Stopwatch.StartNew();
        List<(int Target, HandOver HandOver)> released = [];
        for (var attempt = 0; attempt < 2; attempt++)
        {
            var left = ReportWait - waited.Elapsed;
            if (left <= TimeSpan.Zero)
            {
                break;
            }

            var report = NextReport(players);
            byte[]? data;
            try
            {
                var answer = await nats.RequestAsync<byte[], byte[]>(
                    Subjects.WorldOwned,
                    report,
                    replyOpts: new NatsSubOpts { Timeout = left },
                    cancellationToken: cancellation).ConfigureAwait(false);
                data = answer.Data;
            }
            catch (Exception e) when (e is NatsNoReplyException or NatsNoRespondersException)
            {
                break;
            }

            verdictAt = DateTimeOffset.UtcNow;
            silentSaid = false;
            if (data is null || Codec.TryDecodeInternal<OwnedReply>(data) is not { } reply)
            {
                await log.WriteLineAsync("refused a verdict that is not valid, such as one with a map with overlapping leaves").ConfigureAwait(false);
                break;
            }

            released.AddRange(TakeVerdict(reply));
            if (reply.Verdict != Verdict.Stale)
            {
                break;
            }
        }

        return released;
    }

    /// <summary>The next numbered report of these players, under the current number and map, noted as the last one sent.</summary>
    private byte[] NextReport(int[] players)
    {
        reportNumber++;
        var loads = partition.LoadsOf(server, cell.Members.Select(m => (m.State.XCm, m.State.ZCm)));
        reportedPlayers = players;
        reportedFence = fence;
        reportedAt = DateTimeOffset.UtcNow;
        return Codec.EncodeInternal(new OwnedReport(server, fence, players, [.. loads], reportNumber));
    }

    private void Handle(
        Incoming item,
        uint turn,
        List<(int PlayerId, bool Reliable, IMessage Message)> toPlayers,
        List<(string Subject, byte[] Data, NatsHeaders? Headers)> toServers)
    {
        switch (item.Kind)
        {
            case IncomingKind.Joined:
                if (TryDecodeEnvelope(item.Data) is { Payload: { } payload } joined && Codec.TryDecodeInternal<JoinReply>(payload) is { } reply)
                {
                    Join(joined.PlayerId, reply.Place, toPlayers);
                }

                break;
            case IncomingKind.Left:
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
            case IncomingKind.State:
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
                        var result = cell.Update(envelope.PlayerId, state);
                        if (result == UpdateResult.TakenUp)
                        {
                            log.WriteLine($"took up {envelope.PlayerId}");
                            AddTestInfo(envelope.PlayerId, toPlayers);
                        }
                        else if (result == UpdateResult.Ignored)
                        {
                            // A player whose hand-over is held is still routed here; its bridge follows it, as it
                            // does while its states are forwarded.
                            cell.UpdateBridge(envelope.PlayerId, state);
                        }
                    }
                }

                break;
            case IncomingKind.HandOver:
                if (Codec.TryDecodeInternal<HandOver>(item.Data) is { } handOver
                    && (item.FromServer is not { } sender || IsCurrent(IncomingKind.HandOver, sender, handOver.Fence)))
                {
                    Adopt(handOver, item.FromServer, toPlayers, toServers);
                }

                break;
            case IncomingKind.Shadows:
                if (Codec.TryDecodeInternal<ShadowCopies>(item.Data) is { } copies
                    && copies.FromServer != server
                    && IsCurrent(IncomingKind.Shadows, copies.FromServer, copies.Fence))
                {
                    cell.SetShadows(copies.FromServer, copies.Players, turn);
                }

                break;
            case IncomingKind.Taken:
                if (TryDecodeEnvelope(item.Data) is { PlayerId: > 0 } taken)
                {
                    cell.Expect(taken.PlayerId);
                }

                break;
            case IncomingKind.PartitionChanged:
                if (Codec.TryDecodeInternal<PartitionChanged>(item.Data) is { } changed)
                {
                    Take(changed.Map, changed.Map.Servers.FirstOrDefault(s => s.Server == server)?.Current);
                }
                else
                {
                    log.WriteLine("refused a partition change that is not valid, such as a map with overlapping leaves");
                }

                break;
            case IncomingKind.Verdict:
                verdictAt = DateTimeOffset.UtcNow;
                silentSaid = false;
                if (Codec.TryDecodeInternal<OwnedReply>(item.Data) is { } verdict)
                {
                    // A late reply sends the hand-overs it releases in this turn, after the turn's report.
                    SendHandOvers(TakeVerdict(verdict), turn, toServers);
                }
                else
                {
                    log.WriteLine("refused a verdict that is not valid, such as one with a map with overlapping leaves");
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

        toServers.Add((Subjects.GatewayRoute, Codec.EncodeInternal(new Route(handOver.PlayerId, server, fence)), null));
        var from = fromServer is { } n ? n.ToString(CultureInfo.InvariantCulture) : "an unknown cell server";
        log.WriteLine($"adopted {handOver.PlayerId} from {from}");
        AddTestInfo(handOver.PlayerId, toPlayers);
    }

    /// <summary>
    /// Releases each player now owned by a neighbour, with the inertia band, and holds its hand-over until the world
    /// module accepts this turn's coming report, the first without the player.
    /// </summary>
    private void HandOverLeavers(uint turn)
    {
        foreach (var (playerId, state) in cell.Members)
        {
            var owner = partition.OwnerWithInertia(server, state.XCm, state.ZCm);
            if (owner == server || cell.Release(playerId) is not { } handOver)
            {
                continue;
            }

            hold.Hold(owner, handOver, reportNumber + 1, turn);
        }
    }

    /// <summary>
    /// Sends released hand-overs under the current fencing number, and from now on sends the player's states that
    /// still arrive here on to the new owner, until the gateway has switched the route.
    /// </summary>
    private void SendHandOvers(
        IReadOnlyList<(int Target, HandOver HandOver)> released,
        uint turn,
        List<(string Subject, byte[] Data, NatsHeaders? Headers)> toServers)
    {
        foreach (var (target, handOver) in released)
        {
            var headers = new NatsHeaders { [FromServerHeader] = server.ToString(CultureInfo.InvariantCulture) };
            toServers.Add((Subjects.Cell(target, "handover"), Codec.EncodeInternal(handOver with { Fence = fence }), headers));
            forwards[handOver.PlayerId] = (target, turn + ForwardTurns);
            log.WriteLine($"handed over {handOver.PlayerId} to {target}");
        }
    }

    /// <summary>
    /// Sends each neighbour its shadows every turn, an empty list too, so a shadow that has left goes at once. With the
    /// direct route the same bytes are queued for UDP, sent after the turn's NATS messages; otherwise they are
    /// published with them.
    /// </summary>
    private void CastShadows(List<(string Subject, byte[] Data, NatsHeaders? Headers)> toServers, List<(int Neighbour, byte[] Data)> directShadows)
    {
        var members = cell.Members;
        foreach (var neighbour in neighbours)
        {
            Other[] near =
            [
                .. members
                    .Where(m => partition.NeighboursWithin(server, m.State.XCm, m.State.ZCm, Partition.ShadowRangeCm).Contains(neighbour))
                    .Select(m => new Other(m.PlayerId, m.State)),
            ];
            var data = Codec.EncodeInternal(new ShadowCopies(server, near, fence));
            if (Direct is not null)
            {
                directShadows.Add((neighbour, data));
            }
            else
            {
                toServers.Add((Subjects.Cell(neighbour, "shadows"), data, null));
            }
        }
    }

    private void AddTestInfo(int playerId, List<(int PlayerId, bool Reliable, IMessage Message)> toPlayers)
    {
        if (preset.ShowBorder)
        {
            toPlayers.Add((playerId, true, new TestInfo(server, [.. partition.Borders()])));
        }
    }

    /// <summary>
    /// Whether a hand-over or shadows come from the sender's running instance, by the map held here. A refusal is
    /// said once per sender and number.
    /// </summary>
    private bool IsCurrent(IncomingKind kind, int sender, long senderFence)
    {
        if (Fencing.IsCurrentInstance(map, sender, senderFence))
        {
            return true;
        }

        if (refusedSaid.Add((kind, sender, senderFence)))
        {
            var what = kind == IncomingKind.HandOver ? "a hand-over" : "shadows";
            log.WriteLine($"refused {what} from cell server {sender}: fencing number {senderFence} is old");
        }

        return false;
    }

    /// <summary>
    /// Stale: the reply's number and map are taken. Replaced: the held hand-overs are dropped and the server stops.
    /// Accepted: the hand-overs held for this report or an earlier one are released, and returned to be sent.
    /// </summary>
    private IReadOnlyList<(int Target, HandOver HandOver)> TakeVerdict(OwnedReply reply)
    {
        switch (reply.Verdict)
        {
            case Verdict.Stale:
                Take(reply.Map, reply.Fence);
                break;
            case Verdict.Replaced:
                log.WriteLine($"cell server {server} was replaced (fencing number {fence} is old); it stops");
                hold.Drop();
                replaced = true;
                return [];
        }

        return hold.Release(reply.Number, reply.Verdict);
    }

    /// <summary>
    /// Takes a newer map, and a higher fencing number for this server. A map in which this instance is no longer
    /// the current one is not taken, nor its numbers, which belong to the instance that replaced it; the next
    /// report's verdict stops this one.
    /// </summary>
    private void Take(PartitionMap newMap, long? newFence)
    {
        if (!Fencing.IsCurrentInstance(newMap, server, fence))
        {
            return;
        }

        var changed = false;
        if (newMap.Version > map.Version)
        {
            map = newMap;
            partition = Partition.FromMap(newMap);
            DropShadowsOfTheFallen(newMap);
            neighbours = NeighboursIn(partition);
            changed = true;
            mapTaken = true;
        }

        if (newFence is { } number && number > fence)
        {
            fence = number;
            changed = true;
        }

        if (changed)
        {
            log.WriteLine($"cell server {server} takes partition version {map.Version} with fencing number {fence}");
        }
    }

    /// <summary>
    /// A neighbour that went silent keeps its last shadows on screen until the registry gives its cells away; then
    /// a server the map marks replaced, or that is no longer in the partition, has its shadows dropped.
    /// </summary>
    private void DropShadowsOfTheFallen(PartitionMap newMap)
    {
        foreach (var other in neighbours.Union(newMap.Servers.Select(s => s.Server)).Where(s => s != server))
        {
            if (!partition.Servers.Contains(other) || newMap.Servers.Any(s => s.Server == other && s.Replaced))
            {
                cell.DropShadowsOf(other);
            }
        }
    }

    private int[] NeighboursIn(Partition current) => [.. current.Servers.Where(s => s != server).Order()];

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
}

/// <summary>
/// A cell server's subscriptions to <c>cell.&lt;n&gt;.&gt;</c>, <c>partition.changed</c> and its own inbox for the
/// verdicts on its reports, opened before it asks the world module for its assignment, and the one queue the turn loop
/// reads. A cell server that comes back before it was replaced is told at once, after its assignment reply, that its
/// players were moved to it, and the gateway sends each of them a <c>taken</c>; opened later, it would miss them, and
/// those players would stand frozen for good. What arrives before the turn loop starts waits in the queue.
/// </summary>
public sealed class CellInbox : IAsyncDisposable
{
    private readonly Channel<Incoming> queue = Channel.CreateUnbounded<Incoming>(new UnboundedChannelOptions { SingleReader = true });
    private readonly INatsSub<byte[]> cellSub;
    private readonly INatsSub<byte[]> partitionSub;
    private readonly INatsSub<byte[]> verdictSub;
    private readonly CancellationTokenSource stop = new();
    private readonly Task pumps;
    private readonly string joinedSubject;
    private readonly string leftSubject;
    private readonly string stateSubject;
    private readonly string handOverSubject;
    private readonly string shadowsSubject;
    private readonly string takenSubject;

    private CellInbox(int server, INatsSub<byte[]> cellSub, INatsSub<byte[]> partitionSub, INatsSub<byte[]> verdictSub)
    {
        this.cellSub = cellSub;
        this.partitionSub = partitionSub;
        this.verdictSub = verdictSub;
        joinedSubject = Subjects.Cell(server, "joined");
        leftSubject = Subjects.Cell(server, "left");
        stateSubject = Subjects.Cell(server, "state");
        handOverSubject = Subjects.Cell(server, "handover");
        shadowsSubject = Subjects.Cell(server, "shadows");
        takenSubject = Subjects.Cell(server, "taken");
        pumps = Task.WhenAll(
            Task.Run(() => PumpAsync(cellSub, KindOf), CancellationToken.None),
            Task.Run(() => PumpAsync(partitionSub, _ => IncomingKind.PartitionChanged), CancellationToken.None),
            Task.Run(() => PumpAsync(verdictSub, _ => IncomingKind.Verdict), CancellationToken.None));
    }

    /// <summary>The subject the world module answers this instance's reports on; no other instance listens there.</summary>
    public string VerdictSubject => verdictSub.Subject;

    /// <summary>
    /// Subscribes, and returns once the NATS server has the subscriptions, so anything published after this,
    /// such as the answer to the assignment request, is caught. One subscription for the whole cell keeps the
    /// order of a player's joined, state and left.
    /// </summary>
    public static async Task<CellInbox> OpenAsync(INatsClient nats, int server, CancellationToken cancellation)
    {
        ArgumentNullException.ThrowIfNull(nats);
        var all = $"cell.{server.ToString(CultureInfo.InvariantCulture)}.>";
        var cellSub = await nats.Connection.SubscribeCoreAsync<byte[]>(all, cancellationToken: cancellation).ConfigureAwait(false);
        var partitionSub = await nats.Connection.SubscribeCoreAsync<byte[]>(Subjects.PartitionChanged, cancellationToken: cancellation).ConfigureAwait(false);
        var verdictSub = await nats.Connection.SubscribeCoreAsync<byte[]>(nats.Connection.NewInbox(), cancellationToken: cancellation).ConfigureAwait(false);
        var inbox = new CellInbox(server, cellSub, partitionSub, verdictSub);
        try
        {
            // The PONG comes after the server has taken the SUBs.
            await nats.PingAsync(cancellation).ConfigureAwait(false);
        }
        catch
        {
            await inbox.DisposeAsync().ConfigureAwait(false);
            throw;
        }

        return inbox;
    }

    /// <summary>A part for the supervisor: ends, or fails, when a subscription does.</summary>
    public Task ListenAsync(CancellationToken cancellation) => pumps.WaitAsync(cancellation);

    public async ValueTask DisposeAsync()
    {
        await stop.CancelAsync().ConfigureAwait(false);
        await cellSub.DisposeAsync().ConfigureAwait(false);
        await partitionSub.DisposeAsync().ConfigureAwait(false);
        await verdictSub.DisposeAsync().ConfigureAwait(false);
        try
        {
            await pumps.ConfigureAwait(false);
        }
        catch (OperationCanceledException)
        {
            // Stopped with the token.
        }

        stop.Dispose();
    }

    private void Post(Incoming item) => queue.Writer.TryWrite(item);

    /// <summary>
    /// Shadows that came over the direct route: queued like shadows from NATS, so they meet the same case and its
    /// fencing check.
    /// </summary>
    internal void PostShadows(byte[] data) => Post(new Incoming(IncomingKind.Shadows, data, null));

    internal bool TryRead(out Incoming item) => queue.Reader.TryRead(out item);

    private async Task PumpAsync(INatsSub<byte[]> sub, Func<string, IncomingKind?> kindOf)
    {
        await foreach (var message in sub.Msgs.ReadAllAsync(stop.Token).ConfigureAwait(false))
        {
            if (kindOf(message.Subject) is { } kind && message.Data is { } data)
            {
                Post(new Incoming(kind, data, FromServer(message.Headers)));
            }
        }
    }

    private IncomingKind? KindOf(string subject) => subject switch
    {
        var s when s == joinedSubject => IncomingKind.Joined,
        var s when s == leftSubject => IncomingKind.Left,
        var s when s == stateSubject => IncomingKind.State,
        var s when s == handOverSubject => IncomingKind.HandOver,
        var s when s == shadowsSubject => IncomingKind.Shadows,
        var s when s == takenSubject => IncomingKind.Taken,
        _ => null,
    };

    private static int? FromServer(NatsHeaders? headers) =>
        headers is not null
        && headers.TryGetValue(CellHost.FromServerHeader, out var values)
        && int.TryParse(values.ToString(), NumberStyles.None, CultureInfo.InvariantCulture, out var n)
        && n > 0
            ? n
            : null;
}

internal enum IncomingKind
{
    Joined,
    Left,
    State,
    HandOver,
    Shadows,
    Taken,
    PartitionChanged,
    Verdict,
}

internal readonly record struct Incoming(IncomingKind Kind, byte[] Data, int? FromServer);
