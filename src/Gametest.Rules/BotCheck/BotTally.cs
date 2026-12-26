using System.Globalization;
using System.Text.Json;
using Gametest.Rules.Protocol;
using Gametest.Rules.Sending;

namespace Gametest.Rules.BotCheck;

/// <summary>
/// One bot's own account of its run, without a socket: what it was told (its <c>Welcome</c>, the cell server each
/// <see cref="TestInfo"/> names), the state it sends next, by <see cref="BotWalk"/> from its <c>Welcome</c> place, and
/// its <see cref="BotRecord"/>; with <see cref="BotMeasures"/> it also gives what it sent and received to the
/// measurements. A hand-over is a change of the cell server <see cref="TestInfo"/> names while its borders stay as
/// they were: the bot walked over the line. A change that comes with new borders (a cell move, a drift, a replacement
/// and take-up) moved the line, not the bot, so it is not counted; a bot that stands still then counts none.
/// With <paramref name="crates"/> the bot also acts on crates by <see cref="CrateSchedule"/> (<see cref="Actions"/>) and
/// stands still until <see cref="CrateSchedule.WalkFrom"/>; one welcomed at the outpost's counter or bank trades there
/// first (<see cref="TownTrade"/>), and one welcomed in the free land beside it tries the distress signal (<see cref="BotFall"/>).
/// A bot whose line broke has another account for the window it came back in, with how it was when the line broke
/// (<paramref name="after"/>): that one only walks on from where it is welcomed; or, if another shoots it down, only stands there
/// and calls for help when it is down.
/// </summary>
public sealed class BotTally(int index, WalkPattern pattern, DateTimeOffset startedAt, BotMeasures? measures = null, bool cheats = false, bool crates = false, BotDeparture? after = null)
{
    /// <summary>How many times faster than the client's pace a cheating bot walks; the server's limit is 1.25 times 8 m/s, and 5 m/s times this is 15 m/s.</summary>
    public const int CheatSpeedFactor = 3;

    // No step is refused this far from the last good place: it is a bot that woke in the outpost. The steps that were on their way
    // when it did are put back too, for a moment.
    private const int WokenFromCm = 5_000;
    private static readonly TimeSpan WakingTakes = TimeSpan.FromSeconds(2);

    private Welcome? welcome;
    private DateTimeOffset welcomedAt;
    private State walkFrom = new(0, 0, 0);
    private DateTimeOffset walkFromAt;
    private uint? lastTurn;
    private int? cellServer;
    private HashSet<BorderSegment> borders = [];
    private bool lostAfterWelcome;
    private bool refused;
    private int handOvers;
    private int handOversCarrying;
    private DateTimeOffset? lastWorldAt;
    private bool fallPutDownDone;
    private DateTimeOffset? leftAt;
    private readonly Dictionary<int, ServerFigures> latestFigures = [];
    private View? view;
    private uint? countedTurn;
    private int[] carried = [];
    private State? lastSent;
    private Dictionary<int, State> othersSeen = [];
    private ThingSeen[] lastThings = [];
    private bool thingsSeen;
    private bool lampBot;
    private TownTrade town = new(Gametest.Logic.Outposts.OutpostPlace.None);
    private BotFall? fall;
    private DateTimeOffset? wokeAt;
    private State place;
    private bool broke;
    private bool pickUpDecided;
    private bool giveDecided;
    private bool putDownDecided;
    private readonly FallLog falls = new();

    /// <summary>The ids of the crates the bot carries, by its cell server's last <see cref="BackpackNow"/>; none before one.</summary>
    public IReadOnlyList<int> Carried => carried;

    /// <summary>How many <see cref="PickUp"/> the bot sent.</summary>
    public int PickUps { get; private set; }

    /// <summary>How many <see cref="GiveThing"/> the bot sent.</summary>
    public int Gives { get; private set; }

    /// <summary>How many <see cref="PutDown"/> the bot sent.</summary>
    public int PutDowns { get; private set; }

    /// <summary>How many of the hand-overs the bot counted came while its carried list was not empty.</summary>
    public int HandOversCarrying => handOversCarrying;

    /// <summary>How many <see cref="BackpackNow"/> with a refusal the bot got.</summary>
    public int Refusals { get; private set; }

    /// <summary>The bot's player id from its <c>Welcome</c>; 0 before it.</summary>
    public int Player => welcome?.PlayerId ?? 0;

    /// <summary>How many times the cell server put the bot back after refusing a step; an honest walker gets about none.</summary>
    public int PutBacks { get; private set; }

