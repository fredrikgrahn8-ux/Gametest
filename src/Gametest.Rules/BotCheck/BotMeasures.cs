using System.Globalization;
using Gametest.Rules.Protocol;

namespace Gametest.Rules.BotCheck;

/// <summary>
/// What a run of bots measures, from nothing but what each bot sends and receives, on one clock (all bots of a run
/// share one process). Measurement 4: the longest gap in world states around each hand-over. Measurement 6: every
/// gap of more than a second between two world states. Measurement 7: the time from a bot sending a state until
/// another bot sees exactly that state, apart for watchers on the same cell server and across the border. No bot has
/// a channel a player lacks.
/// </summary>
public sealed class BotMeasures
{
    /// <summary>A hand-over counts the gaps whose end is within this long of it, each side.</summary>
    public static readonly TimeSpan HandOverWindow = TimeSpan.FromSeconds(1);

    /// <summary>A gap longer than this between two world states is a fall.</summary>
    public static readonly TimeSpan FallGap = TimeSpan.FromSeconds(1);

    /// <summary>How long a sent state is remembered for sightings.</summary>
    public static readonly TimeSpan SentMemory = TimeSpan.FromSeconds(5);

    /// <summary>The ceiling of the bandwidth per client down, in kB/s (concept 16.5). Shown, not judged.</summary>
    private const int CeilingDownKilobytes = 30;

    /// <summary>The ceiling of the bandwidth per client up, in kB/s (concept 16.5). Shown, not judged.</summary>
    private const int CeilingUpKilobytes = 4;

    private readonly Dictionary<int, List<(State State, DateTimeOffset At)>> sent = [];
    private readonly Dictionary<int, int> servers = [];
    private readonly HashSet<int> lost = [];
    private readonly Dictionary<int, List<DateTimeOffset>> receipts = [];
    private readonly Dictionary<int, List<DateTimeOffset>> handOvers = [];
    // Per sender, so a send prunes only its own sender's entries: the work of one send is bounded by that sender's
    // sightings, not by every bot's (pruning them all on every send was roughly cubic in the number of bots).
    private readonly Dictionary<int, HashSet<(int Watcher, DateTimeOffset At)>> seen = [];
    private readonly List<TimeSpan> across = [];
    private readonly List<TimeSpan> sameServer = [];
    private readonly List<TimeSpan> openFalls = [];
    private bool finished;

    /// <summary>
    /// Whether any bot was told its cell server. Cell servers say so only when the preset shows the border; without
    /// it, measurements 4 and 7 have nothing to go by.
    /// </summary>
    public bool KnowsServers => servers.Count > 0;

    /// <summary>Player <paramref name="player"/> sent <paramref name="state"/> at <paramref name="at"/>.</summary>
    public void Sent(int player, State state, DateTimeOffset at)
    {
        if (!sent.TryGetValue(player, out var list))
        {
            list = [];
            sent[player] = list;
        }

        list.RemoveAll(s => at - s.At > SentMemory);
        list.Add((state, at));
        if (seen.TryGetValue(player, out var sightings))
        {
            sightings.RemoveWhere(x => at - x.At > SentMemory);
        }
    }

    /// <summary>Player <paramref name="player"/> was last told it is on cell server <paramref name="server"/>.</summary>
    public void OnServer(int player, int server) => servers[player] = server;

    /// <summary>Player <paramref name="player"/> went over a border at <paramref name="at"/>.</summary>
    public void HandOver(int player, DateTimeOffset at) => Of(handOvers, player).Add(at);

    /// <summary>Player <paramref name="watcher"/> received <paramref name="state"/> at <paramref name="at"/>.</summary>
    public void Received(int watcher, WorldState state, DateTimeOffset at)
    {
        ArgumentNullException.ThrowIfNull(state);
        Of(receipts, watcher).Add(at);
        foreach (var other in state.Others)
        {
            if (!sent.TryGetValue(other.PlayerId, out var list) || !servers.TryGetValue(watcher, out var mine)
                || !servers.TryGetValue(other.PlayerId, out var theirs))
            {
                continue;
            }

            // The latest matching send at or before the receipt, not older than the memory.
            DateTimeOffset? latest = null;
            foreach (var (s, sentAt) in list)
            {
                if (s == other.State && sentAt <= at && at - sentAt <= SentMemory && (latest is null || sentAt > latest))
                {
                    latest = sentAt;
                }
            }

            // A send is sighted once by each watcher: the first receipt is the delay.
            if (latest is { } from && SeenSet(other.PlayerId).Add((watcher, from)))
            {
                (mine == theirs ? sameServer : across).Add(at - from);
            }
        }
    }

    private HashSet<(int Watcher, DateTimeOffset At)> SeenSet(int sender)
    {
        if (!seen.TryGetValue(sender, out var set))
        {
            set = [];
            seen[sender] = set;
        }

        return set;
    }

