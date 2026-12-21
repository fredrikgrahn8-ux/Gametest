namespace Gametest.Rules.BotCheck;

/// <summary>
/// One fall, as a bot saw it: a gap of more than <see cref="BotMeasures.FallGap"/> between two world states, from
/// <paramref name="From"/>, <paramref name="Ms"/> long, on cell server <paramref name="Server"/>, with the crates carried
/// <paramref name="Before"/> and <paramref name="After"/> it, and whether the cell server <paramref name="Told"/> the
/// bot what it carried after it. Two falls are equal when every value is, the lists in order.
/// </summary>
public sealed record Fall(DateTimeOffset From, int Ms, int Server, IReadOnlyList<int> Before, IReadOnlyList<int> After, bool Told)
{
    public bool Equals(Fall? other) =>
        other is not null
        && From == other.From
        && Ms == other.Ms
        && Server == other.Server
        && Before.SequenceEqual(other.Before)
        && After.SequenceEqual(other.After)
        && Told == other.Told;

    public override int GetHashCode() => HashCode.Combine(From, Ms, Server, Before.Count, After.Count, Told);
}

/// <summary>
/// One bot's log of its falls. A fall is a gap of more than <see cref="BotMeasures.FallGap"/> between two
/// <see cref="WorldState"/> calls; it settles <see cref="SettleAfter"/> after the gap's end, when what the bot carries is
/// read as <see cref="Fall.After"/>.
/// </summary>
public sealed class FallLog
{
    /// <summary>How long after a fall's end its carried list is read, and a backpack told in that time counts.</summary>
    public static readonly TimeSpan SettleAfter = TimeSpan.FromSeconds(3);

    /// <summary>
    /// How long before the world state that ends a gap a backpack may arrive and still count as told after the fall.
    /// After a takeover the cell server only marks the backpack message reliable. LiteNetLib in the gateway keeps reliable
    /// and unreliable messages in separate queues, so the backpack can arrive a moment before the first world state
    /// although it was sent after the fall. 250 ms is about two cell server turns of 100 ms. For gaps between 1000 and
    /// 1250 ms the slack is effectively shorter, because a backpack counts only if it arrives more than 1 s after the
    /// last world state; this is deliberate, it keeps a backpack sent just before the fault from counting.
    /// </summary>
    public static readonly TimeSpan TellSlack = TimeSpan.FromMilliseconds(250);

    private sealed class Pending(DateTimeOffset from, DateTimeOffset end, int ms, int server, IReadOnlyList<int> before)
    {
        public DateTimeOffset From { get; } = from;

        public DateTimeOffset End { get; } = end;

        public int Ms { get; } = ms;

        public int Server { get; } = server;

        public IReadOnlyList<int> Before { get; } = before;

        public IReadOnlyList<int> After { get; set; } = [];

        public bool Told { get; set; }

        public bool Settled { get; set; }

        public Fall ToFall() => new(From, Ms, Server, Before, After, Told);
    }

    private readonly List<Pending> pending = [];
    private int server;
    private IReadOnlyList<int> carried = [];
    private DateTimeOffset? lastState;
    private DateTimeOffset? backpackInGap;
    private int serverAtLast;
    private IReadOnlyList<int> carriedAtLast = [];

    /// <summary>The cell server the bot is on now.</summary>
    public void Server(int server) => this.server = server;

    /// <summary>The bot is told at <paramref name="at"/> that it carries <paramref name="carried"/>.</summary>
    public void Backpack(IReadOnlyList<int> carried, DateTimeOffset at)
    {
        ArgumentNullException.ThrowIfNull(carried);
        Settle(at);
        foreach (var fall in pending.Where(f => !f.Settled && at > f.End))
        {
            fall.Told = true;
        }

        if (lastState is { } last && at - last > BotMeasures.FallGap)
        {
            backpackInGap = at;
        }

        this.carried = [.. carried];
    }

    /// <summary>The bot took a world state at <paramref name="at"/>.</summary>
    public void WorldState(DateTimeOffset at)
    {
        Settle(at);
        if (lastState is { } last && at - last > BotMeasures.FallGap)
        {
            pending.Add(new Pending(last, at, (int)(at - last).TotalMilliseconds, serverAtLast, carriedAtLast)
            {
                Told = backpackInGap is { } told && at - told <= TellSlack,
            });
        }

        backpackInGap = null;

        lastState = at;
        serverAtLast = server;
        carriedAtLast = carried;
    }

    /// <summary>Time has come to <paramref name="at"/>, by any message.</summary>
    public void Tick(DateTimeOffset at) => Settle(at);

    /// <summary>
    /// The falls at <paramref name="now"/>, in order: settled ones, ones not yet due as they stand, and a fall still open
    /// (the last world state more than <see cref="BotMeasures.FallGap"/> old) up to <paramref name="now"/>.
    /// </summary>
    public IReadOnlyList<Fall> Falls(DateTimeOffset now)
    {
        Settle(now);
        var falls = pending.Select(f => f.Settled ? f.ToFall() : new Fall(f.From, f.Ms, f.Server, f.Before, carried, f.Told)).ToList();
        if (lastState is { } last && now - last > BotMeasures.FallGap)
        {
            falls.Add(new Fall(last, (int)(now - last).TotalMilliseconds, serverAtLast, carriedAtLast, carried, false));
        }

        return falls;
    }

    private void Settle(DateTimeOffset at)
    {
        foreach (var fall in pending.Where(f => !f.Settled && at >= f.End + SettleAfter))
        {
            fall.After = carried;
            fall.Settled = true;
        }
    }
}