    /// <summary>Whether the bot fell and woke in the outpost (<see cref="BotFall"/>).</summary>
    public bool Woke => fall?.Woke == true;

    /// <summary>Whether this bot claims <see cref="CheatSpeedFactor"/> times its pace, so the server must put it back.</summary>
    public bool Cheats => cheats;

    /// <summary>Whether the line is to break now: when it is time (<see cref="BotBreaks.At"/>), and only the first window's.</summary>
    /// <param name="now">The time.</param>
    /// <returns>False also before the <c>Welcome</c>, and for one that cheats: nobody can say where that one was.</returns>
    public bool IsToBreak(DateTimeOffset now) => after is null && !cheats && welcome is not null && leftAt is null && now - welcomedAt >= (fall?.Shoots == true ? BotBreaks.Latest : BotBreaks.At(index));

    /// <summary>The bot's line breaks.</summary>
    /// <param name="now">The time.</param>
    /// <returns>How it was then, for the account of its next window.</returns>
    public BotDeparture Break(DateTimeOffset now)
    {
        broke = true;
        measures?.Lost(Player);
        Leave(now);
        return new BotDeparture(Player, place, fall?.IsShotAt == true, now, cellServer ?? 0);
    }

    /// <summary>Whether the bot has left: refused, lost, or said goodbye.</summary>
    public bool Left => leftAt is not null;

    /// <summary>The latest <see cref="ServerFigures"/> from each cell server, keyed by the server.</summary>
    public IReadOnlyDictionary<int, ServerFigures> LatestFigures => latestFigures;

    /// <summary>
    /// The bot's own bytes down: the payload length of every message its connection received, as given to
    /// <see cref="CountBytes"/>. Transport headers are not counted.
    /// </summary>
    public long BytesDown { get; private set; }

    /// <summary>The bot's own bytes up: the payload length of every message its connection sent. Transport headers are not counted.</summary>
    public long BytesUp { get; private set; }

    /// <summary>
    /// How many turns of the world the bot took after its <c>Welcome</c>: the turns whose positions it put together
    /// into a newer snapshot, however many chunks each came in.
    /// </summary>
    public int WorldStates { get; private set; }

    /// <summary>The time from the bot's <c>Welcome</c> to its leaving; zero before either.</summary>
    public TimeSpan Connected => welcome is not null && leftAt is { } left && left > welcomedAt ? left - welcomedAt : TimeSpan.Zero;

    /// <summary>Takes a message from the gateway at <paramref name="at"/>. Only the first <c>Welcome</c> counts.</summary>
    public void Take(IMessage message, DateTimeOffset at)
    {
        falls.Tick(at);
        switch (message)
        {
            case Welcome w when welcome is null:
                welcome = w;
                welcomedAt = at;
                walkFrom = place = w.Place;
                walkFromAt = at;
                town = new TownTrade(after is null ? Gametest.Logic.Outposts.Outpost.Nearest(w.Place.XCm, w.Place.ZCm) : Gametest.Logic.Outposts.OutpostPlace.None);
                fall = after?.IsShotAt == true ? BotFall.Back() : pattern == WalkPattern.Town && !cheats && after is null ? new BotFall(w.Place) : null;
                view = new View(w.PlayerId);
                break;
            case Positions or Rarely or Effect or OutOfRange or PlayerLeft when view is not null:
                if (view.Take(message) is { } taken && message is Positions chunk)
                {
                    othersSeen = taken.Snapshot.Others.ToDictionary(o => o.PlayerId, o => o.State);
                    if (countedTurn is not { } counted || chunk.Turn > counted)
                    {
                        countedTurn = chunk.Turn;
                        WorldStates++;
                        lastWorldAt = at;
                        fallPutDownDone = false;
                        falls.WorldState(at);
                    }

                    // A late chunk of an older turn is no world state received now, so the gaps stay per turn. Of the
                    // merged snapshot, the measures get the others this chunk moved: each is sighted when the chunk that
                    // moved it comes, and the rest were sighted with the chunk before, so they are not matched again.
                    if (chunk.Turn >= countedTurn)
                    {
                        var snapshot = taken.Snapshot;
                        measures?.Received(Player, snapshot with { Others = [.. snapshot.Others.Where(o => taken.Moved.Contains(o.PlayerId))] }, at);
                    }
                }

                break;
            case PutBack back when welcome is not null:
                // The server refused a step: the bot stands where it says and walks on from there. One who fell is put back in the outpost.
                wokeAt = lastSent is { } own && Cell.DistanceCm(own, back.State) > WokenFromCm ? at : wokeAt;
                PutBacks += at - wokeAt < WakingTakes ? 0 : 1;
                walkFrom = place = back.State;
                walkFromAt = at;
                break;
            case TracesNear:
                // The footsteps near the bot are for a player's eyes; the bot check has no use for them.
                break;
            case ThingsNear near:
                // The last picture of the things near the bot: a bot that finds a cell at its place is a lamp bot.
                lastThings = near.Things;
                thingsSeen = true;
                break;
            case BackpackNow backpack:
                // What the bot carries now, as its cell server says; a refusal comes with the same list.
                carried = [.. backpack.Carried.Select(t => t.Id)];
                falls.Backpack(carried, at);
                if (backpack.Refusal != 0)
                {
                    Refusals++;
                }

                break;
            case DistressNow or BackpackNear:
                fall?.Take(message);
                break;
            case CoarseMarks or Heard:
                // What is far off or loud is for a player's senses; the bot check has no use for it.
                break;
            case ServerFigures figures:
                // The newest window wins, whatever order they arrive in.
                if (!latestFigures.TryGetValue(figures.Server, out var known) || figures.Sequence >= known.Sequence)
                {
                    latestFigures[figures.Server] = figures;
                }

                break;
            case TestInfo info:
                falls.Server(info.CellServer);
                var seen = new HashSet<BorderSegment>(info.Borders);
                var handOver = cellServer is { } before && before != info.CellServer && seen.SetEquals(borders);
                if (handOver)
                {
                    handOvers++;
                    if (carried.Length > 0)
                    {
                        handOversCarrying++;
                    }
                }

                if (welcome is not null)
                {
                    measures?.OnServer(Player, info.CellServer);
                    if (handOver)
                    {
                        measures?.HandOver(Player, at);
                    }
                }

                cellServer = info.CellServer;
                borders = seen;
                break;
        }
    }

