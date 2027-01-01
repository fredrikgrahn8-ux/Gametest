using System.Diagnostics;
using System.Globalization;
using System.Threading.Channels;
using Gametest.Logic;
using Gametest.Logic.Ledger;
using Gametest.Logic.Outposts;
using Gametest.Logic.Work;
using Gametest.Rules;
using Gametest.Rules.Ledger;
using Gametest.Rules.Load;
using Gametest.Rules.Protocol;
using Gametest.Rules.Saving;
using Gametest.Rules.Sending;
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
/// takes up a fallen server's players from their next state, stamps its bookings with its number, and stops when it was
/// replaced (the world module's verdict, or the ledger or the saving refusing its number). Its
/// <see cref="CellInbox"/>, opened before the assignment was asked for, only queues what it receives, the verdicts on
/// the reports too; the turn loop is the one place that touches the cell, the number and the map, so they stay
/// single-threaded. The turn loop alone also feeds its <see cref="LoadFigures"/>, and every
/// <see cref="LoadFigures.WindowTurns"/> turns sends each of its players the window's <see cref="ServerFigures"/>.
/// </summary>
public sealed partial class CellHost
{
    /// <summary>The NATS header that names the cell server a hand-over comes from.</summary>
    public const string FromServerHeader = "Gametest-From-Server";

    /// <summary>
    /// The NATS header, with any value, of a hand-over that is sent again because the cell server it went to fell, or for the first time
    /// after it was held too long: nobody saw the turns between.
    /// </summary>
    public const string AgainHeader = "Gametest-Again";

    /// <summary>
    /// For this many turns after a hand-over, the player's states that still arrive here are sent on to the new
    /// owner, until the gateway has switched the route.
    /// </summary>
    public const uint ForwardTurns = 10;

    /// <summary>
    /// A hand-over sent is kept at most this many turns, ten seconds, in case its target falls before it adopts the
    /// player (<see cref="KeptHandOvers"/>): enough for the three seconds of silence and the partition change after them.
    /// </summary>
    public const uint KeptTurns = 100;

    private const int ServerTurnsPerSecond = 1000 / TurnClock.TurnMilliseconds;

    private static readonly TimeSpan TurnLength = TimeSpan.FromMilliseconds(TurnClock.TurnMilliseconds);
    private static readonly TimeSpan ReportEvery = TimeSpan.FromSeconds(1);

    // In a turn with a held hand-over, the report's reply, and one report again after a Stale, are awaited this long in all.
    private static readonly TimeSpan ReportWait = TimeSpan.FromMilliseconds(40);

    /// <summary>
    /// A save is sent only while the world module has answered one of this server's reports within this time: a server
    /// woken after a freeze saves nothing before it learns it was replaced. The AI's first figure of 20 December 2026.
    /// </summary>
    public static readonly TimeSpan SaveFreshFor = TimeSpan.FromSeconds(2);

    // A hand-over held longer than this is said once, and goes as one that is sent again (AgainHeader).
    private const uint HeldTooLongTurns = 10;

    // The kinds of garbage collection read every turn, in this order.
    private static readonly GCKind[] GcKinds = [GCKind.Ephemeral, GCKind.FullBlocking, GCKind.Background];

    private readonly Cell cell;
    private readonly Preset preset;
    private readonly int server;
    private readonly string serverCommit;
    private readonly INatsClient nats;
    private readonly TextWriter log;

    private readonly CellInbox inbox;

    // The load figures and the garbage collector's pauses: fed and read by the turn loop only, as neither is thread-safe.
    private readonly LoadFigures load;
    private readonly GcPauseFeed gcPauses = new();

    // Players handed over lately: the cell server they went to, and the last turn their states are sent on.
    private readonly Dictionary<int, (int Server, uint Until)> forwards = [];

    // Players released but not yet sent, each waiting for an accepted report without it.
    private readonly HandOverHold hold = new();

    // Hand-overs sent, kept until the player's states stop coming here, to go again if the target falls before it adopts.
    private readonly KeptHandOvers kept = new(KeptTurns, ForwardTurns);

    // What each member was last sent of the others, so only changes go out reliably; made when the player is first in
    // a tick here (a join or a hand-over to this server) and dropped in the first tick without it (a leave or a hand-over away).
    private readonly Dictionary<int, Outbox> outboxes = [];

    /// <summary>Where everyone was at the last range recompute; every outbox finds its range in it.</summary>
    private Neighbourhood? grid;

    // The players kept back from a silent server, each said once per silent spell.
    private readonly HashSet<(int PlayerId, int Owner)> keptSaid = [];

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

    // The players, players in transit and number of the last report, and when it went out; when the last verdict came back.
    private int[]? reportedPlayers;
    private InTransit[] reportedTransit = [];

    // The transit list of each report sent whose verdict has not come, by number: a reply's Taken is matched against
    // the targets its own report listed. At most ReportsRemembered are kept.
    private readonly SortedDictionary<long, InTransit[]> transitSent = [];
    private const int ReportsRemembered = 64;
    private long reportedFence;
    private DateTimeOffset reportedAt;
    private long reportNumber;

    // The highest report number a verdict has come back for, and whether a report NATS refused has been said.
    private long answeredNumber;
    private bool reportFailedSaid;
    private const int MaxBookingSendsPerTurn = 200;
    private readonly BookingOutbox bookings = new();
    private readonly Stopwatch bookingClock = Stopwatch.StartNew();
    private long bookingsLoggedAtMs;
    private long burnLoggedAtMs;
    private uint? lastBookedTurn;

    // Whether the preset's crates have been put in the booking outbox; done in the first turn.
    private bool cratesPlaced;
    private DateTimeOffset verdictAt = DateTimeOffset.UtcNow;
    private bool silentSaid;

    // The players adopted this turn, saved at once; the saves sent and the saving service's answers, logged every 10 s.
    private readonly List<int> adoptedThisTurn = [];
    private long savesSent;
    private long savesAnswered;
    private long playersSaved;
    private long playersKept;
    private long saveLoggedAtMs;

    // The fallen servers whose cells came to this one, whose saves are asked for this turn.
    private readonly List<int> loadsToAsk = [];

    // The fallen servers whose save was asked for and not yet answered, with the turn their wait ends; no silo is sent meanwhile.
    private readonly Dictionary<int, uint> loadsPending = [];

    // The silo's place went to another server in a map taken this turn (Saves.SiloLost), with the partition this server
    // owned it in: once the turn's work is logged and booked, the silo is sent once against that partition and forgotten.
    private (int To, Partition Before)? siloLost;

    // The silo's place came from another live server in a map taken this turn (Saves.SiloGained): the server it came from.
    private int? siloGainedFrom;

    // The live move being answered: the server the place came from, the turn its row is asked for (null once asked), and
    // the turn the wait for the answer ends (null once answered or over); no silo is sent from the gain until then.
    private int siloMoveFrom;
    private uint? siloMoveAskAt;
    private uint? siloMoveAwaitedUntil;

