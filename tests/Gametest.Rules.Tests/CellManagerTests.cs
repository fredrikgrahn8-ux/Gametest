namespace Gametest.Rules.Tests;

public class CellManagerTests
{
    private static readonly DateTimeOffset T0 = new(2026, 12, 17, 12, 0, 0, TimeSpan.Zero);

    private static readonly Partition Start = Partition.SplitAtX(0, 1, 2);

    private static readonly IReadOnlySet<int> Both = new HashSet<int> { 1, 2 };

    /// <summary>
    /// The world as the cell manager sees it: the partition now, and each call a second apart. Every live server reports
    /// each of its leaves, empty ones as 0, and each player counts for the owner of the leaf it stands in.
    /// </summary>
    private sealed class Scene(Partition now, CellManagerSettings? settings = null)
    {
        private readonly CellManager manager = new(settings ?? new CellManagerSettings());

        public Partition Now { get; private set; } = now;

        public DateTimeOffset At { get; private set; } = T0;

        public List<(DateTimeOffset At, CellChange Change)> Changes { get; } = [];

        public CellChange? Step(IReadOnlyList<(int X, int Z)> players, IReadOnlySet<int>? live = null)
        {
            live ??= Both;
            var change = manager.Decide(Now, Start, LoadsOf(Now, players, live), live, At);
            if (change is not null)
            {
                Changes.Add((At, change));
                Now = change.Kind switch
                {
                    CellChangeKind.Split => Now.Split(change.Key),
                    CellChangeKind.Merge => Now.Merge(change.Key),
                    CellChangeKind.DefaultDrift => new Partition(Now.Leaves, change.To),
                    _ => Now.Move(change.Key, change.To),
                };
            }

            At += TimeSpan.FromSeconds(1);
            return change;
        }

        public void Run(int calls, IReadOnlyList<(int X, int Z)> players, IReadOnlySet<int>? live = null)
        {
            for (var i = 0; i < calls; i++)
            {
                Step(players, live);
            }
        }

        public int PlayersOf(int server, IReadOnlyList<(int X, int Z)> players) => players.Count(p => Now.OwnerOf(p.X, p.Z) == server);

        public IEnumerable<CellChange> Of(params CellChangeKind[] kinds) => Changes.Select(c => c.Change).Where(c => kinds.Contains(c.Kind));
    }

    /// <summary>Each server's report: all its players, the default area's included, and its players per leaf.</summary>
    private static Dictionary<int, ServerLoad> LoadsOf(
        Partition partition, IReadOnlyList<(int X, int Z)> players, IReadOnlySet<int> servers)
    {
        var leaves = servers.ToDictionary(s => s, s => partition.Leaves.Where(l => l.Value == s).ToDictionary(l => l.Key, _ => 0));
        foreach (var (x, z) in players)
        {
            var leaf = Enumerable.Range(0, CellKey.DeepestLevel + 1).Reverse()
                .Select(level => CellKey.Of(level, x, z))
                .Where(partition.Leaves.ContainsKey)
                .Cast<CellKey?>()
                .FirstOrDefault();
            if (leaf is { } key && leaves.TryGetValue(partition.Leaves[key], out var own))
            {
                own[key]++;
            }
        }

        return leaves.ToDictionary(
            p => p.Key,
            p => new ServerLoad(players.Count(q => partition.OwnerOf(q.X, q.Z) == p.Key), p.Value));
    }

    private static List<(CellKey Key, int Owner)> Sorted(Partition partition) =>
        [.. partition.Leaves.OrderBy(l => l.Key.Level).ThenBy(l => l.Key.X).ThenBy(l => l.Key.Z).Select(l => (l.Key, l.Value))];

    private static void AssertPaced(IEnumerable<(DateTimeOffset At, CellChange Change)> changes)
    {
        var times = changes.Where(c => c.Change.Kind is CellChangeKind.Move or CellChangeKind.Drift or CellChangeKind.DefaultDrift).Select(c => c.At).ToList();
        for (var i = 1; i < times.Count; i++)
        {
            Assert.True(times[i] - times[i - 1] >= TimeSpan.FromSeconds(5), $"Moves or drifts at {times[i - 1]:T} and {times[i]:T}.");
        }
    }