    /// <summary>
    /// The state to send at <paramref name="now"/>, with its turn: the <c>Welcome</c>'s turn and
    /// <see cref="Protocol.Protocol.ClientTurnsPerSecond"/> turns a second of the time since, as a client counts them,
    /// and always one more than the last turn sent at least. None before the <c>Welcome</c> or after leaving.
    /// </summary>
    public PlayerState? Next(DateTimeOffset now)
    {
        if (welcome is not { } w || leftAt is not null)
        {
            return null;
        }

        var elapsedMs = Math.Max(0, (long)(now - welcomedAt).TotalMilliseconds);
        var turn = (uint)(w.Turn + (elapsedMs * Protocol.Protocol.ClientTurnsPerSecond / 1000));
        if (lastTurn is { } last && turn <= last)
        {
            turn = last + 1;
        }

        lastTurn = turn;

        // A crate bot stands at its place until its walk starts; a put-back after that walks on from the put-back.
        var stands = town.Trades ? TownTrade.Until : CrateSchedule.WalkFrom;
        var walkStart = crates && welcomedAt + stands > walkFromAt ? welcomedAt + stands : walkFromAt;
        var walked = now > walkStart && fall?.Stands != true ? now - walkStart : TimeSpan.Zero;
        var lamp = lampBot && now - welcomedAt >= CrateSchedule.LampFrom;
        var next = new PlayerState(turn, BotWalk.At(pattern, index, walkFrom, walked * (cheats ? CheatSpeedFactor : 1)), lamp);
        lastSent = next.State;
        place = next.State;
        measures?.Sent(w.PlayerId, next.State, now);
        return next;
    }