    // The turn of the thing load asked for the silo and not yet answered; only the answer to that ask is taken, and a late
    // one still is if no step was finished here. The ask's turn is the last token of its reply subject.
    private uint? siloMoveAskedTurn;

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
        cell.NeighboursNear = NearTo;
        load = new LoadFigures(server);
    }

    /// <summary>
    /// The direct shadow route, when <c>SHADOWS=direct</c>: the shadows go to the neighbours through it instead of
    /// NATS. What it receives was posted to the inbox, so it meets the same fencing check as shadows from NATS.
    /// </summary>
    internal DirectShadows? Direct { get; init; }

    /// <summary>
    /// True when <c>LEDGER_TRIAL=1</c>: the members are booked trial changes at the economy service, sent again with the
    /// same key until answered. False books nothing and changes nothing.
    /// </summary>
    public bool LedgerTrial { get; init; }

    /// <summary>
    /// The world's clock, from the world module's registration reply, and from its answers to the reports where the clock may
    /// be let go: every welcome and every turn's state carries its time of day.
    /// </summary>
    public required WorldClock Clock { get; set; }

    /// <summary>
    /// Runs until cancelled, until a part fails, or until the world module, the ledger or the saving says this server was
    /// replaced. Returns false on failure and when it was replaced.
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
        var took = new Stopwatch();
        while (await timer.WaitForNextTickAsync(cancellation).ConfigureAwait(false))
        {
            // The turn's time runs from its start to just before the wait for the next.
            took.Restart();
            await TurnAsync(cancellation).ConfigureAwait(false);
            if (replaced)
            {
                await stopping.CancelAsync().ConfigureAwait(false);
                return;
            }

            took.Stop();
            CountTurn(took.Elapsed);
        }
    }

    /// <summary>
    /// One turn: what has arrived, then the one who keeps watch, then the fight, then the release of players now in a neighbour's cells, then the shadows for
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

        kept.Expire(turn);

        // Verdicts that came since the last turn first: a late accepted one sends its hand-overs in this turn, after
        // this turn's report.
        var released = new List<ReleasedHandOver>();
        TakeWaitingVerdicts(released);
        if (replaced)
        {
            return;
        }

        TakeSavedPlayers();

        // The ledger's answers first, so this turn's actions see what it has booked.
        TakeLedgerReplies(turn, toPlayers);
        if (replaced)
        {
            // The ledger refused this server's number: nothing more is sent under it.
            return;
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

        TendTheWatch(turn, toPlayers);
        RunFight(turn, toPlayers);

        // Players taken up in a cell that knows no thing are told their backpack at once (Ruling 11).
        foreach (var (playerId, message) in cell.TakeUpBackpacks())
        {
            toPlayers.Add((playerId, true, message));
        }

        // Who has woken is put back to where it stands now before it is handed over, for the client does not go there by itself.
        TellTheWoken(toPlayers);
        HandOverLeavers(turn);
        foreach (var playerId in hold.Players)
        {
            cell.KeepBridge(playerId, turn);
        }

        if (mapTaken)
        {
            mapTaken = false;
            await log.WriteLineAsync($"the map is now version {map.Version}: {partition.Leaves.Count} leaves, {partition.Leaves.Values.Count(o => o == server)} of them mine").ConfigureAwait(false);
            foreach (var (playerId, _) in cell.Steered)
            {
                AddTestInfo(playerId, toPlayers);
            }
        }

        CastShadows(toServers, directShadows);

        // The work of this turn is counted before SendWorld, which ticks the cell: the heard window and the working
        // step it decides on are those of this turn, so this call must run before SendWorld ticks.
        foreach (var (playerId, message) in cell.Work(turn))
        {
            toPlayers.Add((playerId, true, message));
        }

        LogWork();

        // What a member's ore or cells came to since it was last told, whatever changed them: a lift, a deal, the ledger.
        foreach (var (playerId, message) in cell.HoldingsToTell())
        {
            toPlayers.Add((playerId, true, message));
        }

        // The order's taker is told what others deliver to it, on whichever cell server it is.
        foreach (var (playerId, message) in cell.TakersToTell())
        {
            toPlayers.Add((playerId, true, message));
        }

        foreach (var (playerId, message) in cell.OutpostToTell())
        {
            toPlayers.Add((playerId, true, message));
        }

        foreach (var (playerId, message) in cell.OrderToTell())
        {
            toPlayers.Add((playerId, true, message));
        }

        foreach (var (playerId, message) in cell.LockersToTell())
        {
            toPlayers.Add((playerId, true, message));
        }

        foreach (var (playerId, message) in cell.BesideToTell(turn))
        {
            toPlayers.Add((playerId, true, message));
        }

        TellOfDistress(toPlayers);

        SendWorld(turn, toPlayers);
        TendTheLeaving(turn, toPlayers, toServers);

        // The report goes out before the hand-overs. A hand-over is sent only after the world module has accepted (and
        // written) a report without the player, so the taker's claim cannot be counted before the giver's release,
        // whatever the NATS topology or the number of world subscriptions.
        await ReportAsync(released, cancellation).ConfigureAwait(false);
        if (replaced)
        {
            return;
        }

        foreach (var playerId in hold.HeldLongerThan(turn, HeldTooLongTurns))
        {
            await log.WriteLineAsync($"cell server {server} holds the hand-over of {playerId}: no accepted report").ConfigureAwait(false);
        }

        // The hand-overs the verdicts released go right after the report, and before the turn's shadows, so the taker never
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

        // The lamps draw, and each member whose lamp or charges changed is told.
        foreach (var (playerId, message) in cell.DrawLamps(turn))
        {
            toPlayers.Add((playerId, true, message));
        }

        // The moves into and out of the places that end this turn, and each member's backpack with its new places.
        var finished = cell.FinishMoves(turn, out var ended);
        foreach (var (playerId, message) in finished)
        {
            toPlayers.Add((playerId, true, message));
        }

        foreach (var (playerId, move) in ended)
        {
            saveNow.Add(playerId);
            await log.WriteLineAsync(move.IsSwap
                ? string.Create(CultureInfo.InvariantCulture, $"gear: player {playerId} swapped thing {move.Out} for thing {move.Thing} in place {(byte)move.To}")
                : string.Create(CultureInfo.InvariantCulture, $"gear: player {playerId} put thing {move.Thing} in place {(byte)move.To}")).ConfigureAwait(false);
        }

        await BookAsync(turn, cancellation).ConfigureAwait(false);
        await AskThingsAsync(turn, cancellation).ConfigureAwait(false);
        await AskLoadsAsync(cancellation).ConfigureAwait(false);
        await AskKeptAsync(turn, cancellation).ConfigureAwait(false);
        await MoveSiloAsync(turn, cancellation).ConfigureAwait(false);
        await SaveAsync(turn, toPlayers, cancellation).ConfigureAwait(false);
        if (replaced)
        {
            // The saving refused this server's number: nothing more is sent under it.
            return;
        }

        AddFiguresAtWindowEnd(toPlayers);
        await TellPlayersAsync(toPlayers, cancellation).ConfigureAwait(false);
    }

    /// <summary>
    /// The ledger's answers that came since the last turn: each booking reply settles its booking, and the cell applies
    /// the ones for its things (<see cref="Cell.Settle"/>), its lumps (<see cref="Cell.SettleLump"/>), its losses of
    /// ore (<see cref="Cell.SettleOre"/>), its takes of ore (<see cref="Cell.SettleTake"/>) and its fetches of it
    /// (<see cref="Cell.SettleFetch"/>); each things answer is taken with the turn it was asked in (<see cref="Cell.TakeThings"/>). Every member whose backpack changed, or whose
    /// action was refused, is told. Each load answer of the saving service is given to the cell
    /// (<see cref="Cell.TakeSave"/>) and logged.
    /// </summary>
    private void TakeLedgerReplies(uint turn, List<(int PlayerId, bool Reliable, IMessage Message)> toPlayers)
    {
        while (inbox.TryReadBookReply(out var data))
        {
            // A reply that is not a booking reply, such as the service's error reply, settles nothing.
            if (Codec.TryDecodeInternal<BookReply>(data) is { } reply && reply.IsValid())
            {
                var outcome = (BookOutcome)reply.Outcome;
                if (outcome == BookOutcome.Fenced)
                {
                    // The ledger holds a newer number for this server: it was replaced, and stops.
                    log.WriteLine(FenceBook.StopLine(server, fence, "ledger", reply.Key));
                    Stop();
                    return;
                }

                var resent = bookings.Sends(reply.Key) > 1;
                bookings.Settle(reply.Key, outcome);
                var thing = cell.IsPendingKey(reply.Key);
                foreach (var (playerId, message) in cell.Settle(reply.Key, outcome, turn, resent))
                {
                    toPlayers.Add((playerId, true, message));
                }

                // A lump of burned charge is settled in the cell, which counts it.
                thing |= cell.SettleLump(reply.Key, outcome, resent);

                // So is a loss of ore from the silo; refused, the ore is not given back (Ruling 8).
                var oreBooked = outcome == BookOutcome.Booked || (outcome == BookOutcome.Duplicate && resent);
                // A Duplicate is the same loss booked before, by a server that fell after it.
                if (cell.SettleOre(reply.Key, outcome) is { } ore)
                {
                    thing = outcome != BookOutcome.Duplicate;
                    if (oreBooked)
                    {
                        log.WriteLine(string.Create(CultureInfo.InvariantCulture, $"ore: {ore} ore lost from the silo booked"));
                    }
                }

                // And a take of ore by the hands that lifted it; refused, what they hold is not taken back (Ruling 4).
                // A Duplicate is the same take booked before, by a server that fell after it.
                if (cell.SettleTake(reply.Key, outcome) is { } taken)
                {
                    thing = outcome != BookOutcome.Duplicate;
                    if (oreBooked)
                    {
                        log.WriteLine(JobText.TakeBookedLine(taken));
                    }
                }

                if (cell.SettleDeal(reply.Key, outcome, turn, resent) is { } settled)
                {
                    thing = true;
                    toPlayers.Add((settled.PlayerId, true, settled.Message));
                    if (oreBooked)
                    {
                        log.WriteLine(OutpostText.LogLine(settled.PlayerId, settled.Message));
                    }
                }

                thing |= cell.SettleDistress(reply.Key, outcome, turn, resent);
                thing |= cell.SettleFetch(reply.Key, outcome, turn, resent);
                if (thing && !oreBooked)
                {
                    log.WriteLine($"the ledger refused {reply.Key}: {outcome}");
                }
            }
        }

        while (inbox.TryReadThingsReply(out var asked, out var data))
        {
            if (Codec.TryDecodeInternal<ThingsReply>(data) is { } reply)
            {
                foreach (var (playerId, message) in cell.TakeThings(reply, asked))
                {
                    toPlayers.Add((playerId, true, message));
                }
            }
        }

        while (inbox.TryReadLoadReply(out var data))
        {
            // A reply that is not a load answer, such as the service's error reply, ends no wait: the wait runs out.
            if (Codec.TryDecodeInternal<LoadReply>(data) is { } loaded && loaded.IsValid())
            {
                loadsPending.Remove(loaded.Server);
                var players = Saves.OfTakeover(loaded.Players, turn, KeepsWorld, cell.HasDistress || cell.Trial is not null);
                cell.TakeSave(players);
                log.WriteLine(string.Create(
                    CultureInfo.InvariantCulture,
                    $"loads the save of cell server {loaded.Server}: {players.Count} players, the newest {NewestAgeSeconds(players, turn):0.0} s old"));
                if (loaded.Silo is { } silo && Saves.OwnsSilo(partition, server) && TakesSiloFrom(loaded.Server))
                {
                    TakeSilo(loaded.Server, silo);
                }
            }
        }

        while (inbox.TryReadLoadThingReply(out var askedIn, out var data))
        {
            // A reply that is not a thing load answer, or that answers no ask or an older one, ends no wait: the wait runs out.
            if (Codec.TryDecodeInternal<LoadThingReply>(data) is not { } moved || !moved.IsValid() || moved.ThingId != Silo.ThingId)
            {
                continue;
            }

            if (siloWanted.Answered(Silo.ThingId, askedIn))
            {
                TakeKeptSilo(moved);
            }
            else if (askedIn == siloMoveAskedTurn)
            {
                siloMoveAskedTurn = null;
                siloMoveAwaitedUntil = null;
                if (Saves.OwnsSilo(partition, server))
                {
                    TakeMovedSilo(moved);
                }
            }
        }
    }

    /// <summary>
    /// The answer to the silo's thing load after a live move: no row (<see cref="LoadThingReply.Server"/> 0), or a row
    /// with no silo (one that does not decode at the service), starts the silo fresh here; a silo is taken as a takeover
    /// takes it (<see cref="TakeSilo"/>), with the server that wrote the row. A reply that does not decode here is not
    /// passed in: it is ignored, and the wait runs out.
    /// </summary>
    private void TakeMovedSilo(LoadThingReply moved)
    {
        if (moved.Server == 0 || moved.Silo is not { } silo)
        {
            log.WriteLine(JobText.SiloMovedFreshLine());
            return;
        }

        TakeSilo(moved.Server, silo);
    }

    /// <summary>
    /// Takes a saved silo (<see cref="Cell.TryTakeSiloSave"/>) and logs what came of it, naming the server whose save it
    /// was: loaded, with the lock and a half step done over; not loaded for work here; or not fitting.
    /// </summary>
    private void TakeSilo(int from, SavedSilo silo)
    {
        switch (cell.TryTakeSiloSave(silo))
        {
            case SiloTake.Taken:
                log.WriteLine(JobText.SiloLoadedLine(from, silo));
                if (cell.Repairs)
                {
                    log.WriteLine(JobText.LockLoadedLine(from, silo));
                }

                if (cell.SiloTakeDidOver)
                {
                    log.WriteLine(JobText.SiloHalfStepDoneOverLine(from));
                }

                break;
            case SiloTake.WorkedHere:
                log.WriteLine(JobText.SiloNotLoadedLine(from));
                break;
            case SiloTake.DoesNotFit:
                log.WriteLine(JobText.SiloDoesNotFitLine(from));
                break;
            default:
                throw new InvalidOperationException("a silo take that is not known");
        }
    }

    /// <summary>
    /// The age of the newest of <paramref name="saved"/> in <paramref name="turn"/>, in seconds rounded up to a tenth; 0
    /// when there is none, or when the save's turn is ahead.
    /// </summary>
    private static double NewestAgeSeconds(IReadOnlyList<SavedPlayer> saved, uint turn)
    {
        if (saved.Count == 0)
        {
            return 0;
        }

        var newest = saved.Max(p => p.Turn);
        var ageMs = newest >= turn ? 0L : (long)(turn - newest) * TurnClock.TurnMilliseconds;
        return (ageMs + 99) / 100 / 10.0;
    }

    /// <summary>
    /// Asks the saving service for the last save of each fallen server whose cells came to this one; the answer comes on
    /// this instance's load subject. A failed send is not a failure: the take-up waits out its second and goes on
    /// without the save.
    /// </summary>
    private async Task AskLoadsAsync(CancellationToken cancellation)
    {
        foreach (var from in loadsToAsk)
        {
            try
            {
                await nats.PublishAsync(Subjects.SavingLoad, Codec.EncodeInternal(new LoadRequest(from)), replyTo: inbox.LoadedSubject, cancellationToken: cancellation).ConfigureAwait(false);
            }
            catch (NatsException)
            {
                // The wait runs out.
            }
        }

        loadsToAsk.Clear();
    }

    /// <summary>
    /// Says in the log what this turn's work did to the silo: steps done, ore taken, hands and safe runs changed,
    /// disturbances, and the lock broken or mended, in that order.
    /// </summary>
    private void LogWork()
    {
        var repair = cell.WorkedJob == JobKind.Repair;
        foreach (var (playerId, step, way, oreLost) in cell.Finished)
        {
            log.WriteLine(repair
                ? JobText.RepairDoneLine(playerId, step, way)
                : oreLost >= 1
                ? string.Create(CultureInfo.InvariantCulture, $"work: player {playerId} done step {step} of the silo, {WorkWays.Name(way)}; {oreLost} ore lost")
                : string.Create(CultureInfo.InvariantCulture, $"work: player {playerId} done step {step} of the silo, {WorkWays.Name(way)}"));
        }

        // The ore the lifting hands took at the lift's finish, after the steps done.
        foreach (var (playerId, ore, oneAnchor) in cell.Taken)
        {
            log.WriteLine(JobText.TakeLine(playerId, ore, oneAnchor));
        }

        // A change of the silo's hand, after the steps done: the first hand the silo ever has gets no line.
        foreach (var change in cell.HandsChanged)
        {
            log.WriteLine(JobText.HandLine(change, ServerTurnsPerSecond, cell.WorkedJob));
        }

        // A change of a safe run, after the changes of hands: a stop first, then the asks in ascending player id.
        foreach (var change in cell.SafelyChanged)
        {
            log.WriteLine(JobText.SafelyLine(change, cell.WorkedJob));
        }

        // A countdown that came is the row of its step and way, so the comes line tells that row's own seconds.
        foreach (var (playerId, step, way, kind, change) in cell.Disturbed)
        {
            log.WriteLine(DisturbanceLine(repair, playerId, step, way, kind, change));
        }

        if (cell.LockBrokenBy >= 1)
        {
            log.WriteLine(JobText.LockBrokeLine(cell.LockBrokenBy));
        }

        if (cell.LockMended is { } mended)
        {
            log.WriteLine(JobText.LockMendedLine(mended));
        }
    }

    // The log line of a disturbance change: the repair's own, except for a countdown that was answered or let go.
    private string DisturbanceLine(bool repair, int playerId, int step, WorkWay way, DisturbanceKind kind, DisturbanceChange change)
    {
        if (repair && change != DisturbanceChange.WentOff)
        {
            return DisturbanceText.RepairLine(playerId, step, way, kind, change);
        }

        return change switch
        {
            DisturbanceChange.Came => string.Create(
                CultureInfo.InvariantCulture,
                $"disturbance: player {playerId}, step {step} of the silo, {WorkWays.Name(way)}: {DisturbanceText.Came(Disturbances.In(step - 1, way, cell.SiloNumbers)!)}"),
            DisturbanceChange.Gone => string.Create(
                CultureInfo.InvariantCulture,
                $"disturbance: player {playerId}, step {step} of the silo, {WorkWays.Name(way)}: {DisturbanceText.Name(kind)} is gone"),
            _ => string.Create(CultureInfo.InvariantCulture, $"disturbance: player {playerId} did not answer {DisturbanceText.Name(kind)}: {DisturbanceText.Consequence(kind, step)}{Missing(playerId, kind)}"),
        };
    }

    // What the unanswered line adds about the answering tool, read in the same turn: not packed, in the backpack, still
    // coming to hand, or nothing when it was in hand.
    private string Missing(int playerId, DisturbanceKind kind)
    {
        var tool = Gametest.Logic.Things.ToolAbilities.ToolOf(DisturbanceText.Answer(kind, cell.SiloNumbers));
        return DisturbanceText.Missing(cell.ToolWhereOf(playerId, tool), tool);
    }

    /// <summary>
    /// A member's pick-up, put-down or hand-over: the cell's booking goes into the outbox, to be sent this turn and
    /// again until answered; a refusal is answered at once with the member's backpack.
    /// </summary>
    private void Act(int playerId, ThingAction action, List<(int PlayerId, bool Reliable, IMessage Message)> toPlayers, uint turn)
    {
        if (action.Booking is { } booking)
        {
            if (bookings.Waiting >= BookingOutbox.MaxWaiting)
            {
                // The outbox is full: the action is refused now rather than held pending without a booking.
                log.WriteLine($"the booking outbox is full; {booking.Key} is refused");
                foreach (var (refusedId, message) in cell.Settle(booking.Key, BookOutcome.Invalid, turn))
                {
                    toPlayers.Add((refusedId, true, message));
                }

                return;
            }

            bookings.Add(booking, bookingClock.ElapsedMilliseconds);
        }
        else if (action == ThingAction.Ignored && hold.HandOverOf(playerId) is { } held)
        {
            // Released and waiting for its hand-over to go: it is no member here, and its crates go with the hand-over.
            toPlayers.Add((playerId, true, cell.BackpackWith(held.Carried, ThingRefusal.NotFree) with { Ore = held.Ore, CellsWh = held.CellsWh }));
        }
        else if (action.Refusal != ThingRefusal.None && cell.BackpackOf(playerId, action.Refusal) is { } refused)
        {
            toPlayers.Add((playerId, true, refused));
        }
    }

    /// <summary>
    /// A press at the outpost: its booking goes into the outbox, to be sent this turn and again until answered; what is told
    /// instead goes to the player at once.
    /// </summary>
    private void Deal(int playerId, (BookRequest? Booking, Told? Told) deal, List<(int PlayerId, bool Reliable, IMessage Message)> toPlayers)
    {
        if (deal.Booking is { } booking)
        {
            bookings.Add(booking, bookingClock.ElapsedMilliseconds);
        }
        else if (deal.Told is { } told)
        {
            toPlayers.Add((playerId, true, told));
        }
    }

    /// <summary>
    /// The bookings: in the first turn the preset's crates are placed (each cell server sends them, the first is booked,
    /// the rest are Duplicate), and a cell with the silo fills it (<see cref="ThingBookings.FillSilo"/>, likewise); with
    /// the ledger trial, this turn's trial bookings for the members; the lumps the lamps burned (<see cref="Cell.Lumps"/>),
    /// within the outbox's room; the ore the silo lost (<see cref="Cell.OreLosses"/>) and the ore taken from it
    /// (<see cref="Cell.OreTakes"/>); then what is due is sent, the unanswered ones again with their key. A failed
    /// send is not a failure: the booking is due again in a second. Every 10 s, once a lump has been settled, the
    /// burn is logged.
    /// </summary>
    private async Task BookAsync(uint turn, CancellationToken cancellation)
    {
        var now = bookingClock.ElapsedMilliseconds;
        if (!cratesPlaced)
        {
            cratesPlaced = true;
            await BookTheStartAsync(now).ConfigureAwait(false);
        }

        if (LedgerTrial)
        {
            AddTrialBookings(turn, now);
        }

        // What the lamps drew goes to the ledger as burned, in lumps, as long as the outbox has room.
        foreach (var lump in cell.Lumps(turn, server, fence, BookingOutbox.MaxWaiting - bookings.Waiting))
        {
            bookings.Add(lump, now);
        }

        // The ore the silo lost this turn, one booking at most per member; added whatever the room, as the outbox
        // drops what passes its maximum anyway.
        foreach (var loss in cell.OreLosses(turn))
        {
            bookings.Add(loss, now);
        }

        // What those who lie down leave when their time is up.
        foreach (var fall in cell.Falls(new BookedBy(server, fence), turn))
        {
            bookings.Add(fall, now);
        }

        // The ore the lifting hands took this turn, after the losses, one booking each.
        foreach (var take in cell.OreTakes(turn))
        {
            bookings.Add(take, now);
        }

        await SendBookingsAsync(now, cancellation).ConfigureAwait(false);

        if (cell.LumpsBooked + cell.LumpsRefused > 0 && now - burnLoggedAtMs >= 10_000)
        {
            burnLoggedAtMs = now;
            await log.WriteLineAsync(string.Create(
                CultureInfo.InvariantCulture,
                $"burn: booked {cell.LumpsBooked} lumps, {cell.BurnedWh} Wh, refused {cell.LumpsRefused}")).ConfigureAwait(false);
        }
    }

    // What the world starts with, booked once however many cell servers send it: the crates, the charges, the silo's ore and
    // what lies at the outpost.
    private async Task BookTheStartAsync(long now)
    {
        foreach (var (id, xCm, zCm, _) in preset.Crates)
        {
            bookings.Add(ThingBookings.Place(id, xCm, zCm), now);
        }

        if (preset.Crates.Count > 0)
        {
            await log.WriteLineAsync($"places {preset.Crates.Count.ToString(CultureInfo.InvariantCulture)} crates in the ledger").ConfigureAwait(false);
        }

        var charged = 0;
        var chargedWh = 0L;
        foreach (var (id, chargeWh) in preset.Charges)
        {
            if (chargeWh >= 1)
            {
                bookings.Add(ThingBookings.Charge(id, chargeWh), now);
                charged++;
                chargedWh += chargeWh;
            }
        }

        if (charged > 0)
        {
            await log.WriteLineAsync($"charges {charged.ToString(CultureInfo.InvariantCulture)} cells with {chargedWh.ToString(CultureInfo.InvariantCulture)} Wh in the ledger").ConfigureAwait(false);
        }

        // The silo is filled once: every cell server with the silo sends it, the first is booked, the rest are Duplicate.
        if (cell.Silo)
        {
            bookings.Add(ThingBookings.FillSilo(), now);
            await log.WriteLineAsync($"fills the silo with {Silo.Ore.ToString(CultureInfo.InvariantCulture)} ore in the ledger").ConfigureAwait(false);
        }

        if (cell.Outpost)
        {
            foreach (var booking in OutpostBookings.AtStart())
            {
                bookings.Add(booking, now);
            }

            await log.WriteLineAsync($"the buyer starts with {OutpostText.Cells(Gametest.Logic.Outposts.Buyer.TreasuryWh)} in the ledger, and {OutpostText.Cells(Gametest.Logic.Outposts.FoundryOrder.PayWh)} are set aside for the foundry's order").ConfigureAwait(false);
        }
    }

    /// <summary>Adds this turn's trial bookings for the members, catching up on the turns since the last.</summary>
    private void AddTrialBookings(uint turn, long now)
    {
        var last = lastBookedTurn ?? (turn > 0 ? turn - 1 : 0);
        int[] members = [.. cell.Steered.Select(m => m.PlayerId)];
        foreach (var t in TrialBookings.TurnsToBook(last, turn))
        {
            foreach (var booking in TrialBookings.At(t, server, fence, members))
            {
                bookings.Add(booking, now, booking.Reason == TrialBookings.HandOverReason);
            }
        }

        lastBookedTurn = Math.Max(last, turn);
    }

    private async Task SendBookingsAsync(long now, CancellationToken cancellation)
    {
        foreach (var booking in bookings.Due(now, MaxBookingSendsPerTurn))
        {
            try
            {
                // Stamped at each send with this server and its current number; the outbox keeps the request unstamped.
                var stamped = booking with { Server = server, Fence = fence };
                await nats.PublishAsync(Subjects.EconomyBook, Codec.EncodeInternal(stamped), replyTo: inbox.BookedSubject, cancellationToken: cancellation).ConfigureAwait(false);
            }
            catch (NatsException)
            {
                // Sent again when due.
            }
        }

        if (LedgerTrial && now - bookingsLoggedAtMs >= 10_000)
        {
            bookingsLoggedAtMs = now;
            await log.WriteLineAsync(string.Create(
                CultureInfo.InvariantCulture,
                $"ledger trial: booked {bookings.Booked}, duplicates {bookings.Duplicates}, refused {bookings.Refused}, waiting {bookings.Waiting}, dropped {bookings.Dropped}")).ConfigureAwait(false);
        }
    }

    /// <summary>
    /// Every <see cref="Cell.ThingsAskEveryTurns"/> turns, where the cell needs the ledger's word (<see cref="Cell.AsksThings"/>), asks the economy service where
    /// the things are and what each holds; the answer comes on a subject that names this turn, so the cell knows how old it is. A failed send is
    /// not a failure: the next ask comes in two seconds.
    /// </summary>
    private async Task AskThingsAsync(uint turn, CancellationToken cancellation)
    {
        if (!cell.AsksThings(turn))
        {
            return;
        }

        try
        {
            await nats.PublishAsync(Subjects.EconomyThings, Codec.EncodeInternal(new ThingsRequest(cell.AsksHoldings)), replyTo: inbox.ThingsSubject(turn), cancellationToken: cancellation).ConfigureAwait(false);
        }
        catch (NatsException)
        {
            // Asked again in two seconds.
        }
    }

    /// <summary>
    /// The silo across a live move of its place, after the turn's work is logged and booked. A server that lost the place
    /// this turn sends its silo once, alone in a save under its current number and against the partition it owned it in,
    /// then forgets it (<see cref="Cell.ForgetSilo"/>). A server that gained it from a live server asks for the silo's row
    /// by its thing id <see cref="Cell.SiloMoveWaitTurns"/> turns later, so the loser's send has landed, and sends no silo
    /// until the answer comes or <see cref="Cell.SaveWaitTurns"/> turns after the ask. A place lost and got back in the
    /// same turn changes nothing. A cell without the silo does none of it. A failed send is not a failure: the wait runs out.
    /// </summary>
    private async Task MoveSiloAsync(uint turn, CancellationToken cancellation)
    {
        var lost = siloLost;
        var gainedFrom = siloGainedFrom;
        siloLost = null;
        siloGainedFrom = null;
        if (!cell.Silo)
        {
            return;
        }

        var owns = Saves.OwnsSilo(partition, server);
        if (lost is { } loss && !owns)
        {
            var awaiting = siloMoveAwaitedUntil is not null || siloWanted.Any;
            siloWanted.Forget(Silo.ThingId);
            siloMoveFrom = 0;
            siloMoveAskAt = null;
            siloMoveAwaitedUntil = null;
            siloMoveAskedTurn = null;

            // Not while a takeover's load or a move's answer is still awaited: the send could overwrite what that load would give.
            if (Saves.SiloFor(cell, loss.Before, server, turn, changedThisTurn: true, loadPending: loadsPending.Count > 0 || awaiting) is { } last)
            {
                try
                {
                    var request = Saves.Request(server, fence, turn, [], partition, last);
                    await nats.PublishAsync(Subjects.SavingSave, Codec.EncodeInternal(request), replyTo: inbox.SavedSubject, cancellationToken: cancellation).ConfigureAwait(false);
                    savesSent++;
                }
                catch (NatsException)
                {
                    // The row keeps the last save sent before.
                }
            }

            cell.ForgetSilo();
            await log.WriteLineAsync(JobText.SiloForgottenLine(loss.To)).ConfigureAwait(false);
        }
        else if (lost is null && gainedFrom is { } from && owns)
        {
            siloMoveFrom = from;
            siloMoveAskAt = turn + Cell.SiloMoveWaitTurns;
            siloMoveAwaitedUntil = turn + Cell.SiloMoveWaitTurns + Cell.SaveWaitTurns;
            siloMoveAskedTurn = null;
        }

        if (siloMoveAskAt is { } askAt && turn >= askAt)
        {
            siloMoveAskAt = null;
            siloMoveAwaitedUntil = turn + Cell.SaveWaitTurns;
            siloMoveAskedTurn = turn;
            await log.WriteLineAsync(JobText.SiloAskedLine(siloMoveFrom)).ConfigureAwait(false);
            try
            {
                await nats.PublishAsync(Subjects.SavingLoadThing, Codec.EncodeInternal(new LoadThingRequest(Silo.ThingId)), replyTo: inbox.LoadedThingSubject(turn), cancellationToken: cancellation).ConfigureAwait(false);
            }
            catch (NatsException)
            {
                // The wait runs out.
            }
        }

        if (siloMoveAwaitedUntil is { } until && turn > until)
        {
            siloMoveAwaitedUntil = null;
            if (KeepsWorld)
            {
                // The silo is from an evening before too, so it is not begun anew here: it is asked for until it comes.
                siloMoveAskedTurn = null;
                siloWanted.Want(Silo.ThingId);
            }
        }
    }

    /// <summary>
    /// The saving service's answers that came since the last turn are counted; then, on a save turn
    /// (<see cref="Cell.SavesAt"/>) every member, and otherwise the players adopted this turn and those that are to go, are sent to the saving
    /// service, but only while the world module has answered a report within <see cref="SaveFreshFor"/>. A failed send
    /// is not a failure: the next save comes. Every 10 s, once a save was answered, the saving is logged.
    /// </summary>
    private async Task SaveAsync(uint turn, List<(int PlayerId, bool Reliable, IMessage Message)> toPlayers, CancellationToken cancellation)
    {
        while (inbox.TryReadSaveReply(out var data))
        {
            // A reply that is not a save reply, such as the service's error reply, counts for nothing.
            if (Codec.TryDecodeInternal<SaveReply>(data) is { } reply && reply.IsValid())
            {
                if (reply.Fenced)
                {
                    // The saving holds a newer number for this server: it was replaced, sends no save, and stops.
                    await log.WriteLineAsync(FenceBook.StopLine(server, fence, "saving", null)).ConfigureAwait(false);
                    Stop();
                    return;
                }

                lastSaves.Answered(reply.Turn);
                owedSaves.Remove(reply.Turn);
                savesAnswered++;
                playersSaved += reply.Saved;
                playersKept += reply.Kept;
            }
        }

        await LetGoAsync(turn, toPlayers, cancellation).ConfigureAwait(false);
        var adopted = adoptedThisTurn.ToList();
        adoptedThisTurn.Clear();
        var fresh = DateTimeOffset.UtcNow - verdictAt <= SaveFreshFor;
        var players = PlayersToKeep(Cell.SavesAt(turn)
            ? cell.Saves()
            : [.. adopted.Distinct().Select(cell.SaveOf).OfType<HandOver>()], turn);
        var changedThisTurn = cell.Finished.Count > 0 || cell.Taken.Count > 0 || cell.OreFetched;
        foreach (var expired in loadsPending.Where(p => turn > p.Value).Select(p => p.Key).ToList())
        {
            loadsPending.Remove(expired);
        }

        var siloSave = Saves.SiloFor(cell, partition, server, turn, changedThisTurn, loadsPending.Count > 0 || siloMoveAwaitedUntil is not null || siloWanted.Any);
        if (fresh && (players.Count > 0 || siloSave is not null))
        {
            try
            {
                var request = Saves.Request(server, fence, turn, players, partition, siloSave);
                await nats.PublishAsync(Subjects.SavingSave, Codec.EncodeInternal(request), replyTo: inbox.SavedSubject, cancellationToken: cancellation).ConfigureAwait(false);
                savesSent++;
                lastSaves.Sent(turn, players.Select(p => p.PlayerId));
            }
            catch (NatsException)
            {
                // The next save comes.
            }
        }

        if (fresh)
        {
            await SendOwedSavesAsync(turn, cancellation).ConfigureAwait(false);
        }

        var now = bookingClock.ElapsedMilliseconds;
        if (savesAnswered > 0 && now - saveLoggedAtMs >= 10_000)
        {
            saveLoggedAtMs = now;
            await log.WriteLineAsync(string.Create(
                CultureInfo.InvariantCulture,
                $"saving: sent {savesSent} saves, {savesAnswered} answered; {playersSaved} players saved, {playersKept} kept as older")).ConfigureAwait(false);
        }
    }

    /// <summary>
    /// The tick, and each member's full state of it through the member's <see cref="Outbox"/>, with one
    /// <see cref="Neighbourhood"/> built every <see cref="Outbox.RecomputeEveryTurns"/> turns from every member's state and
    /// every other in their full states (each outbox recomputes on its own staggered turn, and checks an other newer than
    /// the grid by distance): the changed rarely-values
    /// and effects and the others gone (reliable), then the positions in packets of at most
    /// <see cref="Outbox.MaxPacketBytes"/> (unreliable), in that order. A player no longer in the tick loses its outbox,
    /// so it is sent everything afresh if it comes back.
    /// </summary>
    private void SendWorld(uint turn, List<(int PlayerId, bool Reliable, IMessage Message)> toPlayers)
    {
        var states = cell.Members.ToDictionary(m => m.PlayerId, m => m.State);
        cell.SetDay(Clock, DateTimeOffset.UtcNow.ToUnixTimeMilliseconds());
        var ticks = cell.Tick(turn);
        TellOfTrial(toPlayers);
        foreach (var (playerId, call) in cell.CallsToTell())
        {
            toPlayers.Add((playerId, true, call));
        }

        if (grid is null || turn % Outbox.RecomputeEveryTurns == 0)
        {
            grid = new Neighbourhood(
                ticks.SelectMany(t => t.Message.Others.Select(o => (o.PlayerId, o.State)))
                    .Concat(states.Select(s => (s.Key, s.Value))));
        }

        foreach (var (playerId, traces) in cell.TracesToSend(turn))
        {
            toPlayers.Add((playerId, false, traces));
        }

        foreach (var (playerId, coarse) in cell.CoarseToSend(turn))
        {
            toPlayers.Add((playerId, false, coarse));
        }

        foreach (var (playerId, heard) in cell.HeardToSend(turn))
        {
            toPlayers.Add((playerId, true, heard));
        }

        // What is told of shots counts under the turn's ceiling, so that the positions give way for it.
        var shotBytes = new Dictionary<int, int>();
        foreach (var (playerId, shots) in cell.ShotsToTell())
        {
            toPlayers.Add((playerId, true, shots));
            shotBytes[playerId] = Codec.Encode(shots).Length;
        }

        foreach (var (playerId, things) in cell.ThingsToSend(turn))
        {
            toPlayers.Add((playerId, false, things));
        }

        var ticked = new HashSet<int>();
        foreach (var (playerId, full) in ticks)
        {
            ticked.Add(playerId);
            if (!outboxes.TryGetValue(playerId, out var outbox))
            {
                outbox = new Outbox(playerId);
                outboxes[playerId] = outbox;
            }

            foreach (var (reliable, message) in outbox.Next(full, states.GetValueOrDefault(playerId), grid, shotBytes.GetValueOrDefault(playerId)))
            {
                toPlayers.Add((playerId, reliable, message));
            }
        }

        foreach (var gone in outboxes.Keys.Where(id => !ticked.Contains(id)).ToList())
        {
            outboxes.Remove(gone);
        }
    }

    /// <summary>
    /// Counts a turn that took <paramref name="took"/>, with the players this server owns after it, so a player handed
    /// over is counted only by its owner in each turn; then reads the garbage collector's pauses since the last turn.
    /// </summary>
    private void CountTurn(TimeSpan took)
    {
        int[] present = [.. cell.Steered.Select(m => m.PlayerId)];
        load.Turn(took, present);
        GcRead[] kinds = [.. GcKinds.Select(ReadGc)];
        gcPauses.Read(load, kinds, GC.GetTotalPauseDuration());
    }

    private static GcRead ReadGc(GCKind kind)
    {
        var info = GC.GetGCMemoryInfo(kind);
        return new GcRead(info.Index, info.PauseDurations.ToArray());
    }

    /// <summary>
    /// When the window is full, takes it and adds its <see cref="ServerFigures"/>, reliably, for every player this
    /// server owns now. A window with no player sends nothing. This send is itself counted in the next window.
    /// </summary>
    private void AddFiguresAtWindowEnd(List<(int PlayerId, bool Reliable, IMessage Message)> toPlayers)
    {
        if (load.TurnsInWindow < LoadFigures.WindowTurns)
        {
            return;
        }

        gcPauses.EndWindow(load);
        if (load.TakeWindow() is not { } figures)
        {
            return;
        }

        foreach (var (playerId, _) in cell.Steered)
        {
            toPlayers.Add((playerId, true, figures));
        }
    }

    /// <summary>
    /// Reports the players this server owns, and those it is handing over (<see cref="TransitNow"/>), under its fencing
    /// number, when they or the number changed since the last report, when a held hand-over wants one (<see cref="HandOverHold.WantsReport"/>), and every second besides. A
    /// released player is not a member, so it is not owned. The verdict comes back on this instance's verdict subject.
    /// With a hand-over held, it is awaited for <see cref="ReportWait"/> in all, and after a Stale the players are
    /// reported once more under the new number; a verdict that comes later is read at the start of a later turn.
    /// Adds the hand-overs an accepted report released to <paramref name="released"/>.
    /// </summary>
    private async Task ReportAsync(List<ReleasedHandOver> released, CancellationToken cancellation)
    {
        var now = DateTimeOffset.UtcNow;
        int[] players = [.. cell.Steered.Select(m => m.PlayerId).Order()];
        if (reportedPlayers is not null
            && players.SequenceEqual(reportedPlayers)
            && TransitNow(players, released).SequenceEqual(reportedTransit)
            && fence == reportedFence
            && now - reportedAt < ReportEvery
            && !hold.WantsReport(reportNumber, answeredNumber))
        {
            return;
        }

        if (now - verdictAt > ReportEvery + ReportEvery && !silentSaid)
        {
            await log.WriteLineAsync("the world module does not answer the report").ConfigureAwait(false);
            silentSaid = true;
        }

        var waited = Stopwatch.StartNew();
        if (!await PublishReportAsync(players, released, cancellation).ConfigureAwait(false))
        {
            return;
        }

        var awaited = reportNumber;
        var reportedAgain = false;
        while (!hold.IsEmpty && !replaced)
        {
            var left = ReportWait - waited.Elapsed;
            if (left <= TimeSpan.Zero)
            {
                break;
            }

            if (!inbox.TryReadVerdict(out var data))
            {
                if (!await WaitForVerdictAsync(left, cancellation).ConfigureAwait(false))
                {
                    break;
                }

                continue;
            }

            // A verdict on an earlier report is taken the same way, and the wait goes on for this one.
            if (TakeReply(data, released) is not { } reply || reply.Number < awaited)
            {
                continue;
            }

            if (reply.Verdict != Verdict.Stale || reportedAgain)
            {
                break;
            }

            reportedAgain = true;
            if (!await PublishReportAsync(players, released, cancellation).ConfigureAwait(false))
            {
                break;
            }

            awaited = reportNumber;
        }
    }

    /// <summary>
    /// Publishes the next numbered report of these players and the players in transit (<see cref="TransitNow"/>) under
    /// the current number and map, with this instance's verdict subject to answer on. Returns false when NATS refused
    /// it, for example while it reconnects: what is held stays held, and the turn goes on.
    /// </summary>
    private async Task<bool> PublishReportAsync(int[] players, List<ReleasedHandOver> released, CancellationToken cancellation)
    {
        reportNumber++;
        var loads = partition.LoadsOf(server, cell.Steered.Select(m => (m.State.XCm, m.State.ZCm)));
        InTransit[] transit = [.. TransitNow(players, released)];
        var report = Codec.EncodeInternal(new OwnedReport(server, fence, players, [.. loads], reportNumber, transit, cell.SomeoneIsOut));
        try
        {
            await nats.PublishAsync(Subjects.WorldOwned, report, replyTo: inbox.VerdictSubject, cancellationToken: cancellation).ConfigureAwait(false);
        }
        catch (NatsException e)
        {
            if (!reportFailedSaid)
            {
                await log.WriteLineAsync($"the report could not be sent: {e.Message}").ConfigureAwait(false);
                reportFailedSaid = true;
            }

            return false;
        }

        reportFailedSaid = false;
        reportedPlayers = players;
        reportedTransit = transit;
        transitSent[reportNumber] = transit;
        while (transitSent.Count > ReportsRemembered)
        {
            transitSent.Remove(transitSent.First().Key);
        }

        reportedFence = fence;
        reportedAt = DateTimeOffset.UtcNow;
        return true;
    }

    /// <summary>
    /// The players this server is handing over, each with its target: those held, those released this turn but not yet
    /// sent, and those kept after sending, none of them a member. The giver claims them until their targets do.
    /// </summary>
    private IReadOnlyList<InTransit> TransitNow(int[] players, List<ReleasedHandOver> released) =>
        TransitList.Of([.. hold.Targets], [.. released.Select(r => new InTransit(r.HandOver.PlayerId, r.Target))], kept.InTransit(), players);

    /// <summary>Waits at most <paramref name="left"/> for a verdict to arrive; false when none did.</summary>
    private async Task<bool> WaitForVerdictAsync(TimeSpan left, CancellationToken cancellation)
    {
        using var timeout = CancellationTokenSource.CreateLinkedTokenSource(cancellation);
        timeout.CancelAfter(left);
        try
        {
            return await inbox.WaitForVerdictAsync(timeout.Token).ConfigureAwait(false);
        }
        catch (OperationCanceledException) when (!cancellation.IsCancellationRequested)
        {
            return false;
        }
    }

    /// <summary>Reads every verdict waiting, and adds what they release to <paramref name="released"/>.</summary>
    private void TakeWaitingVerdicts(List<ReleasedHandOver> released)
    {
        while (!replaced && inbox.TryReadVerdict(out var data))
        {
            TakeReply(data, released);
        }
    }

    /// <summary>
    /// Takes one verdict through <see cref="TakeVerdict"/>, and forgets the kept hand-overs of the players it says
    /// their targets have taken, where the target is still the one its report listed; null when it is not valid.
    /// </summary>
    private OwnedReply? TakeReply(byte[] data, List<ReleasedHandOver> released)
    {
        verdictAt = DateTimeOffset.UtcNow;
        silentSaid = false;
        if (Codec.TryDecodeInternal<OwnedReply>(data) is not { } reply)
        {
            log.WriteLine("refused a verdict that is not valid, such as one with a map with overlapping leaves");
            return null;
        }

        answeredNumber = Math.Max(answeredNumber, reply.Number);

        // A player its target has claimed is no longer this server's to send again, unless it was sent again since that
        // report, to a new target. A reply to a report no longer remembered, or older than one answered, forgets nothing.
        if (transitSent.TryGetValue(reply.Number, out var listed))
        {
            kept.ForgetTaken(reply.Taken, listed);
        }

        foreach (var number in transitSent.Keys.Where(n => n <= reply.Number).ToList())
        {
            transitSent.Remove(number);
        }

        released.AddRange(TakeVerdict(reply));
        TakeWorldNews(reply);
        return reply;
    }

    // What the world module tells beside its verdict: the clock, let go when the first left town, and who is in the world, by
    // which an order whose taker is gone is hung up again by the server that has the board.
    private void TakeWorldNews(OwnedReply reply)
    {
        if (reply.Clock is { } clock && clock != Clock)
        {
            Clock = clock;
            log.WriteLine(string.Create(CultureInfo.InvariantCulture, $"the world's clock goes from {clock.StartAtMs} ms: origin {clock.OriginUnixMs}"));
        }

        var board = Outpost.Of(OutpostPlace.Board);
        if (reply is { Verdict: Verdict.Accepted, Here: { } here } && partition.OwnerOf(board.XCm, board.ZCm) == server
            && cell.OrderToHangUpAgain(here, new BookedBy(server, fence), cell.Turn) is { } booking)
        {
            bookings.Add(booking, bookingClock.ElapsedMilliseconds);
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
            case IncomingKind.Joined:
                if (TryDecodeEnvelope(item.Data) is { Payload: { } payload } joined && Codec.TryDecodeInternal<JoinReply>(payload) is { } reply)
                {
                    Join(joined.PlayerId, reply, joined.Window, turn, toPlayers);
                }

                break;
            case IncomingKind.Left:
                if (TryDecodeEnvelope(item.Data) is { } left)
                {
                    Left(left, turn, toPlayers, toServers);
                }

                break;
            case IncomingKind.Back:
                if (TryDecodeEnvelope(item.Data) is { PlayerId: > 0 } back)
                {
                    Back(back, turn, toPlayers, toServers);
                }

                break;
            case IncomingKind.State:
                // Everything a client sends comes on this subject: its states, and Mark, ClearMark, Fire, PressAbility, PickUp, PutDown, GiveThing, PlaceThing, UseAbility, DoSafely, SellOre, TakeOrder, DeliverOre, MoveLocker, AtBank, CallForHelp, EmptyBackpack, BesidePress, ThrowAway and LogOutAsk.
                if (TryDecodeEnvelope(item.Data) is { } envelope && TryDecodeFromClient(envelope.Payload) is { } fromClient)
                {
                    // The route still leads here: a hand-over kept for the player is not yet known to be adopted.
                    kept.Heard(envelope.PlayerId, turn);

                    // Counted where it is handled: a state sent on to the new owner is counted there, not here too.
                    if (!forwards.ContainsKey(envelope.PlayerId))
                    {
                        load.Received(envelope.PlayerId, envelope.Payload.Length);
                    }

                    // Sent after the hand-over, so the new owner gets it after it has adopted the player. The bridge
                    // here moves with it, so this side's watchers see no hold until the new owner's shadow comes.
                    if (forwards.TryGetValue(envelope.PlayerId, out var forward))
                    {
                        // A state is checked against the bridge's last good state first: a refused one is not taken,
                        // not forwarded, and the client, still connected here, is put back. One that is no walk of one who can
                        // only walk is forwarded, and judged there alone (Cell.UpdateBridge).
                        if (fromClient is PlayerState forwarded
                            && cell.UpdateBridge(envelope.PlayerId, forwarded, out var bridgeRefusal) == UpdateResult.Refused)
                        {
                            AnnounceRefusal(envelope.PlayerId, bridgeRefusal, toPlayers);
                        }
                        else
                        {
                            toServers.Add((Subjects.Cell(forward.Server, "state"), item.Data, null));
                        }
                    }
                    else if (fromClient is Mark mark)
                    {
                        if (cell.Mark(envelope.PlayerId, turn, mark.PlayerId) is { } target)
                        {
                            log.WriteLine($"{envelope.PlayerId} marked {target}");
                        }
                    }
                    else if (fromClient is ClearMark)
                    {
                        if (cell.ClearMark(envelope.PlayerId))
                        {
                            log.WriteLine($"{envelope.PlayerId} cleared its mark");
                        }
                    }
                    else if (fromClient is PickUp pickUp)
                    {
                        Act(envelope.PlayerId, cell.TryPickUp(envelope.PlayerId, pickUp.ThingId, turn), toPlayers, turn);
                    }
                    else if (fromClient is PutDown putDown)
                    {
                        // Nobody but the bots puts things on the ground.
                        Act(envelope.PlayerId, preset.HandToHand ? cell.TryPutDown(envelope.PlayerId, putDown.ThingId, turn) : ThingAction.Refused(ThingRefusal.NotFree), toPlayers, turn);
                    }
                    else if (fromClient is GiveThing give)
                    {
                        Act(envelope.PlayerId, cell.TryGive(envelope.PlayerId, give.ThingId, give.ToPlayer, turn), toPlayers, turn);
                    }
                    else if (fromClient is PlaceThing placeThing)
                    {
                        // A move that starts is told with None; a refusal with its reason; a player not a member here, nothing.
                        if (cell.TryPlace(envelope.PlayerId, placeThing.ThingId, placeThing.Place, turn) is { } placed
                            && cell.BackpackOf(envelope.PlayerId, placed) is { } backpack)
                        {
                            toPlayers.Add((envelope.PlayerId, true, backpack));
                        }
                    }
                    else if (fromClient is UseAbility use)
                    {
                        // A heard press is told with the ability's answer, and may answer a counting disturbance; a
                        // refusal with its reason, as a backpack; a player not a member here, nothing.
                        if (cell.TryUseAbility(envelope.PlayerId, use.ThingId, use.Slot) is { } press)
                        {
                            if (press.Refusal == ThingRefusal.None)
                            {
                                log.WriteLine(string.Create(
                                    CultureInfo.InvariantCulture,
                                    $"ability: player {envelope.PlayerId} used {AbilityText.Name(press.Ability)} of the {CrateLook.Name(press.Tool)}"));
                                if (press.Answered)
                                {
                                    log.WriteLine(string.Create(
                                        CultureInfo.InvariantCulture,
                                        $"disturbance: player {envelope.PlayerId} answered {DisturbanceText.Name(press.Counting)} with {AbilityText.Name(press.Ability)}"));
                                }
                                else if (press.Counting != DisturbanceKind.None)
                                {
                                    log.WriteLine(string.Create(
                                        CultureInfo.InvariantCulture,
                                        $"disturbance: player {envelope.PlayerId}'s {AbilityText.Name(press.Ability)} does not answer {DisturbanceText.Name(press.Counting)}"));
                                }

                                toPlayers.Add((envelope.PlayerId, true, new AbilityUsed(use.ThingId, use.Slot)));
                            }
                            else
                            {
                                log.WriteLine(string.Create(
                                    CultureInfo.InvariantCulture,
                                    $"ability: player {envelope.PlayerId} pressed {use.Slot}, refused: {BackpackText.Refusal((byte)press.Refusal)}"));
                                if (cell.BackpackOf(envelope.PlayerId, press.Refusal) is { } refused)
                                {
                                    toPlayers.Add((envelope.PlayerId, true, refused));
                                }
                            }
                        }
                    }
                    else if (TakeAtOutpost(envelope.PlayerId, fromClient, turn, toPlayers))
                    {
                        // A press at one of the outpost's places, or one that did nothing there.
                    }
                    else if (fromClient is DoSafely ask)
                    {
                        // Only noted: the next counting Work decides it, and the next JobNow answers.
                        cell.AskSafely(envelope.PlayerId, ask.On);
                    }
                    else if (fromClient is Fire)
                    {
                        if (cell.BarredFromShooting(envelope.PlayerId))
                        {
                            TellBarred(envelope.PlayerId, turn, toPlayers);
                        }
                        else if (cell.Fire(envelope.PlayerId) is { } shot)
                        {
                            LogShot(shot, "shot");
                        }
                    }
                    else if (fromClient is PressAbility press)
                    {
                        // Judged with all that is pressed in the turn (RunFight); a world without a fight ignores it.
                        cell.Press(envelope.PlayerId, press.Ability, press.Number, turn);
                    }
                    else if (fromClient is LogOutAsk logOut)
                    {
                        // The cell counts from here, and says so when that is new (Cell.LeavingToTell).
                        cell.AskLogOut(envelope.PlayerId, logOut.On);
                    }
                    else if (fromClient is PlayerState state)
                    {
                        var result = cell.Update(envelope.PlayerId, state, out var refusal);
                        if (result == UpdateResult.Refused)
                        {
                            AnnounceRefusal(envelope.PlayerId, refusal, toPlayers);
                        }
                        else if (result == UpdateResult.TakenUp)
                        {
                            TookUp(envelope.PlayerId, turn);
                            if (cell.WatchBeforeTo(envelope.PlayerId) is { } before)
                            {
                                toPlayers.Add((envelope.PlayerId, true, before));
                            }

                            AddTestInfo(envelope.PlayerId, toPlayers);
                            AddJob(envelope.PlayerId, toPlayers);
                        }
                        else if (result == UpdateResult.Ignored)
                        {
                            // A player whose hand-over is held is still routed here; its bridge follows it, as it
                            // does while its states are forwarded, and a refused state is put back the same way.
                            if (cell.UpdateBridge(envelope.PlayerId, state, out var heldRefusal) == UpdateResult.Refused)
                            {
                                AnnounceRefusal(envelope.PlayerId, heldRefusal, toPlayers);
                            }
                        }
                    }
                }

                break;
            case IncomingKind.HandOver:
                if (Codec.TryDecodeInternal<HandOver>(item.Data) is { } handOver
                    && (item.FromServer is not { } sender || IsCurrent(IncomingKind.HandOver, sender, handOver.Fence)))
                {
                    Adopt(handOver, item.FromServer, item.Again, toPlayers, toServers);
                }

                break;
            case IncomingKind.Shadows:
                if (Codec.TryDecodeInternal<ShadowCopies>(item.Data) is { } copies
                    && copies.FromServer != server
                    && IsCurrent(IncomingKind.Shadows, copies.FromServer, copies.Fence))
                {
                    cell.HearFrom(copies.FromServer, copies.Loud, turn);
                    cell.TakeShots(copies.Shots, turn);
                    foreach (var shot in cell.SetShadows(copies.FromServer, copies.Players, turn))
                    {
                        LogShot(shot, $"on cell server {copies.FromServer.ToString(CultureInfo.InvariantCulture)} shot");
                    }
                }

                break;
            case IncomingKind.Taken:
                if (TryDecodeEnvelope(item.Data) is { PlayerId: > 0 } taken)
                {
                    TakenOver(taken, turn, toPlayers, toServers);
                }

                break;
            case IncomingKind.PartitionChanged:
                if (Codec.TryDecodeInternal<PartitionChanged>(item.Data) is { } changed)
                {
                    var before = partition;
                    if (Take(changed.Map, changed.Map.Servers.FirstOrDefault(s => s.Server == server)?.Current, changed.Moves))
                    {
                        WantTakenOverSilo(before, changed.Moves);
                        AskForSaves(changed.Moves, turn);
                        HandOverAgain(changed.Moves, turn, toPlayers, toServers);
                    }
                }
                else
                {
                    log.WriteLine("refused a partition change that is not valid, such as a map with overlapping leaves");
                }

                break;
        }
    }

    // A press at the outpost: the counter, the board, the locker or the bank; or at a backpack, or at the open silo; or a
    // throw, which is made anywhere. False for any other message.
    private bool TakeAtOutpost(int playerId, IMessage fromClient, uint turn, List<(int PlayerId, bool Reliable, IMessage Message)> toPlayers)
    {
        var by = new BookedBy(server, fence);
        switch (fromClient)
        {
            case SellOre:
                Deal(playerId, cell.TrySell(playerId, by, turn), toPlayers);
                return true;
            case TakeOrder:
                Deal(playerId, cell.TryTakeOrder(playerId, by, turn), toPlayers);
                return true;
            case DeliverOre deliver:
                Deal(playerId, cell.TryDeliver(playerId, by, turn, deliver.Taker), toPlayers);
                return true;
            case MoveLocker locker:
                Act(playerId, cell.TryMoveLocker(playerId, locker.ThingId, locker.Out, turn), toPlayers, turn);
                return true;
            case AtBank bank:
                Act(playerId, cell.TryBank(playerId, bank.Ask, turn), toPlayers, turn);
                return true;
            case CallForHelp:
                if (cell.CallForHelp(playerId))
                {
                    log.WriteLine($"distress: player {playerId} calls for help");
                }

                return true;
            case EmptyBackpack { Backpack: Silo.ThingId }:
                Empty(playerId, cell.TryFetchOre(playerId, by, turn), toPlayers);
                return true;
            case EmptyBackpack empty:
                Empty(playerId, cell.TryEmpty(playerId, empty.Backpack, by, turn), toPlayers);
                return true;
            case BesidePress { Thing: 0, Do: (byte)BesideDo.Out or (byte)BesideDo.In } ore:
                Empty(playerId, cell.TryBesideOre(playerId, ore, by, turn), toPlayers);
                return true;
            case BesidePress beside:
                Act(playerId, cell.TryBeside(playerId, beside, by, turn), toPlayers, turn);
                return true;
            case ThrowAway { Thing: 0 } ore:
                Empty(playerId, cell.TryThrowOreAway(playerId, ore.Ore, by, turn), toPlayers);
                return true;
            case ThrowAway away:
                Act(playerId, cell.TryThrowAway(playerId, away.Thing, by, turn), toPlayers, turn);
                return true;
            default:
                return false;
        }
    }

    // A refused step: the put-back, if one is due, and the log line, if one is.
    private void AnnounceRefusal(int playerId, StepRefusal? refusal, List<(int PlayerId, bool Reliable, IMessage Message)> toPlayers)
    {
        if (refusal is null)
        {
            return;
        }

        if (refusal.PutBack is { } putBack)
        {
            toPlayers.Add((playerId, true, putBack));
        }

        if (refusal.LogCount is { } count)
        {
            log.WriteLine($"step refused: player {playerId}, {Reason(refusal.Verdict)}, {count.ToString(CultureInfo.InvariantCulture)} in the last 10 s");
        }
    }

    private static string Reason(StepVerdict verdict) => verdict switch
    {
        StepVerdict.TooFast => "too fast",
        StepVerdict.Impassable => "impassable ground",
        StepVerdict.Blocked => "blocked",
        StepVerdict.Stale => "stale",
        StepVerdict.Taken => throw new ArgumentOutOfRangeException(nameof(verdict), verdict, "A taken step is not a refusal."),
        _ => throw new ArgumentOutOfRangeException(nameof(verdict), verdict, "Unknown verdict."),
    };

    // A shot fired here, or taken from a shooter's copy: the damage, and the target's suit and body when it is ours. A
    // shot at a shadow goes to the target's cell server only when it does damage; a hit of 0 is sent nowhere.
    private void LogShot(Shot shot, string what)
    {
        var landed = shot.Condition is { } condition
            ? $"suit {condition.Suit.ToString(CultureInfo.InvariantCulture)}, {condition.Body.ToString().ToLowerInvariant()}"
            : shot.Damage > 0 ? "sent to the target's cell server" : "a hit of 0, nothing sent";
        log.WriteLine($"{shot.Shooter} {what} {shot.Target}: damage {shot.Damage.ToString(CultureInfo.InvariantCulture)}, {landed}");
    }

    private void Join(int playerId, JoinReply reply, int window, uint turn, List<(int PlayerId, bool Reliable, IMessage Message)> toPlayers)
    {
        Welcome welcome;
        try
        {
            cell.SetDay(Clock, DateTimeOffset.UtcNow.ToUnixTimeMilliseconds());
            welcome = cell.Join(playerId, reply.Place, serverCommit, reply.PlaceNumber, (HelmetKind)reply.Helmet, new Condition(reply.Suit, (BodyState)reply.Body), reply.CalledAt, unheard: true, returns: reply.Returns, turn: turn, bodyTenths: reply.BodyTenths);
        }
        catch (InvalidOperationException)
        {
            // Its body stands here, and the gateway did not know, as when that has begun again: the window has that body.
            if (!cell.LogOut || !TakeBack(playerId, window, toPlayers))
            {
                log.WriteLine($"client {playerId} joined twice; the second join is ignored");
            }

            return;
        }

        forwards.Remove(playerId);
        kept.Forget(playerId);
        backs.Forget(playerId);
        backs.Comes(playerId);
        gone.Remove(playerId);
        windows[playerId] = window;
        log.WriteLine($"client joined {playerId}");
        if (KeepsWorld || reply.Returns)
        {
            WantWorn(playerId, turn);
        }

        toPlayers.Add((playerId, true, welcome));
        if (preset.Clothes.Count > 0)
        {
            toPlayers.Add((playerId, true, new Clothes([.. preset.Clothes])));
        }

        AddTestInfo(playerId, toPlayers);
        AddBackpack(playerId, toPlayers);
        if (cell.Outpost)
        {
            foreach (var booking in OutpostBookings.StockLocker(playerId))
            {
                bookings.Add(booking, bookingClock.ElapsedMilliseconds);
            }
        }

        if (cell.HasDistress && Backpacks.HasOne(playerId))
        {
            bookings.Add(BackpackBookings.First(playerId), bookingClock.ElapsedMilliseconds);
        }

        if (preset.StartOre > 0)
        {
            bookings.Add(OutpostBookings.StartOre(playerId, preset.StartOre), bookingClock.ElapsedMilliseconds);
        }
    }

    private void Adopt(
        HandOver handOver,
        int? fromServer,
        bool again,
        List<(int PlayerId, bool Reliable, IMessage Message)> toPlayers,
        List<(string Subject, byte[] Data, NatsHeaders? Headers)> toServers)
    {
        try
        {
            cell.Adopt(handOver, again);
            backs.Comes(handOver.PlayerId);
            forwards.Remove(handOver.PlayerId);
            kept.Forget(handOver.PlayerId);
            adoptedThisTurn.Add(handOver.PlayerId);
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
        AddBackpack(handOver.PlayerId, toPlayers);
        AddJob(handOver.PlayerId, toPlayers);
    }

    // The silo's job as this cell holds it, for a member welcomed, adopted or taken up here, so the client stops showing
    // the old cell's work.
    private void AddJob(int playerId, List<(int PlayerId, bool Reliable, IMessage Message)> toPlayers)
    {
        if (cell.Silo && cell.JobOf(playerId) is { } job)
        {
            toPlayers.Add((playerId, true, job));
        }
    }

    // What a member carries, empty too, after its welcome or its hand-over to this server.
    private void AddBackpack(int playerId, List<(int PlayerId, bool Reliable, IMessage Message)> toPlayers)
    {
        if (cell.BackpackOf(playerId) is { } backpack)
        {
            toPlayers.Add((playerId, true, backpack));
        }
    }

    /// <summary>
    /// Releases each player now owned by a neighbour, with the inertia band, and holds its hand-over until the world
    /// module accepts this turn's coming report, the first without the player. A neighbour that has gone silent gets
    /// no player (<see cref="Cell.Leavers"/>); each player kept back is said once per silent spell.
    /// </summary>
    private void HandOverLeavers(uint turn)
    {
        var kept = cell.KeptBack(partition, server, turn);
        keptSaid.IntersectWith(kept);
        foreach (var (playerId, owner) in kept)
        {
            if (keptSaid.Add((playerId, owner)))
            {
                log.WriteLine($"keeps player {playerId}: cell server {owner} is silent");
            }
        }

        var leavers = cell.Leavers(partition, server, turn);
        cell.KeepWaitsOf(leavers.Select(l => l.PlayerId));
        foreach (var (playerId, owner) in leavers)
        {
            // A booking of its things on its way: it waits, so the hand-over carries what the ledger booked.
            if (cell.WaitsForThings(playerId, turn))
            {
                continue;
            }

            if (cell.Release(playerId) is not { } handOver)
            {
                continue;
            }

            hold.Hold(owner, handOver, reportNumber + 1, turn);
        }
    }

    /// <summary>
    /// Sends released hand-overs under the current fencing number, with the latest state the player's bridge had
    /// while it was held, and from now on sends the player's states that
    /// still arrive here on to the new owner, until the gateway has switched the route. The lock of one that was held too long
    /// begins anew there, as when it goes again (<see cref="HandOverAgain"/>).
    /// </summary>
    private void SendHandOvers(
        IReadOnlyList<ReleasedHandOver> released,
        uint turn,
        List<(string Subject, byte[] Data, NatsHeaders? Headers)> toServers)
    {
        foreach (var one in released)
        {
            var (target, handOver, _) = one;
            var headers = new NatsHeaders { [FromServerHeader] = server.ToString(CultureInfo.InvariantCulture) };
            if (one.IsHeldLongerThan(turn, HeldTooLongTurns))
            {
                headers[AgainHeader] = "1";
            }

            var latest = cell.Latest(handOver) with { Fence = fence };
            toServers.Add((Subjects.Cell(target, "handover"), Codec.EncodeInternal(latest), headers));
            forwards[handOver.PlayerId] = (target, turn + ForwardTurns);
            kept.Keep(target, latest, turn);
            log.WriteLine($"handed over {handOver.PlayerId} to {target}");
        }
    }

    /// <summary>
    /// A partition change moved the cells of a server a kept hand-over went to: it fell, perhaps before it adopted the
    /// player. The hand-over goes again, with the bridge's latest state, under the current fencing number, to the server
    /// that now owns the player's leaf, and the player's states are sent on there; a server that already has the player
    /// ignores it. When the leaf is this server's own, the player is taken back as a member and the gateway is told.
    /// Either way the lock of its fight begins anew (<see cref="Cell.Adopt"/>).
    /// </summary>
    private void HandOverAgain(
        IReadOnlyList<Move> moves,
        uint turn,
        List<(int PlayerId, bool Reliable, IMessage Message)> toPlayers,
        List<(string Subject, byte[] Data, NatsHeaders? Headers)> toServers)
    {
        foreach (var again in kept.TargetsFell(moves, partition, server, cell.Latest, id => cell.SaveOf(id) is not null))
        {
            var playerId = again.PlayerId;
            if (!again.TakenBack)
            {
                var headers = new NatsHeaders { [FromServerHeader] = server.ToString(CultureInfo.InvariantCulture), [AgainHeader] = "1" };
                toServers.Add((Subjects.Cell(again.To, "handover"), Codec.EncodeInternal(again.HandOver with { Fence = fence }), headers));
                forwards[playerId] = (again.To, turn + ForwardTurns);
                log.WriteLine($"handed over {playerId} to {again.To} again: cell server {again.Fallen} fell");
                continue;
            }

            try
            {
                cell.Adopt(again.HandOver, again: true);
            }
            catch (InvalidOperationException)
            {
                continue;
            }

            forwards.Remove(playerId);
            adoptedThisTurn.Add(playerId);
            toServers.Add((Subjects.GatewayRoute, Codec.EncodeInternal(new Route(playerId, server, fence)), null));
            log.WriteLine($"took back {playerId}: cell server {again.Fallen} fell");
            AddTestInfo(playerId, toPlayers);
            AddBackpack(playerId, toPlayers);
            AddJob(playerId, toPlayers);
        }
    }

    /// <summary>
    /// Sends each neighbour its shadows every turn, an empty list too, so a shadow that has left goes at once. With the
    /// direct route the same bytes are queued for UDP, sent after the turn's NATS messages; otherwise they are
    /// published with them.
    /// </summary>
    private void CastShadows(List<(string Subject, byte[] Data, NatsHeaders? Headers)> toServers, List<(int Neighbour, byte[] Data)> directShadows)
    {
        LoudSound[]? loud = cell.LoudHere is { Count: > 0 } sounds ? [.. sounds] : null;
        foreach (var neighbour in neighbours)
        {
            Other[] near =
            [
                .. cell.CopiesFor(neighbour)
                    .Where(m => NearTo(m.State).Contains(neighbour)),
            ];
            FightShot[]? shots = cell.ShotsFor(neighbour) is { Count: > 0 } hits ? [.. hits] : null;
            var data = Codec.EncodeInternal(new ShadowCopies(server, near, fence, loud, shots));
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

    // The neighbours that are shown whoever stands at a place, by the map of this turn.
    private IReadOnlySet<int> NearTo(State at) => partition.NeighboursWithin(server, at.XCm, at.ZCm, Partition.ShadowRangeCm);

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
    /// Stale: the reply's number and map are taken. Replaced: the server stops (<see cref="Stop"/>).
    /// Accepted: the hand-overs held for this report or an earlier one are released, and returned to be sent.
    /// </summary>
    private IReadOnlyList<ReleasedHandOver> TakeVerdict(OwnedReply reply)
    {
        switch (reply.Verdict)
        {
            case Verdict.Stale:
                Take(reply.Map, reply.Fence, []);
                break;
            case Verdict.Replaced:
                log.WriteLine($"cell server {server} was replaced (fencing number {fence} is old); it stops");
                Stop();
                return [];
        }

        return hold.Release(reply.Number, reply.Verdict);
    }

    /// <summary>
    /// This server was replaced (the world module's verdict, the ledger or the saving refused its fencing number): the
    /// held hand-overs are dropped, and the turn loop stops the server, which exits 1 so Compose starts it again.
    /// </summary>
    private void Stop()
    {
        hold.Drop();
        replaced = true;
    }

    /// <summary>
    /// Takes a newer map, and a higher fencing number for this server. A map in which this instance is no longer
    /// the current one is not taken, nor its numbers, which belong to the instance that replaced it; the next
    /// report's verdict stops this one. Returns whether this instance is the current one in the map. A newer map that moves
    /// the silo's place away from this server, or to it in a live move (<paramref name="moves"/> empty), is noted for
    /// <see cref="MoveSiloAsync"/>; a map from a stale verdict carries no moves and counts as a live move.
    /// </summary>
    private bool Take(PartitionMap newMap, long? newFence, IReadOnlyList<Move> moves)
    {
        if (!Fencing.IsCurrentInstance(newMap, server, fence))
        {
            return false;
        }

        var changed = false;
        if (newMap.Version > map.Version)
        {
            map = newMap;
            var before = partition;
            partition = Partition.FromMap(newMap);
            if (Saves.SiloLost(before, partition, server) is { } to)
            {
                // The first loss of a turn keeps the partition the silo was owned in.
                siloLost ??= (to, before);
            }

            if (Saves.SiloGained(before, partition, server, moves) is { } from)
            {
                siloGainedFrom = from;
            }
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

        return true;
    }

    /// <summary>
    /// For each move of a server's cells to this one, the save of the server it came from is asked for in this turn, and
    /// the take-up of expected players waits for it at most <see cref="Cell.SaveWaitTurns"/> turns.
    /// </summary>
    private void AskForSaves(IReadOnlyList<Move> moves, uint turn)
    {
        foreach (var from in moves.Where(m => m is not null && m.To == server).Select(m => m.From).Distinct())
        {
            log.WriteLine($"asks for the save of cell server {from}");
            loadsToAsk.Add(from);
            loadsPending[from] = turn + Cell.SaveWaitTurns;
            cell.AwaitSave(turn + Cell.SaveWaitTurns);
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

    private static IMessage? TryDecodeFromClient(byte[] payload)
    {
        try
        {
            return Codec.Decode(payload);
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

    // The verdicts on the reports, apart from the rest, so a turn can wait for one without reading anything else.
    private readonly Channel<byte[]> verdicts = Channel.CreateUnbounded<byte[]>(new UnboundedChannelOptions { SingleReader = true });
    private readonly INatsSub<byte[]> cellSub;
    private readonly INatsSub<byte[]> partitionSub;
    private readonly INatsSub<byte[]> verdictSub;

    // The economy service's replies to bookings, apart from the rest; nothing arrives unless the ledger trial books.
    private readonly Channel<byte[]> bookReplies = Channel.CreateUnbounded<byte[]>(new UnboundedChannelOptions { SingleReader = true });
    private readonly INatsSub<byte[]> bookedSub;

    // The economy service's answers to the things requests, each with the turn its subject names.
    private readonly Channel<(uint Asked, byte[] Data)> thingsReplies = Channel.CreateUnbounded<(uint Asked, byte[] Data)>(new UnboundedChannelOptions { SingleReader = true });
    private readonly INatsSub<byte[]> thingsSub;

    // The saving service's answers to the saves.
    private readonly Channel<byte[]> saveReplies = Channel.CreateUnbounded<byte[]>(new UnboundedChannelOptions { SingleReader = true });
    private readonly INatsSub<byte[]> savedSub;

    // The saving service's answers to the loads.
    private readonly Channel<byte[]> loadReplies = Channel.CreateUnbounded<byte[]>(new UnboundedChannelOptions { SingleReader = true });
    private readonly INatsSub<byte[]> loadedSub;

    // The saving service's answers to the thing loads (the silo's row after a live move of its place).
    // Each answer comes with the turn its subject names, the turn of its ask.
    private readonly Channel<(uint Asked, byte[] Data)> loadThingReplies = Channel.CreateUnbounded<(uint Asked, byte[] Data)>(new UnboundedChannelOptions { SingleReader = true });
    private readonly INatsSub<byte[]> loadedThingSub;
    private readonly string loadedThingPrefix;

    // The saving service's answers about the players' saved rows, each with the turn its subject names; nothing is asked unless the world is kept.
    private readonly Channel<(uint Asked, byte[] Data)> loadPlayersReplies = Channel.CreateUnbounded<(uint Asked, byte[] Data)>(new UnboundedChannelOptions { SingleReader = true });
    private readonly INatsSub<byte[]> loadedPlayersSub;
    private readonly string loadedPlayersPrefix;

    // Outside the inbox prefix: the library takes subjects under it for exact names only (see Subjects.ThingsAnswersRoot).
    private readonly string thingsPrefix;
    private readonly CancellationTokenSource stop = new();
    private readonly Task pumps;
    private readonly string joinedSubject;
    private readonly string leftSubject;
    private readonly string stateSubject;
    private readonly string handOverSubject;
    private readonly string shadowsSubject;
    private readonly string takenSubject;
    private readonly string backSubject;

    private CellInbox(int server, INatsSub<byte[]> cellSub, INatsSub<byte[]> partitionSub, INatsSub<byte[]> verdictSub, INatsSub<byte[]> bookedSub, INatsSub<byte[]> thingsSub, INatsSub<byte[]> savedSub, INatsSub<byte[]> loadedSub, INatsSub<byte[]> loadedThingSub, INatsSub<byte[]> loadedPlayersSub)
    {
        this.cellSub = cellSub;
        this.partitionSub = partitionSub;
        this.verdictSub = verdictSub;
        this.bookedSub = bookedSub;
        this.thingsSub = thingsSub;
        this.savedSub = savedSub;
        this.loadedSub = loadedSub;
        this.loadedThingSub = loadedThingSub;
        loadedThingPrefix = loadedThingSub.Subject[..^1];
        this.loadedPlayersSub = loadedPlayersSub;
        loadedPlayersPrefix = loadedPlayersSub.Subject[..^1];
        thingsPrefix = thingsSub.Subject[..^1];
        joinedSubject = Subjects.Cell(server, "joined");
        leftSubject = Subjects.Cell(server, "left");
        stateSubject = Subjects.Cell(server, "state");
        handOverSubject = Subjects.Cell(server, "handover");
        shadowsSubject = Subjects.Cell(server, "shadows");
        takenSubject = Subjects.Cell(server, "taken");
        backSubject = Subjects.Cell(server, "back");
        pumps = Task.WhenAll(
            Task.Run(() => PumpAsync(cellSub, KindOf), CancellationToken.None),
            Task.Run(() => PumpAsync(partitionSub, _ => IncomingKind.PartitionChanged), CancellationToken.None),
            Task.Run(PumpVerdictsAsync, CancellationToken.None),
            Task.Run(PumpBookRepliesAsync, CancellationToken.None),
            Task.Run(PumpThingsRepliesAsync, CancellationToken.None),
            Task.Run(PumpSaveRepliesAsync, CancellationToken.None),
            Task.Run(PumpLoadRepliesAsync, CancellationToken.None),
            Task.Run(PumpLoadThingRepliesAsync, CancellationToken.None),
            Task.Run(PumpLoadPlayersRepliesAsync, CancellationToken.None));
    }

    /// <summary>The subject the world module answers this instance's reports on; no other instance listens there.</summary>
    public string VerdictSubject => verdictSub.Subject;

    /// <summary>The subject the economy service answers this instance's bookings on.</summary>
    public string BookedSubject => bookedSub.Subject;

    /// <summary>The subject the saving service answers this instance's saves on.</summary>
    public string SavedSubject => savedSub.Subject;

    /// <summary>The subject the saving service answers this instance's loads on.</summary>
    public string LoadedSubject => loadedSub.Subject;

    /// <summary>The subject the saving service answers the thing load asked in <paramref name="turn"/> on.</summary>
    public string LoadedThingSubject(uint turn) => loadedThingPrefix + turn.ToString(CultureInfo.InvariantCulture);

    /// <summary>The subject the saving service answers the question about players' saved rows asked in <paramref name="turn"/> on.</summary>
    public string LoadedPlayersSubject(uint turn) => loadedPlayersPrefix + turn.ToString(CultureInfo.InvariantCulture);

    /// <summary>The subject the economy service answers the things request asked in <paramref name="turn"/> on.</summary>
    public string ThingsSubject(uint turn) => thingsPrefix + turn.ToString(CultureInfo.InvariantCulture);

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
        var bookedSub = await nats.Connection.SubscribeCoreAsync<byte[]>(nats.Connection.NewInbox(), cancellationToken: cancellation).ConfigureAwait(false);
        var thingsSub = await nats.Connection.SubscribeCoreAsync<byte[]>(Subjects.ThingsAnswers(Guid.NewGuid().ToString("N")), cancellationToken: cancellation).ConfigureAwait(false);
        var savedSub = await nats.Connection.SubscribeCoreAsync<byte[]>(nats.Connection.NewInbox(), cancellationToken: cancellation).ConfigureAwait(false);
        var loadedSub = await nats.Connection.SubscribeCoreAsync<byte[]>(nats.Connection.NewInbox(), cancellationToken: cancellation).ConfigureAwait(false);
        var loadedThingSub = await nats.Connection.SubscribeCoreAsync<byte[]>(Subjects.SiloAnswers(Guid.NewGuid().ToString("N")), cancellationToken: cancellation).ConfigureAwait(false);
        var loadedPlayersSub = await nats.Connection.SubscribeCoreAsync<byte[]>(Subjects.PlayersAnswers(Guid.NewGuid().ToString("N")), cancellationToken: cancellation).ConfigureAwait(false);
        var inbox = new CellInbox(server, cellSub, partitionSub, verdictSub, bookedSub, thingsSub, savedSub, loadedSub, loadedThingSub, loadedPlayersSub);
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
        await bookedSub.DisposeAsync().ConfigureAwait(false);
        await thingsSub.DisposeAsync().ConfigureAwait(false);
        await savedSub.DisposeAsync().ConfigureAwait(false);
        await loadedSub.DisposeAsync().ConfigureAwait(false);
        await loadedThingSub.DisposeAsync().ConfigureAwait(false);
        await loadedPlayersSub.DisposeAsync().ConfigureAwait(false);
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

    internal bool TryReadVerdict(out byte[] data) => verdicts.Reader.TryRead(out data!);

    /// <summary>Completes when a verdict is waiting (true), or when no more can come (false).</summary>
    internal ValueTask<bool> WaitForVerdictAsync(CancellationToken cancellation) => verdicts.Reader.WaitToReadAsync(cancellation);

    internal bool TryReadBookReply(out byte[] data) => bookReplies.Reader.TryRead(out data!);

    internal bool TryReadSaveReply(out byte[] data) => saveReplies.Reader.TryRead(out data!);

    internal bool TryReadLoadReply(out byte[] data) => loadReplies.Reader.TryRead(out data!);

    internal bool TryReadLoadThingReply(out uint asked, out byte[] data)
    {
        var read = loadThingReplies.Reader.TryRead(out var reply);
        (asked, data) = reply;
        return read;
    }

    internal bool TryReadLoadPlayersReply(out uint asked, out byte[] data)
    {
        var read = loadPlayersReplies.Reader.TryRead(out var reply);
        (asked, data) = reply;
        return read;
    }

    internal bool TryReadThingsReply(out uint asked, out byte[] data)
    {
        var read = thingsReplies.Reader.TryRead(out var reply);
        (asked, data) = reply;
        return read;
    }

    private async Task PumpThingsRepliesAsync()
    {
        await foreach (var message in thingsSub.Msgs.ReadAllAsync(stop.Token).ConfigureAwait(false))
        {
            // The subject's last token is the turn the request was asked in; anything else is not an answer of ours.
            if (message.Data is { } data
                && message.Subject.StartsWith(thingsPrefix, StringComparison.Ordinal)
                && uint.TryParse(message.Subject.AsSpan(thingsPrefix.Length), NumberStyles.None, CultureInfo.InvariantCulture, out var asked))
            {
                thingsReplies.Writer.TryWrite((asked, data));
            }
        }
    }

    private async Task PumpSaveRepliesAsync()
    {
        await foreach (var message in savedSub.Msgs.ReadAllAsync(stop.Token).ConfigureAwait(false))
        {
            // An error reply from the service has no body this can read; it counts for nothing.
            saveReplies.Writer.TryWrite(message.Data ?? []);
        }
    }

    private async Task PumpLoadRepliesAsync()
    {
        await foreach (var message in loadedSub.Msgs.ReadAllAsync(stop.Token).ConfigureAwait(false))
        {
            // An error reply from the service has no body this can read; the take-up's wait runs out.
            loadReplies.Writer.TryWrite(message.Data ?? []);
        }
    }

    private async Task PumpLoadThingRepliesAsync()
    {
        await foreach (var message in loadedThingSub.Msgs.ReadAllAsync(stop.Token).ConfigureAwait(false))
        {
            // The subject's last token is the turn of the ask; anything else is not an answer of ours. An error reply from the
            // service has no body this can read; the move's wait runs out.
            if (message.Subject.StartsWith(loadedThingPrefix, StringComparison.Ordinal)
                && uint.TryParse(message.Subject.AsSpan(loadedThingPrefix.Length), NumberStyles.None, CultureInfo.InvariantCulture, out var asked))
            {
                loadThingReplies.Writer.TryWrite((asked, message.Data ?? []));
            }
        }
    }

    private async Task PumpLoadPlayersRepliesAsync()
    {
        await foreach (var message in loadedPlayersSub.Msgs.ReadAllAsync(stop.Token).ConfigureAwait(false))
        {
            // The subject's last token is the turn of the ask; anything else is not an answer of ours. An error reply from the
            // service has no body this can read; it is asked again.
            if (message.Subject.StartsWith(loadedPlayersPrefix, StringComparison.Ordinal)
                && uint.TryParse(message.Subject.AsSpan(loadedPlayersPrefix.Length), NumberStyles.None, CultureInfo.InvariantCulture, out var asked))
            {
                loadPlayersReplies.Writer.TryWrite((asked, message.Data ?? []));
            }
        }
    }

    private async Task PumpBookRepliesAsync()
    {
        await foreach (var message in bookedSub.Msgs.ReadAllAsync(stop.Token).ConfigureAwait(false))
        {
            // An error reply from the service has no body this can read; the booking stays waiting.
            bookReplies.Writer.TryWrite(message.Data ?? []);
        }
    }

    private async Task PumpVerdictsAsync()
    {
        await foreach (var message in verdictSub.Msgs.ReadAllAsync(stop.Token).ConfigureAwait(false))
        {
            if (message.Data is { } data)
            {
                verdicts.Writer.TryWrite(data);
            }
        }
    }

    private async Task PumpAsync(INatsSub<byte[]> sub, Func<string, IncomingKind?> kindOf)
    {
        await foreach (var message in sub.Msgs.ReadAllAsync(stop.Token).ConfigureAwait(false))
        {
            if (kindOf(message.Subject) is { } kind && message.Data is { } data)
            {
                Post(new Incoming(kind, data, FromServer(message.Headers), message.Headers?.ContainsKey(CellHost.AgainHeader) == true));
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
        var s when s == backSubject => IncomingKind.Back,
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
    Back,
    PartitionChanged,
}

internal readonly record struct Incoming(IncomingKind Kind, byte[] Data, int? FromServer, bool Again = false);
