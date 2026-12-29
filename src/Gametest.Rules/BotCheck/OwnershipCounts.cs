using Gametest.Rules.Protocol;

namespace Gametest.Rules.BotCheck;

/// <summary>
/// One accepted write of a cell server's players, in the registry's ownership history: the server's claim from then on.
/// <paramref name="Fence"/> is the number the write came under, <paramref name="CurrentFence"/> the registry's number for
/// the server when it was taken, and <paramref name="Replaced"/> whether the registry had already marked the server
/// replaced when the write was taken. A replacement is a row with no players and <paramref name="Replaced"/> false: it is
/// the registry's own record, not a write from the server.
/// </summary>
public sealed record HistoryRow(long Seq, int Server, IReadOnlyList<int> Players, long Fence, long CurrentFence, DateTimeOffset WrittenAt, bool Replaced);

/// <summary>
/// A bot's own record: its player, from its <c>Welcome</c> to its leaving, the times the server put it back, and whether
/// it was the cheating bot. A bot never welcomed has player 0. <see cref="Carried"/> is the crates it carried when it
/// left, by its last <c>BackpackNow</c>, and <see cref="Crates"/> what it did with crates. Two records are equal when
/// every value is, the carried ids in order; <see cref="CarriedRecorded"/> is not compared.
/// </summary>
public sealed record BotRecord(int Player, DateTimeOffset WelcomedAt, DateTimeOffset LeftAt, int HandOvers, int PutBacks = 0, bool Cheater = false)
{
    /// <summary>The hand-overs the bot counted while its carried list was not empty; none by default.</summary>
    public int HandOversCarrying { get; init; }

    /// <summary>The ids of the crates the bot carried when it left; none by default.</summary>
    public IReadOnlyList<int> Carried { get; init; } = [];

    /// <summary>
    /// Whether the record says what the bot carried: true from a bot's tally and from a line with a <c>carried</c> field,
    /// false for an older line. It tells how the record was written, not what the bot did, so equality leaves it out.
    /// </summary>
    public bool CarriedRecorded { get; init; }

    /// <summary>The crate actions the bot sent and the refusals it got; none by default.</summary>
    public CrateCounts Crates { get; init; } = CrateCounts.None;

    /// <summary>The falls the bot logged, in order: gaps of more than a second between its world states; none by default.</summary>
    public IReadOnlyList<Fall> Falls { get; init; } = [];

    /// <summary>Whether the bot's line broke, by its own doing (<see cref="BotBreaks"/>): its next window has a record of its own.</summary>
    public bool Broke { get; init; }

    /// <summary>How the bot was when its line broke, in the record of the window that it came back in; null in every other.</summary>
    public BotDeparture? After { get; init; }

    /// <summary>The place of its <c>Welcome</c>, in the record of a window that it came back in.</summary>
    public State CameTo { get; init; }

    public bool Equals(BotRecord? other) =>
        other is not null
        && Player == other.Player
        && WelcomedAt == other.WelcomedAt
        && LeftAt == other.LeftAt
        && HandOvers == other.HandOvers
        && HandOversCarrying == other.HandOversCarrying
        && PutBacks == other.PutBacks
        && Cheater == other.Cheater
        && Carried.SequenceEqual(other.Carried)
        && Crates == other.Crates
        && Falls.SequenceEqual(other.Falls)
        && Broke == other.Broke
        && After == other.After
        && CameTo == other.CameTo;

    public override int GetHashCode() => HashCode.Combine(Player, WelcomedAt, LeftAt, HandOvers, PutBacks, Cheater, Crates, Falls.Count);
}

/// <summary>
/// A bot's crate actions: the <c>PickUp</c>, <c>GiveThing</c> and <c>PutDown</c> it sent, and the <c>BackpackNow</c>
/// refusals it got.
/// </summary>
public sealed record CrateCounts(int PickUps, int Gives, int PutDowns, int Refusals)
{
    /// <summary>No action sent and no refusal.</summary>
    public static readonly CrateCounts None = new(0, 0, 0, 0);
}

/// <summary>The bot check's three counts; each must be zero.</summary>
public sealed record Counts(int Twice, int Nowhere, int StaleWrites);