    /// <summary>The second sentence's crowd: 40 players over 1.5 km west of the border, and one player each side of it.</summary>
    private static List<(int X, int Z)> SecondSentence() =>
        [.. Enumerable.Range(0, 40).Select(i => (-150_000 + (i * 3_750), 100)), (-500, 100), (500, 100)];

    [Fact]
    public void TwoPlayersChangeNothing()
    {
        var scene = new Scene(Start);
        List<(int X, int Z)> players = [(-250, 0), (250, 0)];

        for (var i = 0; i < 60; i++)
        {
            Assert.Null(scene.Step(players));
        }

        Assert.Equal(Sorted(Start), Sorted(scene.Now));
    }

    [Fact]
    public void ACrowdedCellSplitsDownTo250m()
    {
        var scene = new Scene(Start);
        var players = Enumerable.Range(0, 30).Select(i => (-1_000 - (i * 700), 100 + (i * 700))).ToList();

        scene.Run(30, players);

        Assert.Equal(
            [new CellKey(0, -1, 0), new CellKey(1, -1, 0), new CellKey(2, -1, 0)],
            scene.Of(CellChangeKind.Split).Select(c => c.Key));
        Assert.Equal(1, scene.Now.Leaves[new CellKey(3, -1, 0)]);
        Assert.Empty(scene.Of(CellChangeKind.Move, CellChangeKind.Drift));
    }

    [Fact]
    public void ACrowdMovesTheBorderPastThePlayers()
    {
        var scene = new Scene(Start);
        var players = SecondSentence();

        scene.Run(20, players);

        Assert.Equal(6, scene.Of(CellChangeKind.Split).Count());
        var moves = scene.Changes.Where(c => c.Change.Kind == CellChangeKind.Move).ToList();
        Assert.Equal(
            [new CellChange(CellChangeKind.Move, new CellKey(3, -1, 0), 2), new CellChange(CellChangeKind.Move, new CellKey(3, -2, 0), 2)],
            moves.Select(m => m.Change));
        Assert.Equal(TimeSpan.FromSeconds(5), moves[1].At - moves[0].At);
        Assert.Equal(2, scene.Now.OwnerOf(-500, 100));
        Assert.Equal(2, scene.Now.OwnerOf(500, 100));
        Assert.Equal(27, scene.PlayersOf(1, players));
        Assert.Equal(15, scene.PlayersOf(2, players));

        for (var i = 0; i < 60; i++)
        {
            Assert.Null(scene.Step(players));
        }
    }

    [Fact]
    public void OneCrowdedLeafDoesNotMove()
    {
        var scene = new Scene(Start);
        List<(int X, int Z)> players = [.. Enumerable.Range(0, 41).Select(i => (-1_000 - (i * 500), 100))];

        scene.Run(60, players);

        Assert.Equal(3, scene.Of(CellChangeKind.Split).Count());
        Assert.All(players, p => Assert.Equal(new CellKey(3, -1, 0), CellKey.Of(3, p.X, p.Z)));
        Assert.Equal(1, scene.Now.Leaves[new CellKey(3, -1, 0)]);
        Assert.Empty(scene.Of(CellChangeKind.Move, CellChangeKind.Drift));
        Assert.Equal(1, scene.Now.OwnerOf(-500, 100));
    }

    [Fact]
    public void ACrowdOnTheEdgeDoesNotMoveACellBackAndForth()
    {
        var scene = new Scene(Start);
        var history = new List<(int Call, CellKey Key, int From, int To)>();

        for (var call = 0; call < 120; call++)
        {
            // Four rows of six, 250 m apart along z, within 15 m of x = 0. In each row four stand just west of it, and two
            // step across it every call. (If all 24 crossed together, the side left empty would merge each call, and
            // the splits and merges that follow would leave no call for a move.)
            var side = call % 2 == 0 ? -1 : 1;
            var players = Enumerable.Range(0, 24)
                .Select(i => i < 16
                    ? (-1_000 - (100 * (i / 4)), 100 + (25_000 * (i % 4)))
                    : (side * (500 + (100 * ((i - 16) / 4))), 100 + (25_000 * (i % 4))))
                .ToList();
            var before = scene.Now;
            var change = scene.Step(players);
            if (change is { Kind: CellChangeKind.Move or CellChangeKind.Drift })
            {
                history.Add((call, change.Key, before.Leaves[change.Key], change.To));
            }
        }

        Assert.NotEmpty(history);
        foreach (var move in history)
        {
            Assert.DoesNotContain(history, back =>
                back.Key == move.Key && back.From == move.To && back.To == move.From
                && back.Call > move.Call);
        }

        AssertPaced(scene.Changes);
    }