    /// <summary>For each hand-over, the longest gap between world states that ends within <see cref="HandOverWindow"/> of it; none for a hand-over with no such gap.</summary>
    public IReadOnlyList<TimeSpan> HandOverGaps()
    {
        var gaps = new List<TimeSpan>();
        foreach (var (player, times) in handOvers)
        {
            var own = Gaps(player);
            foreach (var h in times)
            {
                TimeSpan? longest = null;
                foreach (var (end, gap) in own)
                {
                    if (end >= h - HandOverWindow && end <= h + HandOverWindow && (longest is null || gap > longest))
                    {
                        longest = gap;
                    }
                }

                if (longest is { } l)
                {
                    gaps.Add(l);
                }
            }
        }

        return gaps;
    }

    /// <summary>Every gap longer than <see cref="FallGap"/> between two world states one bot received.</summary>
    public IReadOnlyList<TimeSpan> FallGaps() =>
        [.. receipts.Keys.SelectMany(Gaps).Select(g => g.Gap).Where(g => g > FallGap), .. openFalls];

    /// <summary>
    /// The run ends at <paramref name="at"/>: a bot whose last world state is more than <see cref="FallGap"/> old is
    /// still in a fall, which counts as a gap up to <paramref name="at"/>. Only the first call counts.
    /// </summary>
    public void Finish(DateTimeOffset at)
    {
        if (finished)
        {
            return;
        }

        finished = true;
        foreach (var times in receipts.Values)
        {
            if (times.Count > 0 && at - times[^1] > FallGap)
            {
                openFalls.Add(at - times[^1]);
            }
        }
    }

    /// <summary>The delays of sightings between bots on different cell servers.</summary>
    public IReadOnlyList<TimeSpan> AcrossSightings() => across;

    /// <summary>The delays of sightings between bots on the same cell server.</summary>
    public IReadOnlyList<TimeSpan> SameServerSightings() => sameServer;

    /// <summary>The bot <paramref name="player"/> was lost after its welcome: it is not on a server at the end.</summary>
    public void Lost(int player) => lost.Add(player);

    /// <summary>How many bots each cell server last told them they were on, keyed by the server; bots lost are not counted.</summary>
    public IReadOnlyDictionary<int, int> BotsPerServer() =>
        servers.Where(pair => !lost.Contains(pair.Key)).GroupBy(pair => pair.Value).ToDictionary(g => g.Key, g => g.Count());

    /// <summary>The three measurement lines, 4, 6 and 7, in order.</summary>
    public IReadOnlyList<string> Lines()
    {
        var hand = Sorted(HandOverGaps());
        var fall = Sorted(FallGaps());
        var across7 = Sorted(across);
        var same7 = Sorted(sameServer);
        return
        [
            hand.Count == 0
                ? "measurement 4, hand-over: no hand-overs"
                : Text($"measurement 4, hand-over: {hand.Count} hand-overs; longest gap in world states: median {Ms(Rank(hand, 50))} ms, 95th percentile {Ms(Rank(hand, 95))} ms, longest {Ms(hand[^1])} ms"),
            fall.Count == 0
                ? "measurement 6, from a fall to playable: no bot went more than 1 s without world states"
                : Text($"measurement 6, from a fall to playable: {fall.Count} gaps over 1 s; median {Ms(Rank(fall, 50))} ms, longest {Ms(fall[^1])} ms"),
            Text($"measurement 7, shadows: across the border {Half(across7)}; on the same server {Half(same7)}"),
        ];
    }

