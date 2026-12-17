using Gametest.Rules.Protocol;

namespace Gametest.Rules;

/// <summary>
/// The ownership registry's decisions: who has which fencing number, whether a report is accepted, and when a
/// silent server's cells go to the survivor. Pure and single-threaded; time and fencing numbers are arguments.
/// </summary>
public sealed class Registry(Partition start)
{
    public static readonly TimeSpan ReplaceAfter = TimeSpan.FromSeconds(3);

    private readonly SortedDictionary<int, Entry> entries = [];
    private long version = 1;

    public Partition Partition { get; private set; } = start ?? throw new ArgumentNullException(nameof(start));

    public PartitionMap Map => Partition.ToMap(version, [.. entries.Select(e => e.Value.Fence)]);

    /// <summary>A server starts, or starts again: it gets the number and counts as alive from <paramref name="now"/>.</summary>
    public PartitionChanged Register(int server, long fence, DateTimeOffset now)
    {
        entries[server] = new Entry(new ServerFence(server, fence, fence, false), now);
        version++;
        Move[] moves = Partition.CellsOf(server) > 0 ? [new Move(server, server)] : [];
        return new PartitionChanged(Map, moves);
    }

    /// <summary>The verdict on a report under <paramref name="fence"/>; only an accepted report keeps the server alive.</summary>
    public Verdict Report(int server, long fence, DateTimeOffset now)
    {
        if (!entries.TryGetValue(server, out var entry))
        {
            return Verdict.Replaced;
        }

        if (Fencing.AcceptsWrite(entry.Fence, fence))
        {
            entry.LastReport = now;
            return Verdict.Accepted;
        }

        return !entry.Fence.Replaced && fence >= entry.Fence.Registered ? Verdict.Stale : Verdict.Replaced;
    }

    /// <summary>
    /// Gives the cells of one silent server to the live server with the fewest cells, under a new number.
    /// Null when no server is silent, or none is live.
    /// </summary>
    public PartitionChanged? ReplaceSilent(DateTimeOffset now, Func<long> nextFence)
    {
        ArgumentNullException.ThrowIfNull(nextFence);
        var silent = entries.Values.FirstOrDefault(e =>
            !e.Fence.Replaced && Partition.CellsOf(e.Fence.Server) > 0 && now - e.LastReport > ReplaceAfter);
        var survivor = entries.Values
            .Where(e => !e.Fence.Replaced && now - e.LastReport <= ReplaceAfter)
            .OrderBy(e => Partition.CellsOf(e.Fence.Server))
            .ThenBy(e => e.Fence.Server)
            .FirstOrDefault();
        if (silent is null || survivor is null)
        {
            return null;
        }

        Partition = Partition.Reassign(silent.Fence.Server, survivor.Fence.Server);
        silent.Fence = silent.Fence with { Replaced = true };
        survivor.Fence = survivor.Fence with { Current = nextFence() };
        version++;
        return new PartitionChanged(Map, [new Move(silent.Fence.Server, survivor.Fence.Server)]);
    }

    private sealed class Entry(ServerFence fence, DateTimeOffset lastReport)
    {
        public ServerFence Fence { get; set; } = fence;

        public DateTimeOffset LastReport { get; set; } = lastReport;
    }
}
