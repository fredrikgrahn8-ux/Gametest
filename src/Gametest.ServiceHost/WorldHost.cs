using System.Threading.Channels;
using Gametest.Rules;
using Gametest.Rules.Fights;
using Gametest.Rules.Protocol;
using MessagePack;
using NATS.Client.Core;
using NATS.Net;

namespace Gametest.ServiceHost;

/// <summary>
/// Runs the world module over NATS: the <see cref="World"/>, the ownership <see cref="Registry"/> and the registry's
/// store. The subscription and the clock only queue; the one loop is the only place that touches the world, the
/// registry, the store and the players in transit, and it sends the replies, so all of them stay single-threaded. Once a second, after the check
/// for silent servers, the registry's cell manager may change the map by load.
/// </summary>
public sealed partial class WorldHost(World world, Registry registry, IRegistryStore store, string presetJson, INatsClient nats, TextWriter log, TimeProvider time)
{
    private static readonly TimeSpan CheckEvery = TimeSpan.FromSeconds(1);

    private readonly Channel<Incoming> queue = Channel.CreateUnbounded<Incoming>(new UnboundedChannelOptions { SingleReader = true });
    private readonly HashSet<(int Server, long Fence)> acceptedSaid = [];
    private readonly HashSet<(int Server, long Fence)> refusedSaid = [];
    private readonly HashSet<(int Server, long Fence)> staleSaid = [];

    // Numbers taken from the store for a replacement or a move that did not happen, lowest first. They are the next
    // ones handed out, by a registration, a replacement or a move, so a number handed out is always higher than every
    // number handed out before it.
    private readonly Queue<long> spareFences = [];

    // Every player in the world by the newest reports; touched only by the one loop.
    private readonly PlayersHere here = new();

    // The players each cell server has in transit; single-threaded, so touched only by the one loop.
    private readonly ClaimsInTransit transit = new();

    /// <summary>
    /// The world's clock, picked once as the world module starts: the preset's start time of day now. Every cell server
    /// that registers, again or in place of another, is given this same clock. A preset's clock that waits is let go by the
    /// first report of a player out of town (<see cref="News"/>), once.
    /// </summary>
    public WorldClock Clock { get; private set; } = WorldClock.Start(world.Preset.Clock, time.GetUtcNow().ToUnixTimeMilliseconds());

    /// <summary>
    /// The text of the fight's file and the seed of its throws, as <see cref="FightSource"/> read and drew them when the world
    /// module started; null and 0 in a world without a fight. Every cell server is given the same.
    /// </summary>
    public (string? Json, ulong Seed) Fight { get; init; }

    /// <summary>
    /// Registers cell server <paramref name="server"/> under <paramref name="fence"/>: its assignment, with the preset,
    /// the map, the world's <see cref="Clock"/> and its <see cref="Fight"/>, and the partition change to publish.
    /// </summary>
    public (AssignmentReply Reply, PartitionChanged Change) Register(int server, long fence)
    {
        var change = registry.Register(server, fence, time.GetUtcNow());
        return (new AssignmentReply(presetJson, fence, change.Map, Clock, Fight.Json, Fight.Seed), change);
    }

    /// <summary>
    /// An answer to a report with what the world has to tell beside the verdict, in a world with an outpost: the clock, let
    /// go now if it waited and an accepted report has a player out of town, and every player in the world.
    /// </summary>
    /// <param name="report">The report.</param>
    /// <param name="reply">The answer to it.</param>
    /// <returns>The answer to send.</returns>
    public OwnedReply News(OwnedReport report, OwnedReply reply)
    {
        ArgumentNullException.ThrowIfNull(report);
        ArgumentNullException.ThrowIfNull(reply);
        if (!world.Preset.Outpost)
        {
            return reply;
        }

        if (reply.Verdict == Verdict.Accepted)
        {
            here.Take(report);
            if (report.Out)
            {
                Clock = Clock.LetGo(time.GetUtcNow().ToUnixTimeMilliseconds());
            }
        }

        return reply with { Clock = Clock, Here = here.Now };
    }

    /// <summary>The answer to a <c>world.map</c> request: the registry's map, with each server's fencing numbers.</summary>
    public byte[] MapAnswer() => Codec.EncodeInternal(registry.Map);