    /// <summary>
    /// The crate actions due at <paramref name="now"/> by <see cref="CrateSchedule"/>, from the bot's first
    /// <c>Welcome</c>, each decided once and in schedule order: at 2 s (or when its first things picture comes, if later, but by 3 s) an even bot picks up the nearest crate; at 6 s a
    /// bot carrying one gives it to <paramref name="next"/>, the next bot's player id (0 for none: no give), unless it
    /// last saw that bot further than <see cref="Cell.GiveReachCm"/> from its own last sent place (a bot it has not seen
    /// is given to anyway, and the server refuses if it is not near); at 45 s a bot carrying one puts it down. None
    /// without crates, before the <c>Welcome</c> or after leaving. Every action is sent reliably.
    /// </summary>
    public IReadOnlyList<IMessage> Actions(DateTimeOffset now, int next)
    {
        if (welcome is null || leftAt is not null)
        {
            return [];
        }

        var since = now - welcomedAt;
        if (after is not null)
        {
            return fall?.Ask(since) is { } call ? [call] : [];
        }

        if (!crates)
        {
            return [];
        }

        var due = new List<IMessage>();
        if (!pickUpDecided && since >= CrateSchedule.PickUpAt && (thingsSeen || since >= CrateSchedule.WalkFrom))
        {
            pickUpDecided = true;
            if (CellAtPlace() is { } cell)
            {
                lampBot = true;
                due.Add(new PickUp(cell));
                PickUps++;
            }
            else if (CrateSchedule.PicksUp(index) || town.PicksUp)
            {
                due.Add(new PickUp(0));
                PickUps++;
            }
        }

        if (!giveDecided && since >= CrateSchedule.GiveAt)
        {
            giveDecided = true;
            if (!lampBot && carried.Length > 0 && next != 0 && Sees(next))
            {
                due.Add(new GiveThing(0, next));
                Gives++;
            }
        }

        if (!putDownDecided && since >= CrateSchedule.PutDownAt)
        {
            putDownDecided = true;
            if (!lampBot && carried.Length > 0)
            {
                due.Add(new PutDown(0));
                PutDowns++;
            }
        }

        if (!fallPutDownDone && !lampBot && carried.Length > 0 && lastWorldAt is { } last && now - last >= CrateSchedule.FallPutDownAfter)
        {
            fallPutDownDone = true;
            due.Add(new PutDown(0));
            PutDowns++;
        }

        if (town.Ask(since) is { } ask)
        {
            due.Add(ask);
        }

        if (fall?.Ask(since) is { } falls)
        {
            due.Add(falls);
        }

        return due;
    }

    // The id of the nearest pack or cassette within CrateSchedule.CellAtPlaceCm of the Welcome place in the last things picture, if any.
    private int? CellAtPlace()
    {
        if (welcome is not { } w)
        {
            return null;
        }

        var best = 0;
        var bestSquared = long.MaxValue;
        foreach (var thing in lastThings)
        {
            var dx = (long)thing.XCm - w.Place.XCm;
            var dz = (long)thing.ZCm - w.Place.ZCm;
            var squared = (dx * dx) + (dz * dz);
            if (squared <= (long)CrateSchedule.CellAtPlaceCm * CrateSchedule.CellAtPlaceCm && squared < bestSquared
                && Gametest.Logic.Things.CellThings.IsCell(Gametest.Logic.Things.CellThings.KindOf(thing.Recipe.ToRecipe())))
            {
                best = thing.Id;
                bestSquared = squared;
            }
        }

        return best == 0 ? null : best;
    }

    // Whether the bot may give to the player: not seen, or seen within the give reach of its own last sent place.
    private bool Sees(int player)
    {
        if (!othersSeen.TryGetValue(player, out var other) || lastSent is not { } own)
        {
            return true;
        }

        var dx = (long)other.XCm - own.XCm;
        var dz = (long)other.ZCm - own.ZCm;
        return (dx * dx) + (dz * dz) <= (long)Cell.GiveReachCm * Cell.GiveReachCm;
    }

    /// <summary>Takes the connection's byte counts so far, payload lengths down and up; the last call counts.</summary>
    public void CountBytes(long down, long up)
    {
        BytesDown = down;
        BytesUp = up;
    }

    /// <summary>The bots' bytes down and up and their connected time, each summed over the bots.</summary>
    public static BotTotals TotalOf(IReadOnlyList<BotTally> tallies)
    {
        ArgumentNullException.ThrowIfNull(tallies);
        return new BotTotals(
            tallies.Sum(t => t.BytesDown),
            tallies.Sum(t => t.BytesUp),
            tallies.Aggregate(TimeSpan.Zero, (sum, t) => sum + t.Connected));
    }

    /// <summary>The bot leaves at <paramref name="at"/>; only the first leaving counts.</summary>
    public void Leave(DateTimeOffset at) => leftAt ??= at;

    /// <summary>The connection was lost at <paramref name="at"/>; after its <c>Welcome</c> and before leaving, that fails the run.</summary>
    public void Lose(DateTimeOffset at)
    {
        if (leftAt is null && welcome is not null)
        {
            lostAfterWelcome = true;
            measures?.Lost(Player);
        }

        Leave(at);
    }

    /// <summary>The gateway refused the bot at <paramref name="at"/>; that fails the run.</summary>
    public void Refuse(DateTimeOffset at)
    {
        if (leftAt is null)
        {
            refused = true;
        }

        Leave(at);
    }