    [Fact]
    public void QuietSiblingsMerge()
    {
        var split = Start.Split(new CellKey(0, -1, 0));
        var children = new CellKey(0, -1, 0).Children;
        var manager = new CellManager(new CellManagerSettings());
        List<(int X, int Z)> four = [(-500, 100), (-600, 100), (-700, 100), (-800, 100)];
        List<(int X, int Z)> five = [.. four, (-900, 100)];

        // Quiet in every call for 10 s, then they merge.
        for (var s = 0; s < 10; s++)
        {
            Assert.Null(manager.Decide(split, Start, LoadsOf(split, four, Both), Both, T0 + TimeSpan.FromSeconds(s)));
        }

        Assert.Equal(
            new CellChange(CellChangeKind.Merge, new CellKey(0, -1, 0), 1),
            manager.Decide(split, Start, LoadsOf(split, four, Both), Both, T0 + TimeSpan.FromSeconds(10)));

        // Five players are not quiet, and the 10 s start again after them.
        Assert.Null(manager.Decide(split, Start, LoadsOf(split, five, Both), Both, T0 + TimeSpan.FromSeconds(11)));
        Assert.Null(manager.Decide(split, Start, LoadsOf(split, four, Both), Both, T0 + TimeSpan.FromSeconds(12)));
        Assert.Null(manager.Decide(split, Start, LoadsOf(split, four, Both), Both, T0 + TimeSpan.FromSeconds(21)));
        Assert.NotNull(manager.Decide(split, Start, LoadsOf(split, four, Both), Both, T0 + TimeSpan.FromSeconds(22)));

        // A child with no load entry is unknown, and the four do not merge.
        var unknown = LoadsOf(split, [], Both);
        unknown[1] = unknown[1] with { Leaves = unknown[1].Leaves.Where(l => l.Key != children[3]).ToDictionary(l => l.Key, l => l.Value) };
        var fresh = new CellManager(new CellManagerSettings());
        for (var s = 0; s <= 30; s++)
        {
            Assert.Null(fresh.Decide(split, Start, unknown, Both, T0 + TimeSpan.FromSeconds(s)));
        }
    }

    [Fact]
    public void TheCrowdGoneCellsDriftBack()
    {
        var scene = new Scene(Start);
        scene.Run(20, SecondSentence());
        Assert.Equal(2, scene.Of(CellChangeKind.Move).Count());
        var gone = scene.Changes.Count;

        scene.Run(120, [(-500, 100), (500, 100)]);

        var after = scene.Changes.Skip(gone).ToList();
        Assert.Equal(
            [new CellChange(CellChangeKind.Drift, new CellKey(3, -2, 0), 1), new CellChange(CellChangeKind.Drift, new CellKey(3, -1, 0), 1)],
            after.Select(c => c.Change).Where(c => c.Kind == CellChangeKind.Drift));
        Assert.Contains(after, c => c.Change.Kind == CellChangeKind.Merge);
        AssertPaced(scene.Changes);
        Assert.Equal(Sorted(Start), Sorted(scene.Now));
        Assert.Equal(Start.DefaultOwner, scene.Now.DefaultOwner);
    }

    [Fact]
    public void ARestartedServerGetsItsCellsBackByDrift()
    {
        var scene = new Scene(Start.Reassign(2, 1));
        List<(int X, int Z)> players = [(-500, 100)];

        scene.Run(300, players);

        var drifts = scene.Of(CellChangeKind.Drift).ToList();
        Assert.Equal(50, drifts.Count);
        Assert.All(drifts, d => Assert.Equal(2, d.To));
        Assert.Equal(TimeSpan.FromSeconds(5), scene.Changes[1].At - scene.Changes[0].At);
        AssertPaced(scene.Changes);
        Assert.Equal(Sorted(Start), Sorted(scene.Now));
    }

