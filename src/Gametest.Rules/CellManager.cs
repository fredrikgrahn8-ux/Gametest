namespace Gametest.Rules;

public enum CellChangeKind
{
    Split = 0,
    Merge = 1,
    Move = 2,
    Drift = 3,
}

/// <summary>
/// One change to the partition: a split of the leaf <paramref name="Key"/>, a merge of the four children of
/// <paramref name="Key"/>, or a move or drift of the leaf <paramref name="Key"/> to <paramref name="To"/>. For a split
/// or a merge, <paramref name="To"/> is the owner the leaves already have.
/// </summary>
public sealed record CellChange(CellChangeKind Kind, CellKey Key, int To);

/// <summary>
/// The cell manager's decision: at most one change to the partition per call. Pure apart from one thing it keeps, the
/// time of the last move or drift, which sets the pace.
/// </summary>
public sealed class CellManager(CellManagerSettings settings)
{
    private readonly CellManagerSettings settings = settings ?? throw new ArgumentNullException(nameof(settings));

    private DateTimeOffset? lastMove;

    /// <summary>
    /// The next change, or null. <paramref name="loads"/> holds, for each server that has reported since the map's last
    /// change, its players per leaf: an entry whose key is not a leaf of <paramref name="now"/> is ignored, and a leaf with
    /// no entry from its owner is unknown, and is neither merged nor moved. Moves and drifts wait until every live server
    /// has reported.
    /// </summary>
    public CellChange? Decide(
        Partition now,
        Partition start,
        IReadOnlyDictionary<int, IReadOnlyDictionary<CellKey, int>> loads,
        IReadOnlySet<int> live,
        DateTimeOffset at)
    {
        ArgumentNullException.ThrowIfNull(now);
        ArgumentNullException.ThrowIfNull(start);
        ArgumentNullException.ThrowIfNull(loads);
        ArgumentNullException.ThrowIfNull(live);
        var view = new LoadView(now, loads);
        var change = SplitOf(now, view) ?? MergeOf(now, view);
        if (change is not null)
        {
            return change;
        }

        if ((lastMove is { } last && at - last < settings.Pace) || !live.All(loads.ContainsKey))
        {
            return null;
        }

        change = MoveOf(now, view, live) ?? DriftOf(now, start, view, live);
        if (change is not null)
        {
            lastMove = at;
        }

        return change;
    }

    private CellChange? SplitOf(Partition now, LoadView view) => now.Leaves
        .Where(l => l.Key.Level < CellKey.DeepestLevel && view.Players(l.Key) > settings.SplitAbove)
        .OrderByDescending(l => view.Players(l.Key))
        .ThenBy(l => l.Key.Level).ThenBy(l => l.Key.X).ThenBy(l => l.Key.Z)
        .Select(l => new CellChange(CellChangeKind.Split, l.Key, l.Value))
        .FirstOrDefault();

    private CellChange? MergeOf(Partition now, LoadView view) => now.Leaves.Keys
        .Where(l => l.Level > 0)
        .Select(l => l.Parent)
        .Distinct()
        .Where(parent =>
        {
            var children = parent.Children;
            return children.All(c => now.Leaves.TryGetValue(c, out var o) && o == now.Leaves[children[0]] && view.IsKnown(c))
                && children.Sum(view.Players) <= settings.MergeAtMost;
        })
        .OrderByDescending(p => p.Level).ThenBy(p => p.X).ThenBy(p => p.Z)
        .Select(p => new CellChange(CellChangeKind.Merge, p, now.Leaves[p.Children[0]]))
        .FirstOrDefault();