    /// <summary>
    /// Empties the registry's store and writes the starting map, reads the players of a world that is kept, then runs until
    /// cancelled or until a part fails.
    /// Returns false on failure.
    /// </summary>
    public async Task<bool> RunAsync(CancellationToken cancellation)
    {
        await store.ResetAsync(cancellation).ConfigureAwait(false);
        await store.SaveMapAsync(registry.Map, cancellation).ConfigureAwait(false);
        await log.WriteLineAsync(store is MemoryRegistryStore ? "registry: in memory" : "registry: PostgreSQL").ConfigureAwait(false);
        await log.WriteLineAsync($"world clock: origin {Clock.OriginUnixMs}, {Goes(Clock)} from {Clock.StartAtMs} ms").ConfigureAwait(false);
        if (Fight.Json is { } json)
        {
            await log.WriteLineAsync(FightSource.Says(FightFile.Parse(json))).ConfigureAwait(false);
        }

        if (KeepsWorld)
        {
            try
            {
                await ResumeAsync(cancellation).ConfigureAwait(false);
            }
            catch (OperationCanceledException) when (cancellation.IsCancellationRequested)
            {
                return true;
            }
        }

        return await Supervisor.RunAsync("the world module", log, cancellation, ListenAsync, ClockAsync, LoopAsync).ConfigureAwait(false);
    }