    /// <summary>
    /// After cell server 1 is replaced and restarted, the two leaves around the preset's places, which are equally far
    /// from the start's border as the rest of their column, come back first, so the straight line at x = 0 is back
    /// after two drifts; the default area comes back last.
    /// </summary>
    [Fact]
    public void ARestartedServerOneGetsTheLeavesAtThePlacesBackFirst()
    {
        var scene = new Scene(Start.Reassign(1, 2));
        List<(int X, int Z)> players = [(-500, 0), (500, 0)];

        scene.Run(300, players);

        var back = scene.Of(CellChangeKind.Drift, CellChangeKind.DefaultDrift).ToList();
        Assert.Equal(51, back.Count);
        Assert.Equal([new CellKey(0, -1, -1), new CellKey(0, -1, 0)], back.Take(2).Select(d => d.Key));
        Assert.Equal(CellChangeKind.DefaultDrift, back[^1].Kind);
        Assert.All(back, d => Assert.Equal(1, d.To));
        AssertPaced(scene.Changes);
        Assert.Equal(Sorted(Start), Sorted(scene.Now));
        Assert.Equal(1, scene.Now.DefaultOwner);
    }

    [Fact]
    public void NoMoveToADeadServer()
    {
        var scene = new Scene(Start);
        var onlyOne = new HashSet<int> { 1 };

        scene.Run(40, SecondSentence(), onlyOne);

        Assert.Equal(6, scene.Of(CellChangeKind.Split).Count());
        Assert.Empty(scene.Of(CellChangeKind.Move, CellChangeKind.Drift));
        Assert.Equal(1, scene.Now.OwnerOf(-500, 100));
    }

    [Fact]
    public void TheGiverStaysContiguous()
    {
        // Server 1 owns a row of three 250 m leaves inside server 2's default area. The middle one holds the most,
        // but without it the row would fall in two, so the first of the outer ones moves.
        var row = new Partition(
            new Dictionary<CellKey, int> { [new(3, 0, 0)] = 1, [new(3, 1, 0)] = 1, [new(3, 2, 0)] = 1 },
            2);
        List<(int X, int Z)> players =
        [
            .. Enumerable.Range(0, 7).Select(i => (1_000 + (i * 100), 100)),
            .. Enumerable.Range(0, 8).Select(i => (26_000 + (i * 100), 100)),
            .. Enumerable.Range(0, 7).Select(i => (51_000 + (i * 100), 100)),
        ];
        var manager = new CellManager(new CellManagerSettings());

        var change = manager.Decide(row, row, LoadsOf(row, players, Both), Both, T0);

        Assert.Equal(new CellChange(CellChangeKind.Move, new CellKey(3, 0, 0), 2), change);
    }

    /// <summary>All 24 cross x = 0 together every call, so the leaves on each side empty and fill again every second.</summary>
    [Fact]
    public void ALeafThatEmptiesAndRefillsEverySecondDoesNotFlap()
    {
        var scene = new Scene(Start);
        var history = new List<(int Call, CellKey Key, int From, int To)>();

        for (var call = 0; call < 120; call++)
        {
            var side = call % 2 == 0 ? -1 : 1;
            var players = Enumerable.Range(0, 24).Select(i => (side * (500 + (100 * (i / 4))), 100 + (25_000 * (i % 4)))).ToList();
            var before = scene.Now;
            var change = scene.Step(players);
            if (change is { Kind: CellChangeKind.Move })
            {
                history.Add((call, change.Key, before.Leaves[change.Key], change.To));
            }
        }

        // Each side splits once down to 250 m, from 2 km to 1 km to 500 m and two of 500 m to 250 m, and nothing merges.
        Assert.Equal(8, scene.Of(CellChangeKind.Split).Count());
        Assert.Empty(scene.Of(CellChangeKind.Merge));
        Assert.NotEmpty(history);
        Assert.DoesNotContain(history, back => history.Any(move =>
            back.Key == move.Key && back.From == move.To && back.To == move.From && back.Call > move.Call));
        AssertPaced(scene.Changes);
    }