    /// <summary>
    /// Why a run of bots failed, in one line, or null: a bot lost after its <c>Welcome</c> would otherwise only shorten
    /// what the check sees, and a refused bot is a player the cluster turned away.
    /// </summary>
    public static string? FailureOf(IReadOnlyList<BotTally> tallies)
    {
        ArgumentNullException.ThrowIfNull(tallies);
        var lost = tallies.Count(t => t.lostAfterWelcome);
        var turnedAway = tallies.Count(t => t.refused);
        return lost == 0 && turnedAway == 0
            ? null
            : string.Create(CultureInfo.InvariantCulture, $"bots: {lost} lost after their welcome, {turnedAway} refused");
    }

    /// <summary>The bot's record; one still here leaves at <paramref name="now"/>. A bot never welcomed has player 0 and the time of its try.</summary>
    public BotRecord Record(DateTimeOffset now) => (welcome is { } w
        ? new BotRecord(w.PlayerId, welcomedAt, leftAt ?? now, handOvers, PutBacks, cheats) { HandOversCarrying = handOversCarrying }
        : new BotRecord(0, startedAt, leftAt ?? now, 0, 0, cheats)) with
        {
            Carried = carried,
            CarriedRecorded = !broke,
            Crates = new CrateCounts(PickUps, Gives, PutDowns, Refusals),
            Falls = falls.Falls(now),
            Broke = broke,
            After = after,
            CameTo = after is null || welcome is null ? default : welcome.Place,
        };

    /// <summary>
    /// A record as one JSON line: <c>{"player":…,"welcomedAt":"…Z","leftAt":"…Z","handOvers":…,"putBacks":…,
    /// "cheater":…,"carried":"3,11","pickUps":…,"gives":…,"putDowns":…,"refusals":…,"falls":[{"from":"…Z","ms":…,"server":…,"before":"3","after":"3","told":true}]}</c>, times in UTC ISO-8601, the
    /// carried crate ids comma-separated, or "-" for none. A window whose line broke says so and not what the bot carried, for it
    /// carries it still; the window it came back in says how the bot was, and where it came.
    /// </summary>
    public static string ToLine(BotRecord record)
    {
        ArgumentNullException.ThrowIfNull(record);
        var carriedIds = record.Carried.Count == 0 ? "-" : string.Join(',', record.Carried.Select(id => id.ToString(CultureInfo.InvariantCulture)));
        var counts = record.Crates;
        return string.Create(
            CultureInfo.InvariantCulture,
            $$"""{"player":{{record.Player}},"welcomedAt":"{{Utc(record.WelcomedAt)}}","leftAt":"{{Utc(record.LeftAt)}}","handOvers":{{record.HandOvers}},"handOversCarrying":{{record.HandOversCarrying}},"putBacks":{{record.PutBacks}},"cheater":{{(record.Cheater ? "true" : "false")}},{{(record.Broke ? string.Empty : $"\"carried\":\"{carriedIds}\",")}}"pickUps":{{counts.PickUps}},"gives":{{counts.Gives}},"putDowns":{{counts.PutDowns}},"refusals":{{counts.Refusals}},"falls":[{{FallsJson(record.Falls)}}]{{BreakJson(record)}}}""");
    }

    private static string BreakJson(BotRecord record) =>
        (record.Broke ? ",\"broke\":true" : string.Empty)
        + (record.After is { } after
            ? string.Create(CultureInfo.InvariantCulture, $",\"after\":{{\"player\":{after.Player},\"place\":\"{Placed(after.Place)}\",\"shotAt\":{(after.IsShotAt ? "true" : "false")},\"at\":\"{Utc(after.At)}\",\"server\":{after.Server}}},\"cameTo\":\"{Placed(record.CameTo)}\"")
            : string.Empty);

    private static string Placed(State place) => string.Create(CultureInfo.InvariantCulture, $"{place.XCm},{place.ZCm},{place.HeadingCentiDegrees}");

    private static State PlaceOf(string? text) =>
        text?.Split(',') is [var x, var z, var heading]
        && int.TryParse(x, NumberStyles.AllowLeadingSign, CultureInfo.InvariantCulture, out var xCm)
        && int.TryParse(z, NumberStyles.AllowLeadingSign, CultureInfo.InvariantCulture, out var zCm)
        && short.TryParse(heading, NumberStyles.AllowLeadingSign, CultureInfo.InvariantCulture, out var centiDegrees)
            ? new State(xCm, zCm, centiDegrees)
            : throw new FormatException($"not a place: {text}");