    /// <summary>
    /// Measurement 1, the load: the line the owner reads and, when the bots' own count differs by more than 10 % from the
    /// cell server's in either direction (down or up), a second line with it. <paramref name="botsPerServer"/> is how many
    /// bots ended on each server; the server shown is the one with the most (the lowest number on a tie), and its latest
    /// <see cref="ServerFigures"/> are used. Without a server count (the preset does not show the border) the server with
    /// the most clients in its figures stands in. With no figures at all there is the one line saying so. The bots' own
    /// count is the payload bytes of the bots divided by the time they were connected, which the bots count from their
    /// <c>Welcome</c> while their bytes also include what came before it, so it is a little high; the line is
    /// informational. The turn median, 99th percentile, longest turn and longest GC pause are the run's, from the
    /// <c>Run</c> fields of the figures (turns with a player present, the whole run); the bandwidth is the last window's mean
    /// per client. The cell server's down figure is the bytes it offered to the gateway, not the bytes delivered to
    /// the players: a message the gateway cannot send (one too big for a packet) is counted there and never arrives, so
    /// read it with <see cref="ReceivedLine"/>. Numbers are in the invariant culture.
    /// </summary>
    public static IReadOnlyList<string> MeasurementOne(
        IReadOnlyDictionary<int, ServerFigures> latest,
        IReadOnlyDictionary<int, int> botsPerServer,
        long bytesDown,
        long bytesUp,
        TimeSpan connected)
    {
        ArgumentNullException.ThrowIfNull(latest);
        ArgumentNullException.ThrowIfNull(botsPerServer);
        if (latest.Count == 0)
        {
            return ["measurement 1: no figures from the cell servers"];
        }

        var counted = botsPerServer
            .Where(pair => latest.ContainsKey(pair.Key))
            .OrderByDescending(pair => pair.Value)
            .ThenBy(pair => pair.Key)
            .ToList();
        var chosen = counted.Count > 0
            ? (Server: counted[0].Key, Bots: counted[0].Value)
            : latest.Values.OrderByDescending(f => f.Clients).ThenBy(f => f.Server).Select(f => (f.Server, Bots: f.Clients)).First();
        var figures = latest[chosen.Server];
        var lines = new List<string>
        {
            Text($"measurement 1: {chosen.Bots} bots on cell server {chosen.Server}, turn median {Ms1(figures.RunMedianTurnMicros)} ms, p99 {Ms1(figures.RunP99TurnMicros)} ms, longest {Ms1(figures.RunLongestTurnMicros)} ms (a turn is 100 ms); longest GC pause {Ms1(figures.RunLongestGcPauseMicros)} ms; per client down {Kb1(figures.DownBytesPerClientPerSecond)} kB/s (ceiling {CeilingDownKilobytes}), up {Kb1(figures.UpBytesPerClientPerSecond)} kB/s (ceiling {CeilingUpKilobytes})"),
        };
        if (connected > TimeSpan.Zero)
        {
            var seconds = connected.TotalSeconds;
            var down = bytesDown / seconds;
            var up = bytesUp / seconds;
            if (Differs(down, figures.DownBytesPerClientPerSecond) || Differs(up, figures.UpBytesPerClientPerSecond))
            {
                lines.Add(Text($"measurement 1, the bots' own count: per client down {Kb1(down)} kB/s, up {Kb1(up)} kB/s"));
            }
        }

        return lines;
    }

    /// <summary>
    /// The line that follows measurement 1, always: how many world states a second each bot got, of the 10 a second sent,
    /// as the mean over the bots of their count over their connected time from the <c>Welcome</c>. Bots never connected
    /// count as 0.
    /// </summary>
    public static string ReceivedLine(IReadOnlyList<(int WorldStates, TimeSpan Connected)> bots)
    {
        ArgumentNullException.ThrowIfNull(bots);
        var rate = bots.Count == 0
            ? 0.0
            : bots.Sum(b => b.Connected > TimeSpan.Zero ? b.WorldStates / b.Connected.TotalSeconds : 0.0) / bots.Count;
        return Text($"measurement 1, received: each bot got {rate.ToString("F1", CultureInfo.InvariantCulture)} world states a second of 10");
    }

    // More than 10 % from the server's figure, either way; any difference from a server figure of zero counts.
    private static bool Differs(double own, double server) => Math.Abs(own - server) * 10 > server;

    private static string Ms1(double micros) => (micros / 1000).ToString("F1", CultureInfo.InvariantCulture);

    private static string Kb1(double bytesPerSecond) => (bytesPerSecond / 1000).ToString("F1", CultureInfo.InvariantCulture);

    private static string Half(List<TimeSpan> sorted) => sorted.Count == 0
        ? "no sightings"
        : Text($"{sorted.Count} sightings, median {Ms(Rank(sorted, 50))} ms, 95th percentile {Ms(Rank(sorted, 95))} ms");

    private static string Text(FormattableString text) => FormattableString.Invariant(text);

    private static long Ms(TimeSpan time) => (long)time.TotalMilliseconds;

    private static List<TimeSpan> Sorted(IReadOnlyList<TimeSpan> samples)
    {
        var list = new List<TimeSpan>(samples);
        list.Sort();
        return list;
    }

    /// <summary>The nearest-rank percentile: the element at index ⌈p·n⌉ − 1 of the sorted list, in whole arithmetic.</summary>
    private static TimeSpan Rank(List<TimeSpan> sorted, int percent) => sorted[(((percent * sorted.Count) + 99) / 100) - 1];

    private static List<DateTimeOffset> Of(Dictionary<int, List<DateTimeOffset>> map, int player)
    {
        if (!map.TryGetValue(player, out var list))
        {
            list = [];
            map[player] = list;
        }

        return list;
    }

    /// <summary>The gaps between one bot's consecutive receipts, each with the time it ended.</summary>
    private List<(DateTimeOffset End, TimeSpan Gap)> Gaps(int player)
    {
        var gaps = new List<(DateTimeOffset, TimeSpan)>();
        if (receipts.TryGetValue(player, out var times))
        {
            for (var i = 1; i < times.Count; i++)
            {
                gaps.Add((times[i], times[i] - times[i - 1]));
            }
        }

        return gaps;
    }
}