    [Fact]
    public void PlayersInTheDefaultAreaCountTowardTheServer()
    {
        // 14 players in two 250 m leaves at the border; server 1 is over the ceiling only with its 10 players far west.
        List<(int X, int Z)> atTheBorder =
        [
            .. Enumerable.Range(0, 7).Select(i => (-1_000 - (i * 100), 100)),
            .. Enumerable.Range(0, 7).Select(i => (-1_000 - (i * 100), 25_100)),
        ];
        List<(int X, int Z)> farWest = [.. atTheBorder, .. Enumerable.Range(0, 10).Select(i => (-1_500_000 - (i * 100), 0))];
        var without = new Scene(Start);
        var with = new Scene(Start);

        without.Run(20, atTheBorder);
        with.Run(20, farWest);

        Assert.Empty(without.Of(CellChangeKind.Move));
        Assert.Equal([new CellChange(CellChangeKind.Move, new CellKey(3, -1, 0), 2)], with.Of(CellChangeKind.Move));
    }

    /// <summary>
    /// Server 2 has its own players east of its home leaf (0, 0, 0), which server 1 holds with 10 players. Splits are
    /// kept out of the way.
    /// </summary>
    private static (Partition Now, List<(int X, int Z)> Players) HomeLeafHeldByOne(int serverTwoPlayers) =>
        (Start.Move(new CellKey(0, 0, 0), 1),
        [
            .. Enumerable.Range(0, 10).Select(i => (100_000 + (i * 100), 100)),
            .. Enumerable.Range(0, serverTwoPlayers).Select(i => (300_000 + (i * 100), 100)),
        ]);

    [Fact]
    public void ADriftNeverLiftsTheReceiverOverTheCeiling()
    {
        // Figures a preset may no longer have (2 x 15 > 20), made here directly: 12 + 10 would be over the ceiling.
        var (now, players) = HomeLeafHeldByOne(12);
        var scene = new Scene(now, new CellManagerSettings { SplitAbove = 30, ServerFloor = 15 });

        scene.Run(60, players);

        Assert.Empty(scene.Changes);
        Assert.Equal(1, scene.Now.OwnerOf(100_000, 100));
    }

    [Fact]
    public void ADriftDoesNotCallForAMoveBack()
    {
        var (now, players) = HomeLeafHeldByOne(10);
        var scene = new Scene(now, new CellManagerSettings { SplitAbove = 30 });

        scene.Run(60, players);

        Assert.Equal([new CellChange(CellChangeKind.Drift, new CellKey(0, 0, 0), 2)], scene.Changes.Select(c => c.Change));
        Assert.Equal(Sorted(Start), Sorted(scene.Now));
    }

    [Fact]
    public void ARestartedDefaultOwnerGetsTheDefaultAreaBack()
    {
        // Server 1, the start's default owner, was replaced: its leaves and the default area are server 2's.
        var scene = new Scene(Start.Reassign(1, 2));
        List<(int X, int Z)> players = [(500, 100), (-1_500_000, 0)];

        scene.Run(300, players);

        Assert.Equal(50, scene.Of(CellChangeKind.Drift).Count());
        Assert.Equal(new CellChange(CellChangeKind.DefaultDrift, default, 1), scene.Changes[^1].Change);
        AssertPaced(scene.Changes);
        Assert.Equal(Sorted(Start), Sorted(scene.Now));
        Assert.Equal(1, scene.Now.DefaultOwner);
    }

    [Fact]
    public void ADriftThatWouldCutOffTheReceiverIsSkipped()
    {
        // Server 2's start area is all server 1's but one leaf far from the border: the nearest leaves would be islands
        // of server 2, so the first drift is the one that touches what server 2 still has.
        var now = Start.Reassign(2, 1).Move(new CellKey(0, 4, 4), 2);
        var manager = new CellManager(new CellManagerSettings());

        var change = manager.Decide(now, Start, LoadsOf(now, [], Both), Both, T0);

        Assert.NotNull(change);
        Assert.Equal(CellChangeKind.Drift, change.Kind);
        Assert.Equal(2, change.To);
        var after = now.Move(change.Key, 2);
        Assert.True(after.IsContiguous(2));
    }