    /// <summary>
    /// A giver over the ceiling gives one leaf at its edge to the live neighbour with the fewest players: the leaf with
    /// the most players that keeps the giver at or above the receiver (G - l >= R + l) and the giver contiguous.
    /// </summary>
    private CellChange? MoveOf(Partition now, LoadView view, IReadOnlySet<int> live)
    {
        var givers = live.Where(s => view.Total(s) > settings.ServerCeiling).OrderByDescending(view.Total).ThenBy(s => s);
        foreach (var giver in givers)
        {
            var receiver = live
                .Where(n => n != giver && now.EdgeLeaves(giver, n).Count > 0)
                .OrderBy(view.Total).ThenBy(n => n)
                .Cast<int?>()
                .FirstOrDefault();
            if (receiver is not { } to)
            {
                continue;
            }

            var g = view.Total(giver);
            var r = view.Total(to);
            var candidates = now.EdgeLeaves(giver, to)
                .Where(view.IsKnown)
                .Select(l => (Key: l, Players: view.Players(l)))
                .Where(l => l.Players > 0 && g - l.Players >= r + l.Players)
                .OrderByDescending(l => l.Players);
            foreach (var (key, _) in candidates)
            {
                if (now.Move(key, to).IsContiguous(giver))
                {
                    return new CellChange(CellChangeKind.Move, key, to);
                }
            }
        }

        return null;
    }

    /// <summary>
    /// When every live server is at the floor or under, the leaf nearest a border of the start whose owner differs from
    /// the start's owner at its centre goes back to that owner, when it is live and the giver stays contiguous.
    /// </summary>
    private CellChange? DriftOf(Partition now, Partition start, LoadView view, IReadOnlySet<int> live)
    {
        if (live.Any(s => view.Total(s) > settings.ServerFloor))
        {
            return null;
        }

        var borders = start.Borders();
        return now.Leaves
            .Select(l => (Key: l.Key, Owner: l.Value, Home: start.OwnerOf(CentreX(l.Key), CentreZ(l.Key))))
            .Where(l => l.Home != l.Owner && live.Contains(l.Home))
            .OrderBy(l => Distance(l.Key, borders))
            .ThenBy(l => l.Key.Level).ThenBy(l => l.Key.X).ThenBy(l => l.Key.Z)
            .Where(l => now.Move(l.Key, l.Home).IsContiguous(l.Owner))
            .Select(l => new CellChange(CellChangeKind.Drift, l.Key, l.Home))
            .FirstOrDefault();
    }

    private static int CentreX(CellKey leaf) => leaf.X0Cm + (leaf.SizeCm / 2);

    private static int CentreZ(CellKey leaf) => leaf.Z0Cm + (leaf.SizeCm / 2);

    /// <summary>From the leaf's centre to the nearest segment; with no border, every leaf is equally far.</summary>
    private static double Distance(CellKey leaf, IReadOnlyList<BorderSegment> borders)
    {
        double x = CentreX(leaf);
        double z = CentreZ(leaf);
        return borders.Count == 0
            ? 0
            : borders.Min(b =>
            {
                var dx = Math.Max(Math.Max(Math.Min(b.X1Cm, b.X2Cm) - x, 0), x - Math.Max(b.X1Cm, b.X2Cm));
                var dz = Math.Max(Math.Max(Math.Min(b.Z1Cm, b.Z2Cm) - z, 0), z - Math.Max(b.Z1Cm, b.Z2Cm));
                return Math.Sqrt((dx * dx) + (dz * dz));
            });
    }

    /// <summary>The loads read against the partition now: only entries for its leaves count.</summary>
    private sealed class LoadView(Partition now, IReadOnlyDictionary<int, IReadOnlyDictionary<CellKey, int>> loads)
    {
        /// <summary>The players in the leaf, as all servers report them.</summary>
        public int Players(CellKey leaf) => loads.Values.Sum(l => l.TryGetValue(leaf, out var n) ? n : 0);

        /// <summary>The leaf's owner reported it since the map last changed.</summary>
        public bool IsKnown(CellKey leaf) =>
            now.Leaves.TryGetValue(leaf, out var owner) && loads.TryGetValue(owner, out var own) && own.ContainsKey(leaf);

        /// <summary>The server's players in the leaves of the partition now; 0 when it has not reported.</summary>
        public int Total(int server) =>
            loads.TryGetValue(server, out var own) ? own.Where(l => now.Leaves.ContainsKey(l.Key)).Sum(l => l.Value) : 0;
    }
}