    private static string Goes(WorldClock clock) => clock switch
    {
        { Fixed: true } => "pinned",
        { Waits: true } => "waiting",
        _ => "running",
    };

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
                Subjects.WorldNeverIn => Kind.NeverIn,
                Subjects.WorldOwned => Kind.Owned,
                Subjects.WorldMap => Kind.Map,
                _ => null,
            };
            // A map request carries nothing, and an empty payload may arrive as no data at all.
            if (kind is { } known && (message.Data is not null || known == Kind.Map))
            {
                queue.Writer.TryWrite(new Incoming(known, message.Data ?? [], message.ReplyTo, time.GetUtcNow()));
            }
        }
    }

    /// <summary>Queues the check for silent servers, and the cell manager after it, once a second.</summary>
    private async Task ClockAsync(CancellationToken cancellation)
    {
        using var timer = new PeriodicTimer(CheckEvery, time);
        while (await timer.WaitForNextTickAsync(cancellation).ConfigureAwait(false))
        {
            queue.Writer.TryWrite(new Incoming(Kind.Check, [], null, time.GetUtcNow()));
        }
    }

    private async Task LoopAsync(CancellationToken cancellation)
    {
        await foreach (var item in queue.Reader.ReadAllAsync(cancellation).ConfigureAwait(false))
        {
            await TryHandleAsync(item, cancellation).ConfigureAwait(false);
        }
    }

    private async Task HandleAsync(Incoming item, CancellationToken cancellation)
    {
        switch (item.Kind)
        {
            case Kind.Join:
                await HandleJoinAsync(item, cancellation).ConfigureAwait(false);
                break;
            case Kind.Assignment:
                await HandleAssignmentAsync(item, cancellation).ConfigureAwait(false);
                break;
            case Kind.Owned:
                await HandleOwnedAsync(item, cancellation).ConfigureAwait(false);
                break;
            case Kind.Map:
                await SettleMapAsync(cancellation).ConfigureAwait(false);
                await ReplyAsync(item, MapAnswer(), cancellation).ConfigureAwait(false);
                break;
            case Kind.Check:
                await SettleAsync(cancellation).ConfigureAwait(false);
                await CheckSilentAsync(item.CameAt, cancellation).ConfigureAwait(false);
                await ManageAsync(item.CameAt, cancellation).ConfigureAwait(false);
                break;
            case Kind.Left:
            case Kind.NeverIn:
                if ((item.Kind == Kind.Left ? Left(item.Data) : NeverIn(item.Data)) is { } said)
                {
                    await log.WriteLineAsync(said).ConfigureAwait(false);
                }

                break;
        }
    }

    private async Task HandleJoinAsync(Incoming item, CancellationToken cancellation)
    {
        if (Codec.TryDecodeInternal<JoinRequest>(item.Data) is not { } request)
        {
            return;
        }

        await SettleMapAsync(cancellation).ConfigureAwait(false);
        var reply = world.Join(request.PlayerId);
        await ReplyAsync(item, Codec.EncodeInternal(reply), cancellation).ConfigureAwait(false);
        await log.WriteLineAsync($"player joined {request.PlayerId} on cell server {reply.Server}").ConfigureAwait(false);
    }

    private async Task HandleAssignmentAsync(Incoming item, CancellationToken cancellation)
    {
        if (Codec.TryDecodeInternal<AssignmentRequest>(item.Data) is not { } request)
        {
            return;
        }

        await SettleAsync(cancellation).ConfigureAwait(false);
        await KeepSparesAsync(1, cancellation).ConfigureAwait(false);
        var fence = spareFences.Dequeue();
        var (reply, change) = Register(request.Server, fence);
        await SaveMapAsync(change.Map, TellAsync, cancellation).ConfigureAwait(false);

        async Task TellAsync(CancellationToken token)
        {
            registry.Told(request.Server, time.GetUtcNow());
            await ReplyAsync(item, Codec.EncodeInternal(reply), token).ConfigureAwait(false);
            await nats.PublishAsync(Subjects.PartitionChanged, Codec.EncodeInternal(change), cancellationToken: token).ConfigureAwait(false);
            await log.WriteLineAsync($"cell server {request.Server} registered with fencing number {fence}").ConfigureAwait(false);
        }
    }

    private async Task HandleOwnedAsync(Incoming item, CancellationToken cancellation)
    {
        if (Codec.TryDecodeInternal<OwnedReport>(item.Data) is not { } report)
        {
            return;
        }

        // That it came counts, also when it cannot be answered.
        var verdict = registry.Report(report.Server, report.Fence, report.Players.Length, report.Loads, item.CameAt);
        await SettleAsync(cancellation).ConfigureAwait(false);
        await AnswerReportAsync(item, report, verdict, cancellation).ConfigureAwait(false);
    }

    private async Task AnswerReportAsync(Incoming item, OwnedReport report, Verdict verdict, CancellationToken cancellation)
    {
        var reply = await ClaimAsync(report, verdict, token => AnswerReportAsync(item, report, verdict, token), cancellation).ConfigureAwait(false);
        if (verdict == Verdict.Accepted && reply.Verdict != Verdict.Accepted)
        {
            await log.WriteLineAsync($"the registry's store refused cell server {report.Server}'s players under fencing number {report.Fence}; it is told it was replaced").ConfigureAwait(false);
        }

        verdict = reply.Verdict;
        var current = reply.Fence;
        var waited = Clock.Waits;
        await ReplyAsync(item, Codec.EncodeInternal(News(report, reply)), cancellation).ConfigureAwait(false);
        if (waited && !Clock.Waits)
        {
            await log.WriteLineAsync($"world clock: the first left town, and it goes: origin {Clock.OriginUnixMs}").ConfigureAwait(false);
        }

        if (verdict == Verdict.Accepted && acceptedSaid.Add((report.Server, report.Fence)))
        {
            await log.WriteLineAsync($"cell server {report.Server} writes its players with fencing number {report.Fence}").ConfigureAwait(false);
        }
        else if (verdict == Verdict.Stale && staleSaid.Add((report.Server, report.Fence)))
        {
            // The server is still the current one; its report only raced its new number.
            await log.WriteLineAsync($"cell server {report.Server} reported under its earlier fencing number {report.Fence}; it is given {current}").ConfigureAwait(false);
        }
        else if (verdict == Verdict.Replaced && refusedSaid.Add((report.Server, report.Fence)))
        {
            await log.WriteLineAsync($"refused cell server {report.Server}: fencing number {report.Fence} is old").ConfigureAwait(false);
        }
    }

    private async Task CheckSilentAsync(DateTimeOffset at, CancellationToken cancellation)
    {
        // ReplaceSilent asks for the survivor's number synchronously, so one is taken from the store before the call.
        await KeepSparesAsync(1, cancellation).ConfigureAwait(false);
        var spare = spareFences.Peek();
        var change = registry.ReplaceSilent(at, spareFences.Dequeue);
        if (change is null)
        {
            return;
        }

        await SaveMapAsync(change.Map, TellAsync, cancellation).ConfigureAwait(false);

        async Task TellAsync(CancellationToken token)
        {
            foreach (var move in change.Moves)
            {
                // The replaced server's rows are gone with the map; its transits and completions go with them.
                transit.Forget(move.From);
                here.Forget(move.From);
            }

            await nats.PublishAsync(Subjects.PartitionChanged, Codec.EncodeInternal(change), cancellationToken: token).ConfigureAwait(false);
            foreach (var move in change.Moves)
            {
                await log.WriteLineAsync($"cell server {move.From} is silent; its cells go to cell server {move.To} (fencing number {spare})").ConfigureAwait(false);
            }
        }
    }

    /// <summary>Asks the cell manager for one change; a change is saved, published and said in one line.</summary>
    private async Task ManageAsync(DateTimeOffset at, CancellationToken cancellation)
    {
        // A move or a drift asks for two numbers synchronously, the giver's first.
        await KeepSparesAsync(2, cancellation).ConfigureAwait(false);
        var change = registry.Manage(at, spareFences.Dequeue);
        if (change is null || registry.LastChange is not { } done)
        {
            return;
        }

        await SaveMapAsync(change.Map, TellAsync, cancellation).ConfigureAwait(false);

        async Task TellAsync(CancellationToken token)
        {
            await nats.PublishAsync(Subjects.PartitionChanged, Codec.EncodeInternal(change), cancellationToken: token).ConfigureAwait(false);
            await log.WriteLineAsync(done.Describe()).ConfigureAwait(false);
        }
    }

    private async Task KeepSparesAsync(int count, CancellationToken cancellation)
    {
        while (spareFences.Count < count)
        {
            spareFences.Enqueue(await store.NextFenceAsync(cancellation).ConfigureAwait(false));
            await DatabaseAnsweredAsync().ConfigureAwait(false);
        }
    }

    private async Task ReplyAsync(Incoming item, byte[] bytes, CancellationToken cancellation)
    {
        if (item.ReplyTo is { Length: > 0 } replyTo)
        {
            await nats.PublishAsync(replyTo, bytes, cancellationToken: cancellation).ConfigureAwait(false);
        }
    }

    /// <summary>
    /// A player's body is gone, says the cell server that had it: its place is free, and it was last judged to be where the server
    /// says (<see cref="LastSeen"/>); without that it was never found after another server fell (<see cref="World.LeaveUnfound"/>).
    /// Only a server that runs its cells now is believed.
    /// </summary>
    /// <param name="data">The envelope.</param>
    /// <returns>What to log; null for nothing.</returns>
    public string? Left(byte[] data)
    {
        if (TryDecodeLeft(data) is not { } envelope)
        {
            return null;
        }

        if (!Fencing.IsCurrentInstance(registry.Map, envelope.Server, envelope.Fence))
        {
            return null;
        }

        var said = $"player left {envelope.PlayerId}";
        if (envelope.Payload is not { Length: > 0 })
        {
            world.LeaveUnfound(envelope.PlayerId);
            return said;
        }

        if (Codec.TryDecodeInternal<LastSeen>(envelope.Payload) is not { } last)
        {
            return null;
        }

        world.Leave(envelope.PlayerId);
        world.Saw(envelope.PlayerId, last);
        return $"{said}{Environment.NewLine}player {envelope.PlayerId} was last on cell server {envelope.Server}";
    }

    /// <summary>A player's window was gone before it came in, says the gateway: its place is free, and what is known of it stands.</summary>
    /// <param name="data">The envelope.</param>
    /// <returns>What to log; null for nothing.</returns>
    public string? NeverIn(byte[] data)
    {
        if (TryDecodeLeft(data) is not { } envelope)
        {
            return null;
        }

        world.LeaveUnseen(envelope.PlayerId);
        return $"player {envelope.PlayerId} left before it came in";
    }

    // A departure is announced as it is to a cell server: an envelope naming the player.
    private static Envelope? TryDecodeLeft(byte[] data)
    {
        try
        {
            var envelope = Codec.DecodeEnvelope(data);
            return envelope.PlayerId > 0 ? envelope : null;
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
        NeverIn,
        Owned,
        Map,
        Check,
    }

    // CameAt is when it came, not when it is handled: in a wait for the database a report may lie here longer than a server may be silent.
    private readonly record struct Incoming(Kind Kind, byte[] Data, string? ReplyTo, DateTimeOffset CameAt);
}
