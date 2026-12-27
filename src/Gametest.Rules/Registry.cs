using Gametest.Rules.Protocol;

namespace Gametest.Rules;

/// <summary>
/// The ownership registry's decisions: who has which fencing number, whether a report is accepted, and when a
/// silent server's cells go to the survivor; and, by the cell manager, how the cells follow the load. Pure and
/// single-threaded; time and fencing numbers are arguments.
/// </summary>
public sealed class Registry(Partition start, CellManagerSettings settings)
{
    public static readonly TimeSpan ReplaceAfter = TimeSpan.FromSeconds(3);

    private readonly SortedDictionary<int, Entry> entries = [];
    private readonly Partition start = start ?? throw new ArgumentNullException(nameof(start));
    private readonly CellManager manager = new(settings);
    private long version = 1;

    // When the map last changed; loads reported up to then are not used.
    private DateTimeOffset? changedAt;

    public Partition Partition { get; private set; } = start;

    /// <summary>The change the last <see cref="Manage"/> that changed something applied; null before the first.</summary>
    public ManagedChange? LastChange { get; private set; }

    public PartitionMap Map => Partition.ToMap(version, [.. entries.Select(e => e.Value.Fence)]);

    /// <summary>A server starts, or starts again: it gets the number and counts as alive from <paramref name="now"/>.</summary>
    public PartitionChanged Register(int server, long fence, DateTimeOffset now)
    {
        entries[server] = new Entry(new ServerFence(server, fence, fence, false), now);
        Changed(now);
        Move[] moves = Partition.CellsOf(server) > 0 ? [new Move(server, server)] : [];
        return new PartitionChanged(Map, moves);
    }

    /// <summary>The verdict on a report under <paramref name="fence"/>, with no players and no loads.</summary>
    public Verdict Report(int server, long fence, DateTimeOffset now) => Report(server, fence, 0, [], now);

    /// <summary>
    /// The verdict on a report under <paramref name="fence"/>. An accepted report keeps the server alive, and so does a stale
    /// one: that is the same instance, not yet told its new number. Only an accepted report's count of players and its loads
    /// per leaf are kept, in place of the server's earlier ones.
    /// </summary>
    public Verdict Report(int server, long fence, int players, IReadOnlyList<CellLoad> loads, DateTimeOffset now)
    {
        ArgumentNullException.ThrowIfNull(loads);
        if (!entries.TryGetValue(server, out var entry))
        {
            return Verdict.Replaced;
        }

        if (Fencing.AcceptsWrite(entry.Fence, fence))
        {
            entry.LastReport = now;
            entry.AliveAt = now;
            entry.Load = new ServerLoad(
                players,
                loads.GroupBy(l => new CellKey(l.Level, l.X, l.Z)).ToDictionary(g => g.Key, g => g.Sum(l => l.Players)));
            return Verdict.Accepted;
        }

        if (entry.Fence.Replaced || fence < entry.Fence.Registered)
        {
            return Verdict.Replaced;
        }

        entry.AliveAt = now;
        return Verdict.Stale;
    }

    /// <summary>A registered server is given its number only now, after a wait: it could not report before, and counts as alive from <paramref name="now"/>.</summary>
    public void Told(int server, DateTimeOffset now)
    {
        if (entries.TryGetValue(server, out var entry))
        {
            entry.AliveAt = now;
        }
    }

    /// <summary>
    /// Gives the cells of one silent server to the live server with the fewest cells, under a new number.
    /// Null when no server is silent, or none is live.
    /// </summary>
    public PartitionChanged? ReplaceSilent(DateTimeOffset now, Func<long> nextFence)
    {
        ArgumentNullException.ThrowIfNull(nextFence);
        var silent = entries.Values.FirstOrDefault(e =>
            !e.Fence.Replaced && Partition.CellsOf(e.Fence.Server) > 0 && now - e.AliveAt > ReplaceAfter);
        var survivor = entries.Values
            .Where(e => IsLive(e, now))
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
        Changed(now);
        return new PartitionChanged(Map, [new Move(silent.Fence.Server, survivor.Fence.Server)]);
    }