    private static BotDeparture DepartureOf(JsonElement after) => new(
        after.GetProperty("player").GetInt32(), PlaceOf(after.GetProperty("place").GetString()), after.GetProperty("shotAt").GetBoolean(), Time(after.GetProperty("at")), after.GetProperty("server").GetInt32());

    /// <summary>
    /// Reads a line <see cref="ToLine"/> wrote; an older line without the putBacks, cheater, carried or crate counts has
    /// none of them. A line that is not one throws <see cref="FormatException"/>.
    /// </summary>
    public static BotRecord ParseLine(string line)
    {
        ArgumentNullException.ThrowIfNull(line);
        try
        {
            using var document = JsonDocument.Parse(line);
            var root = document.RootElement;
            return new BotRecord(
                root.GetProperty("player").GetInt32(),
                Time(root.GetProperty("welcomedAt")),
                Time(root.GetProperty("leftAt")),
                root.GetProperty("handOvers").GetInt32(),
                root.TryGetProperty("putBacks", out var putBacks) ? putBacks.GetInt32() : 0,
                root.TryGetProperty("cheater", out var cheater) && cheater.GetBoolean())
            {
                HandOversCarrying = Count(root, "handOversCarrying"),
                Carried = root.TryGetProperty("carried", out var carriedIds) ? CarriedOf(carriedIds.GetString()) : [],
                CarriedRecorded = root.TryGetProperty("carried", out _),
                Crates = new CrateCounts(Count(root, "pickUps"), Count(root, "gives"), Count(root, "putDowns"), Count(root, "refusals")),
                Falls = root.TryGetProperty("falls", out var fallList) ? [.. fallList.EnumerateArray().Select(FallOf)] : [],
                Broke = root.TryGetProperty("broke", out var brokeNow) && brokeNow.GetBoolean(),
                After = root.TryGetProperty("after", out var departure) ? DepartureOf(departure) : null,
                CameTo = root.TryGetProperty("cameTo", out var cameTo) ? PlaceOf(cameTo.GetString()) : default,
            };
        }
        catch (Exception e) when (e is JsonException or KeyNotFoundException or InvalidOperationException)
        {
            throw new FormatException($"not a bot record line: {line}", e);
        }
    }

    private static string FallsJson(IReadOnlyList<Fall> falls) => string.Join(',', falls.Select(f => string.Create(
        CultureInfo.InvariantCulture,
        $$"""{"from":"{{Utc(f.From)}}","ms":{{f.Ms}},"server":{{f.Server}},"before":"{{CarriedText(f.Before)}}","after":"{{CarriedText(f.After)}}","told":{{(f.Told ? "true" : "false")}}}""")));

    private static string CarriedText(IReadOnlyList<int> ids) => ids.Count == 0 ? "-" : string.Join(',', ids.Select(id => id.ToString(CultureInfo.InvariantCulture)));

    private static Fall FallOf(JsonElement fall) => new(
        Time(fall.GetProperty("from")),
        fall.GetProperty("ms").GetInt32(),
        fall.GetProperty("server").GetInt32(),
        CarriedOf(fall.GetProperty("before").GetString()),
        CarriedOf(fall.GetProperty("after").GetString()),
        fall.GetProperty("told").GetBoolean());

    private static int Count(JsonElement root, string name) => root.TryGetProperty(name, out var count) ? count.GetInt32() : 0;

    // "-" is none; otherwise whole numbers, comma-separated.
    private static int[] CarriedOf(string? text) => text switch
    {
        "-" => [],
        null or "" => throw new FormatException("an empty carried list"),
        _ => [.. text.Split(',').Select(id => int.TryParse(id, NumberStyles.None, CultureInfo.InvariantCulture, out var n) ? n : throw new FormatException($"not a crate id: {id}"))],
    };

    private static string Utc(DateTimeOffset time) => time.UtcDateTime.ToString("O", CultureInfo.InvariantCulture);

    private static DateTimeOffset Time(JsonElement element) =>
        DateTimeOffset.TryParse(element.GetString(), CultureInfo.InvariantCulture, DateTimeStyles.AssumeUniversal | DateTimeStyles.AdjustToUniversal, out var time)
            ? time
            : throw new FormatException($"not a time: {element}");
}

/// <summary>The bots' own count, summed over the bots: payload bytes down and up, and the time connected.</summary>
public sealed record BotTotals(long BytesDown, long BytesUp, TimeSpan Connected);