    /// <summary>A server's report built by hand: all its players, and its players per leaf, whoever owns the leaf.</summary>
    private static ServerLoad Report(int players, params (CellKey Key, int Players)[] leaves) =>
        new(players, leaves.ToDictionary(l => l.Key, l => l.Players));

    private static readonly CellManagerSettings NoSplits = new() { SplitAbove = 100 };

    /// <summary>
    /// A leaf moves, but its players stand within the inertia of another of the giver's borders, so the giver still
    /// holds them and lists them under the moved leaf's key. Their leaf now counts for the receiver: the giver's load
    /// fell by the leaf and the receiver's rose, so no second leaf follows. When they cross, nothing moves back.
    /// </summary>
    [Fact]
    public void PlayersHeldByInertiaCountForTheOwnerOfTheLeafTheyStandIn()
    {
        var manager = new CellManager(NoSplits);
        CellKey moved = new(0, -1, 0), next = new(0, -1, 1), far = new(0, -3, 0), east = new(0, 0, 0);
        var before = new Dictionary<int, ServerLoad>
        {
            [1] = Report(41, (moved, 14), (next, 14), (far, 13)),
            [2] = Report(1, (east, 1)),
        };
        var change = manager.Decide(Start, Start, before, Both, T0);
        Assert.Equal(new CellChange(CellChangeKind.Move, moved, 2), change);
        var now = Start.Move(moved, 2);

        // Still held by the giver.
        var held = new Dictionary<int, ServerLoad>
        {
            [1] = Report(41, (moved, 14), (next, 14), (far, 13)),
            [2] = Report(1, (moved, 0), (east, 1)),
        };
        for (var s = 5; s <= 60; s++)
        {
            Assert.Null(manager.Decide(now, Start, held, Both, T0 + TimeSpan.FromSeconds(s)));
        }

        // Crossed: the receiver reports them.
        var crossed = new Dictionary<int, ServerLoad>
        {
            [1] = Report(27, (next, 14), (far, 13)),
            [2] = Report(15, (moved, 14), (east, 1)),
        };
        for (var s = 61; s <= 120; s++)
        {
            Assert.Null(manager.Decide(now, Start, crossed, Both, T0 + TimeSpan.FromSeconds(s)));
        }
    }

    /// <summary>
    /// After a replacement server 2 holds the default area; its players held in server 1's leaf by inertia are not in
    /// the default area, so the default area can drift back without lifting server 1 over the ceiling.
    /// </summary>
    [Fact]
    public void TheDefaultAreaLeavesOutPlayersHeldInAnotherServersLeaf()
    {
        var manager = new CellManager(NoSplits);
        var now = new Partition(Start.Leaves, 2);
        CellKey west = new(0, -1, 0);
        var loads = new Dictionary<int, ServerLoad>
        {
            // 9 of server 2's 13 stand in server 1's leaf; 4 in the default area.
            [1] = Report(0, (west, 0)),
            [2] = Report(13, (west, 9), (new CellKey(0, 0, 0), 0)),
        };

        var change = manager.Decide(now, Start, loads, Both, T0);

        Assert.Equal(new CellChange(CellChangeKind.DefaultDrift, default, 1), change);
    }

    [Fact]
    public void CellManagerMovesBetweenThree()
    {
        var corner = Partition.CornerAt(0, 0, 1, 2, 3);
        var scene = new Scene(corner);
        var all = new HashSet<int> { 1, 2, 3 };
        // 24 players in server 1, each third in a leaf of its own (none over the split limit): two at the corner.
        List<(int X, int Z)> players =
        [
            .. Enumerable.Repeat((-100_000, -100_000), 8),
            .. Enumerable.Repeat((-100_000, 100_000), 8),
            .. Enumerable.Repeat((-300_000, 100_000), 8),
        ];

        var change = scene.Step(players, all);

        Assert.NotNull(change);
        Assert.Equal(CellChangeKind.Move, change.Kind);
        Assert.Equal(1, corner.Leaves[change.Key]);
        Assert.True(change.To is 2 or 3, $"Moved to {change.To}.");
        Assert.All(all, s => Assert.True(scene.Now.IsContiguous(s), $"Server {s} is not contiguous."));
        Assert.Equal(change.To, scene.Now.OwnerOf(change.Key.X0Cm, change.Key.Z0Cm));
    }
}