    /// <summary>
    /// Asks the cell manager for one change and applies it. A move or a drift, of a leaf or of the default area, gives
    /// both servers new numbers, the giver's first; a split or a merge only raises the version. Null when nothing is to
    /// change. The change lists no Move: the gateway reads a Move as "route every player of From to To", while the
    /// players of a moved leaf are handed over one by one by the cell servers' own hand-over.
    /// </summary>
    public PartitionChanged? Manage(DateTimeOffset now, Func<long> nextFence)
    {
        ArgumentNullException.ThrowIfNull(nextFence);
        var live = entries.Values.Where(e => IsLive(e, now)).ToList();
        var loads = live
            .Where(e => changedAt is not { } changed || e.LastReport > changed)
            .ToDictionary(e => e.Fence.Server, e => e.Load);
        var change = manager.Decide(Partition, start, loads, live.Select(e => e.Fence.Server).ToHashSet(), now);
        if (change is null)
        {
            return null;
        }

        var giver = change.Kind switch
        {
            CellChangeKind.DefaultDrift => Partition.DefaultOwner,
            CellChangeKind.Move or CellChangeKind.Drift => Partition.Leaves[change.Key],
            _ => change.To,
        };
        LastChange = new ManagedChange(change, giver, CellManager.AreaLoad(Partition, loads, giver), CellManager.AreaLoad(Partition, loads, change.To));
        switch (change.Kind)
        {
            case CellChangeKind.Split:
                Partition = Partition.Split(change.Key);
                break;
            case CellChangeKind.Merge:
                Partition = Partition.Merge(change.Key);
                break;
            default:
                Partition = change.Kind == CellChangeKind.DefaultDrift
                    ? new Partition(Partition.Leaves, change.To)
                    : Partition.Move(change.Key, change.To);
                foreach (var server in new[] { giver, change.To })
                {
                    if (entries.TryGetValue(server, out var entry))
                    {
                        entry.Fence = entry.Fence with { Current = nextFence() };
                    }
                }

                break;
        }

        Changed(now);
        return new PartitionChanged(Map, []);
    }

    private static bool IsLive(Entry entry, DateTimeOffset now) => !entry.Fence.Replaced && now - entry.AliveAt <= ReplaceAfter;

    private void Changed(DateTimeOffset now)
    {
        version++;
        changedAt = now;
    }

    private sealed class Entry(ServerFence fence, DateTimeOffset lastReport)
    {
        public ServerFence Fence { get; set; } = fence;

        /// <summary>The latest accepted report, or the registration before the first.</summary>
        public DateTimeOffset LastReport { get; set; } = lastReport;

        /// <summary>The latest sign that the server runs: a report, stale ones too, or that it was given its number.</summary>
        public DateTimeOffset AliveAt { get; set; } = lastReport;

        /// <summary>The players of the latest accepted report, in all and per leaf; none before the first.</summary>
        public ServerLoad Load { get; set; } = new(0, new Dictionary<CellKey, int>());
    }
}

/// <summary>
/// A change the registry applied for the cell manager: for a move or a drift, <paramref name="From"/> is the giver, and
/// <paramref name="FromPlayers"/> and <paramref name="ToPlayers"/> are the two servers' loads as the cell manager read them:
/// the players standing in each one's area.
/// </summary>
public sealed record ManagedChange(CellChange Change, int From, int FromPlayers, int ToPlayers)
{
    /// <summary>One line for the service host's log.</summary>
    public string Describe()
    {
        ArgumentNullException.ThrowIfNull(Change);
        var cell = FormattableString.Invariant($"cell {Change.Key.Level}/{Change.Key.X}/{Change.Key.Z}");
        return Change.Kind switch
        {
            CellChangeKind.Split => $"split {cell}",
            CellChangeKind.Merge => $"merged {cell}",
            CellChangeKind.Move => FormattableString.Invariant(
                $"moved {cell} from cell server {From} to {Change.To} (load {FromPlayers} against {ToPlayers})"),
            CellChangeKind.Drift => FormattableString.Invariant($"{cell} drifts back to cell server {Change.To}"),
            _ => FormattableString.Invariant($"the default area drifts back to cell server {Change.To}"),
        };
    }
}