/// <summary>The bot check's three counts, computed from the ownership history and the bots' records.</summary>
public static class OwnershipCounts
{
    /// <summary>How long a connected player may be claimed by no server.</summary>
    public static readonly TimeSpan NowhereLimit = TimeSpan.FromSeconds(1);

    /// <summary>
    /// Replays the history in <c>Seq</c> order, keeping each server's latest claim.
    /// Twice: the players that, after some row, are in two or more claims.
    /// Nowhere: the welcomed bots' players that, from one second after the <c>Welcome</c> to the leaving, are in no claim
    /// for longer than <see cref="NowhereLimit"/>, measured in <c>WrittenAt</c> time.
    /// Stale writes: the rows whose fencing number is older than the registry's, or that were taken from a replaced server.
    /// Each player counts at most once in a count.
    /// </summary>
    public static Counts Count(IReadOnlyList<HistoryRow> history, IReadOnlyList<BotRecord> bots)
    {
        ArgumentNullException.ThrowIfNull(history);
        ArgumentNullException.ThrowIfNull(bots);
        var ordered = history.OrderBy(h => h.Seq).ToList();
        var (twice, changes) = Replay(ordered);
        var nowhere = bots
            .Where(b => b.Player != 0 && IsNowhere(changes.GetValueOrDefault(b.Player, []), b.WelcomedAt + NowhereLimit, b.LeftAt))
            .Select(b => b.Player)
            .Distinct()
            .Count();
        var stale = ordered.Count(h => h.Fence < h.CurrentFence || h.Replaced);
        return new Counts(twice, nowhere, stale);
    }

    /// <summary>The number of players ever claimed twice, and each player's changes between claimed and not, in order.</summary>
    private static (int Twice, Dictionary<int, List<(DateTimeOffset At, bool Claimed)>> Changes) Replay(List<HistoryRow> history)
    {
        var claims = new Dictionary<int, IReadOnlyList<int>>();
        var holders = new Dictionary<int, int>();
        var twice = new HashSet<int>();
        var changes = new Dictionary<int, List<(DateTimeOffset At, bool Claimed)>>();
        foreach (var row in history)
        {
            var before = claims.GetValueOrDefault(row.Server, []);
            var after = row.Players.Distinct().ToList();
            foreach (var player in before.Except(after))
            {
                if (--holders[player] == 0)
                {
                    Change(changes, player, row.WrittenAt, false);
                }
            }

            foreach (var player in after.Except(before))
            {
                var count = holders[player] = holders.GetValueOrDefault(player) + 1;
                if (count == 1)
                {
                    Change(changes, player, row.WrittenAt, true);
                }
            }

            claims[row.Server] = after;
            twice.UnionWith(after.Where(p => holders[p] >= 2));
        }

        return (twice.Count, changes);
    }

    private static void Change(Dictionary<int, List<(DateTimeOffset At, bool Claimed)>> changes, int player, DateTimeOffset at, bool claimed)
    {
        if (!changes.TryGetValue(player, out var list))
        {
            changes[player] = list = [];
        }

        list.Add((at, claimed));
    }

    /// <summary>Whether, between <paramref name="from"/> and <paramref name="to"/>, an unclaimed span is longer than the limit.</summary>
    private static bool IsNowhere(List<(DateTimeOffset At, bool Claimed)> changes, DateTimeOffset from, DateTimeOffset to)
    {
        var unclaimedSince = DateTimeOffset.MinValue;
        var claimed = false;
        foreach (var (at, nowClaimed) in changes)
        {
            if (nowClaimed && !claimed && IsLong(unclaimedSince, at, from, to))
            {
                return true;
            }

            if (!nowClaimed)
            {
                unclaimedSince = at;
            }

            claimed = nowClaimed;
        }

        return !claimed && IsLong(unclaimedSince, to, from, to);
    }

    private static bool IsLong(DateTimeOffset start, DateTimeOffset end, DateTimeOffset from, DateTimeOffset to)
    {
        var span = (end < to ? end : to) - (start > from ? start : from);
        return span > NowhereLimit;
    }
}
