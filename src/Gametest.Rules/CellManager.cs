namespace Gametest.Rules;

public enum CellChangeKind
{
    Split = 0,
    Merge = 1,
    Move = 2,
    Drift = 3,
    DefaultDrift = 4,
}

/// <summary>
/// One change to the partition: a split of the leaf <paramref name="Key"/>, a merge of the four children of
/// <paramref name="Key"/>, a move or drift of the leaf <paramref name="Key"/> to <paramref name="To"/>, or a drift of the
/// default area (every point no leaf holds) to <paramref name="To"/>, where <paramref name="Key"/> means nothing. For a
/// split or a merge, <paramref name="To"/> is the owner the leaves already have.
/// </summary>
public sealed record CellChange(CellChangeKind Kind, CellKey Key, int To);

/// <summary>
/// What a server reported since the map's last change: all its players, and its players per leaf. Players in the
/// default area count in <paramref name="Players"/> but have no leaf.
/// </summary>
public sealed record ServerLoad(int Players, IReadOnlyDictionary<CellKey, int> Leaves);

/// <summary>
/// The cell manager's decision: at most one change to the partition per call. Pure apart from what it keeps between
/// calls: the time of the last move or drift, which sets the pace, and since when each quiet group of siblings has
/// been quiet.
/// </summary>
public sealed class CellManager(CellManagerSettings settings)
{
    private readonly CellManagerSettings settings = settings ?? throw new ArgumentNullException(nameof(settings));

    private readonly Dictionary<CellKey, DateTimeOffset> quietSince = [];

    private DateTimeOffset? lastMove;

