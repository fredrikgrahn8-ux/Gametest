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
/// </summary>
public sealed class BotTally(int index, WalkPattern pattern, DateTimeOffset startedAt, BotMeasures? measures = null, bool cheats = false)
{
    /// <summary>How many times faster than the client's pace a cheating bot walks; the server's limit is 1.25 times 8 m/s, and 5 m/s times this is 15 m/s.</summary>
    public const int CheatSpeedFactor = 3;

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
    private DateTimeOffset? leftAt;
    private readonly Dictionary<int, ServerFigures> latestFigures = [];
    private View? view;
    private uint? countedTurn;
    private int[] carried = [];

    /// <summary>The ids of the crates the bot carries, by its cell server's last <see cref="BackpackNow"/>; none before one.</summary>
    public IReadOnlyList<int> Carried => carried;

    /// <summary>The bot's player id from its <c>Welcome</c>; 0 before it.</summary>
    public int Player => welcome?.PlayerId ?? 0;

    /// <summary>How many times the cell server put the bot back after refusing a step; an honest walker gets about none.</summary>
    public int PutBacks { get; private set; }

    /// <summary>Whether this bot claims <see cref="CheatSpeedFactor"/> times its pace, so the server must put it back.</summary>
    public bool Cheats => cheats;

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
        switch (message)
        {
            case Welcome w when welcome is null:
                welcome = w;
                welcomedAt = at;
                walkFrom = w.Place;
                walkFromAt = at;
                view = new View(w.PlayerId);
                break;
            case Positions or Rarely or Effect or OutOfRange or PlayerLeft when view is not null:
                if (view.Take(message) is { } taken && message is Positions chunk)
                {
                    if (countedTurn is not { } counted || chunk.Turn > counted)
                    {
                        countedTurn = chunk.Turn;
                        WorldStates++;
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
                // The server refused a step: the bot stands where it says and walks on from there.
                PutBacks++;
                walkFrom = back.State;
                walkFromAt = at;
                break;
            case TracesNear:
                // The footsteps near the bot are for a player's eyes; the bot check has no use for them.
                break;
            case ThingsNear:
                // The crates near the bot are for a player's eyes; the bot check has no use for them yet.
                break;
            case BackpackNow backpack:
                // What the bot carries now, as its cell server says; a refusal comes with the same list.
                carried = [.. backpack.Carried.Select(t => t.Id)];
                break;
            case CoarseMarks:
                // The coarse markers are for a player's senses; the bot check has no use for them.
                break;
            case ServerFigures figures:
                // The newest window wins, whatever order they arrive in.
                if (!latestFigures.TryGetValue(figures.Server, out var known) || figures.Sequence >= known.Sequence)
                {
                    latestFigures[figures.Server] = figures;
                }

                break;
            case TestInfo info:
                var seen = new HashSet<BorderSegment>(info.Borders);
                var handOver = cellServer is { } before && before != info.CellServer && seen.SetEquals(borders);
                if (handOver)
                {
                    handOvers++;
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
        var next = new PlayerState(turn, BotWalk.At(pattern, index, walkFrom, (now - walkFromAt) * (cheats ? CheatSpeedFactor : 1)));
        measures?.Sent(w.PlayerId, next.State, now);
        return next;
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
    public BotRecord Record(DateTimeOffset now) => welcome is { } w
        ? new BotRecord(w.PlayerId, welcomedAt, leftAt ?? now, handOvers, PutBacks, cheats)
        : new BotRecord(0, startedAt, leftAt ?? now, 0, 0, cheats);

    /// <summary>A record as one JSON line: <c>{"player":…,"welcomedAt":"…Z","leftAt":"…Z","handOvers":…}</c>, times in UTC ISO-8601.</summary>
    public static string ToLine(BotRecord record)
    {
        ArgumentNullException.ThrowIfNull(record);
        return string.Create(
            CultureInfo.InvariantCulture,
            $$"""{"player":{{record.Player}},"welcomedAt":"{{Utc(record.WelcomedAt)}}","leftAt":"{{Utc(record.LeftAt)}}","handOvers":{{record.HandOvers}},"putBacks":{{record.PutBacks}},"cheater":{{(record.Cheater ? "true" : "false")}}}""");
    }

    /// <summary>Reads a line <see cref="ToLine"/> wrote. A line that is not one throws <see cref="FormatException"/>.</summary>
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
                root.TryGetProperty("cheater", out var cheater) && cheater.GetBoolean());
        }
        catch (Exception e) when (e is JsonException or KeyNotFoundException or InvalidOperationException)
        {
            throw new FormatException($"not a bot record line: {line}", e);
        }
    }

    private static string Utc(DateTimeOffset time) => time.UtcDateTime.ToString("O", CultureInfo.InvariantCulture);

    private static DateTimeOffset Time(JsonElement element) =>
        DateTimeOffset.TryParse(element.GetString(), CultureInfo.InvariantCulture, DateTimeStyles.AssumeUniversal | DateTimeStyles.AdjustToUniversal, out var time)
            ? time
            : throw new FormatException($"not a time: {element}");
}

/// <summary>The bots' own count, summed over the bots: payload bytes down and up, and the time connected.</summary>
public sealed record BotTotals(long BytesDown, long BytesUp, TimeSpan Connected);