    /// <summary>
    /// The next change, or null. <paramref name="loads"/> holds what each server reported since the map's last change:
    /// a leaf entry whose key is not a leaf of <paramref name="now"/> is ignored, and a leaf with no entry from its owner
    /// is unknown, and is neither merged nor moved. Moves and drifts wait until every live server has reported.
    /// </summary>
    public CellChange? Decide(
        Partition now,
        Partition start,
        IReadOnlyDictionary<int, ServerLoad> loads,
        IReadOnlySet<int> live,
        DateTimeOffset at)
    {
        ArgumentNullException.ThrowIfNull(now);
        ArgumentNullException.ThrowIfNull(start);
        ArgumentNullException.ThrowIfNull(loads);
        ArgumentNullException.ThrowIfNull(live);
        var view = new LoadView(now, loads);
        var mergeable = TrackQuiet(now, view, at);
        var change = SplitOf(now, view) ?? MergeOf(now, mergeable);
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

    /// <summary>
    /// A server's load for the move and drift rules: the players standing in its area (its leaves, and the default area
    /// when it holds it), whoever holds them. That is all it reported, less its players in other servers' leaves (held
    /// there by inertia), plus the other servers' players in its own leaves. 0 when no one reported.
    /// </summary>
    public static int AreaLoad(Partition now, IReadOnlyDictionary<int, ServerLoad> loads, int server)
    {
        ArgumentNullException.ThrowIfNull(now);
        ArgumentNullException.ThrowIfNull(loads);
        var total = 0;
        foreach (var (reporter, load) in loads)
        {
            total += reporter == server
                ? load.Players - load.Leaves.Where(l => now.Leaves.TryGetValue(l.Key, out var o) && o != server).Sum(l => l.Value)
                : load.Leaves.Where(l => now.Leaves.TryGetValue(l.Key, out var o) && o == server).Sum(l => l.Value);
        }

        return Math.Max(0, total);
    }

    private CellChange? SplitOf(Partition now, LoadView view) => now.Leaves
        .Where(l => l.Key.Level < CellKey.DeepestLevel && view.Players(l.Key) > settings.SplitAbove)
        .OrderByDescending(l => view.Players(l.Key))
        .ThenBy(l => l.Key.Level).ThenBy(l => l.Key.X).ThenBy(l => l.Key.Z)
        .Select(l => new CellChange(CellChangeKind.Split, l.Key, l.Value))
        .FirstOrDefault();

    /// <summary>
    /// Notes since when each group of four known sibling leaves with one owner has been quiet (at or under
    /// <see cref="CellManagerSettings.MergeAtMost"/>), forgets the groups that are not quiet in this call, and returns the
    /// groups quiet for <see cref="CellManagerSettings.QuietBeforeMerge"/> or longer.
    /// </summary>
    private List<CellKey> TrackQuiet(Partition now, LoadView view, DateTimeOffset at)
    {
        var quiet = now.Leaves.Keys
            .Where(l => l.Level > 0)
            .Select(l => l.Parent)
            .Distinct()
            .Where(parent =>
            {
                var children = parent.Children;
                return children.All(c => now.Leaves.TryGetValue(c, out var o) && o == now.Leaves[children[0]] && view.IsKnown(c))
                    && children.Sum(view.Players) <= settings.MergeAtMost;
            })
            .ToHashSet();
        foreach (var gone in quietSince.Keys.Where(k => !quiet.Contains(k)).ToList())
        {
            quietSince.Remove(gone);
        }

        foreach (var parent in quiet)
        {
            quietSince.TryAdd(parent, at);
        }

        return [.. quiet.Where(p => at - quietSince[p] >= settings.QuietBeforeMerge)];
    }

    private static CellChange? MergeOf(Partition now, List<CellKey> mergeable) => mergeable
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
    /// the start's owner at its centre goes back to that owner; among leaves equally near, the one nearest the origin,
    /// where the preset's places are. The owner must be live, must stay at the ceiling or under
    /// with the leaf's players, and both servers must stay contiguous. When no leaf can go back, the default area goes
    /// back to the start's default owner under the same conditions.
    /// </summary>
    private CellChange? DriftOf(Partition now, Partition start, LoadView view, IReadOnlySet<int> live)
    {
        if (live.Any(s => view.Total(s) > settings.ServerFloor))
        {
            return null;
        }

        var borders = start.Borders();
        var leaf = now.Leaves
            .Select(l => (Key: l.Key, Owner: l.Value, Home: start.OwnerOf(CentreX(l.Key), CentreZ(l.Key))))
            .Where(l => l.Home != l.Owner && live.Contains(l.Home)
                && view.Total(l.Home) + view.Players(l.Key) <= settings.ServerCeiling)
            .OrderBy(l => Distance(l.Key, borders))
            .ThenBy(l => FromOrigin(l.Key))
            .ThenBy(l => l.Key.Level).ThenBy(l => l.Key.X).ThenBy(l => l.Key.Z)
            .Where(l => Keeps(now.Move(l.Key, l.Home), l.Owner, l.Home))
            .Select(l => new CellChange(CellChangeKind.Drift, l.Key, l.Home))
            .FirstOrDefault();
        if (leaf is not null)
        {
            return leaf;
        }

        var (holder, home) = (now.DefaultOwner, start.DefaultOwner);
        return holder != home && live.Contains(home)
            && view.Total(home) + view.DefaultAreaPlayers() <= settings.ServerCeiling
            && Keeps(new Partition(now.Leaves, home), holder, home)
            ? new CellChange(CellChangeKind.DefaultDrift, default, home)
            : null;
    }

    private static bool Keeps(Partition after, int giver, int receiver) => after.IsContiguous(giver) && after.IsContiguous(receiver);

    private static int CentreX(CellKey leaf) => leaf.X0Cm + (leaf.SizeCm / 2);

    private static int CentreZ(CellKey leaf) => leaf.Z0Cm + (leaf.SizeCm / 2);

    /// <summary>From the leaf's centre to the origin, where the preset's places are.</summary>
    private static double FromOrigin(CellKey leaf) => Math.Sqrt(((double)CentreX(leaf) * CentreX(leaf)) + ((double)CentreZ(leaf) * CentreZ(leaf)));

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

    /// <summary>The loads read against the partition now: only leaf entries for its leaves count.</summary>
    private sealed class LoadView(Partition now, IReadOnlyDictionary<int, ServerLoad> loads)
    {
        /// <summary>The players in the leaf, as all servers report them.</summary>
        public int Players(CellKey leaf) => loads.Values.Sum(l => l.Leaves.TryGetValue(leaf, out var n) ? n : 0);

        /// <summary>The leaf's owner reported it since the map last changed.</summary>
        public bool IsKnown(CellKey leaf) =>
            now.Leaves.TryGetValue(leaf, out var owner) && loads.TryGetValue(owner, out var own) && own.Leaves.ContainsKey(leaf);

        /// <summary>See <see cref="CellManager.AreaLoad"/>.</summary>
        public int Total(int server) => AreaLoad(now, loads, server);

        /// <summary>The default area's holder's players that stand in no leaf at all, its own or another server's.</summary>
        public int DefaultAreaPlayers()
        {
            if (!loads.TryGetValue(now.DefaultOwner, out var own))
            {
                return 0;
            }

            var inLeaves = own.Leaves.Where(l => now.Leaves.ContainsKey(l.Key)).Sum(l => l.Value);
            return Math.Max(0, own.Players - inLeaves);
        }

    }
}
