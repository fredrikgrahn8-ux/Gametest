using Gametest.Rules.Protocol;

namespace Gametest.Rules.Tests;

public class RegistryTests
{
    private static readonly DateTimeOffset T0 = new(2026, 12, 17, 12, 0, 0, TimeSpan.Zero);

    private static Registry Split() => new(Partition.SplitAtX(0, 1, 2), new CellManagerSettings());

    private static ServerFence Entry(PartitionMap map, int server) => map.Servers.Single(s => s.Server == server);

    private static Registry TwoRegisteredWithServerTwoSilent(out PartitionChanged change)
    {
        var registry = Split();
        registry.Register(1, 1, T0);
        registry.Register(2, 2, T0);
        registry.Report(1, 1, T0 + TimeSpan.FromSeconds(3));
        change = registry.ReplaceSilent(T0 + TimeSpan.FromSeconds(4), () => 3)!;
        return registry;
    }

    [Fact]
    public void ARegisteredServerIsAccepted()
    {
        var registry = Split();
        registry.Register(1, 3, T0);

        Assert.Equal(Verdict.Accepted, registry.Report(1, 3, T0 + TimeSpan.FromSeconds(1)));
    }

    [Fact]
    public void AnUnknownServerIsReplaced()
    {
        Assert.Equal(Verdict.Replaced, Split().Report(1, 1, T0));
    }

    [Fact]
    public void AReportFromBeforeACellChangeIsStaleNotReplaced()
    {
        var registry = TwoRegisteredWithServerTwoSilent(out var change);

        Assert.Equal(Verdict.Stale, registry.Report(1, 1, T0 + TimeSpan.FromSeconds(4)));
        Assert.Equal(3, Entry(registry.Map, 1).Current);
        Assert.Equal(1, Entry(registry.Map, 1).Registered);
        Assert.Equal([new Move(2, 1)], change.Moves);
        Assert.Equal(1, registry.Partition.OwnerOf(500, 0));
    }

    [Fact]
    public void ANewNumberIsAcceptedAfterAStaleAnswer()
    {
        var registry = TwoRegisteredWithServerTwoSilent(out _);

        Assert.Equal(Verdict.Accepted, registry.Report(1, 3, T0 + TimeSpan.FromSeconds(5)));
    }

    [Fact]
    public void AReplacedServerIsTold()
    {
        var registry = TwoRegisteredWithServerTwoSilent(out _);

        Assert.Equal(Verdict.Replaced, registry.Report(2, 2, T0 + TimeSpan.FromSeconds(5)));
        Assert.True(Entry(registry.Map, 2).Replaced);
    }

    [Fact]
    public void AServerThatNeverRegisteredKeepsItsCells()
    {
        var registry = Split();
        registry.Register(1, 1, T0);
        registry.Report(1, 1, T0 + TimeSpan.FromSeconds(9));

        var change = registry.ReplaceSilent(T0 + TimeSpan.FromSeconds(10), () => 9);

        Assert.Null(change);
        Assert.Equal(2, registry.Partition.OwnerOf(500, 0));
    }

    [Fact]
    public void AnEarlierInstanceIsReplaced()
    {
        var registry = Split();
        registry.Register(1, 1, T0);
        registry.Register(1, 5, T0);

        Assert.Equal(Verdict.Replaced, registry.Report(1, 1, T0));
        Assert.Equal(Verdict.Accepted, registry.Report(1, 5, T0));
    }

    [Fact]
    public void ARestartedServerMovesItsPlayersToItself()
    {
        var registry = Split();
        registry.Register(1, 1, T0);

        var second = registry.Register(1, 5, T0);

        Assert.Equal([new Move(1, 1)], second.Moves);
    }

    [Fact]
    public void ARegistrationOfAServerWithNoCellsMovesNothing()
    {
        var registry = Split();

        var change = registry.Register(3, 1, T0);

        Assert.Empty(change.Moves);
        Assert.Equal(1, Entry(change.Map, 3).Current);
    }

    [Fact]
    public void NoCellsGoToASilentServer()
    {
        var registry = Split();
        registry.Register(1, 1, T0);
        registry.Register(2, 2, T0);

        Assert.Null(registry.ReplaceSilent(T0 + TimeSpan.FromSeconds(4), () => 3));
        Assert.Equal(2, registry.Partition.OwnerOf(500, 0));
    }

    [Fact]
    public void TheVersionGrowsWithEveryChange()
    {
        var registry = Split();
        Assert.Equal(1, registry.Map.Version);

        Assert.Equal(2, registry.Register(1, 1, T0).Map.Version);
        Assert.Equal(3, registry.Register(2, 2, T0).Map.Version);
        registry.Report(1, 1, T0 + TimeSpan.FromSeconds(3));
        var replaced = registry.ReplaceSilent(T0 + TimeSpan.FromSeconds(4), () => 3)!;

        Assert.Equal(4, replaced.Map.Version);
        Assert.Equal(4, registry.Map.Version);
    }

    [Fact]
    public void AcceptedReportsKeepAServerAlive()
    {
        var registry = Split();
        registry.Register(1, 1, T0);
        registry.Register(2, 2, T0);

        for (var s = 1; s <= 10; s++)
        {
            var now = T0 + TimeSpan.FromSeconds(s);
            Assert.Equal(Verdict.Accepted, registry.Report(1, 1, now));
            Assert.Equal(Verdict.Accepted, registry.Report(2, 2, now));
            Assert.Null(registry.ReplaceSilent(now, () => 99));
        }
    }

    // Its new number is told only when the map that has it is saved, and until then it reports under the one it had.
    [Fact]
    public void AServerThatHasNotHeardOfItsNewNumberIsAlive()
    {
        var registry = new Registry(Partition.SplitAtX(0, 1, 2), new CellManagerSettings());
        registry.Register(1, 1, T0);
        registry.Register(2, 2, T0);
        registry.Register(3, 3, T0);
        registry.Report(1, 1, T0 + TimeSpan.FromSeconds(3));
        registry.Report(3, 3, T0 + TimeSpan.FromSeconds(4));
        Assert.NotNull(registry.ReplaceSilent(T0 + TimeSpan.FromSeconds(4), () => 4));
        var now = T0 + TimeSpan.FromSeconds(8);

        Assert.Equal(4, Entry(registry.Map, 3).Current);
        Assert.Equal(Verdict.Stale, registry.Report(3, 3, now));
        Assert.Equal(Verdict.Accepted, registry.Report(1, 1, now));

        Assert.Null(registry.ReplaceSilent(now + TimeSpan.FromSeconds(1), () => 5));
    }

    // The number it asked for may be long in coming, and it cannot report before it has it.
    [Fact]
    public void AServerIsAliveFromWhenItGotItsNumber()
    {
        var registry = Split();
        registry.Register(1, 1, T0);
        registry.Register(2, 2, T0);
        var told = T0 + TimeSpan.FromSeconds(5);
        registry.Told(1, told);
        registry.Report(2, 2, told);

        Assert.Null(registry.ReplaceSilent(told + TimeSpan.FromSeconds(3), () => 3));
        registry.Report(2, 2, told + TimeSpan.FromSeconds(3));
        Assert.Equal([new Move(1, 2)], registry.ReplaceSilent(told + TimeSpan.FromSeconds(3.1), () => 3)!.Moves);
    }

    [Fact]
    public void ACellsSurvivorIsTheLiveServerWithFewestCells()
    {
        var start = Partition.SplitAtX(0, 1, 2).Reassign(1, 1);
        var registry = new Registry(start, new CellManagerSettings());
        registry.Register(1, 1, T0);
        registry.Register(2, 2, T0);
        registry.Register(3, 3, T0);
        registry.Report(1, 1, T0 + TimeSpan.FromSeconds(3));
        registry.Report(3, 3, T0 + TimeSpan.FromSeconds(3));

        var change = registry.ReplaceSilent(T0 + TimeSpan.FromSeconds(4), () => 4)!;

        Assert.Equal([new Move(2, 3)], change.Moves);
        Assert.Equal(3, registry.Partition.OwnerOf(500, 0));
    }

    /// <summary>The load per leaf of each server, as its cell server would report it: every leaf it owns, empty ones as 0.</summary>
    private static CellLoad[] LoadsOf(Partition partition, int server, IEnumerable<(int X, int Z)> players)
    {
        var loads = partition.Leaves.Where(l => l.Value == server).ToDictionary(l => l.Key, _ => 0);
        foreach (var (x, z) in players)
        {
            var leaf = Enumerable.Range(0, CellKey.DeepestLevel + 1).Reverse().Select(level => CellKey.Of(level, x, z)).First(partition.Leaves.ContainsKey);
            if (loads.TryGetValue(leaf, out var n))
            {
                loads[leaf] = n + 1;
            }
        }

        return [.. loads.Select(l => new CellLoad(l.Key.Level, l.Key.X, l.Key.Z, l.Value))];
    }

    private static int Count(Partition partition, int server, IEnumerable<(int X, int Z)> players) =>
        players.Count(p => partition.OwnerOf(p.X, p.Z) == server);

    /// <summary>Both servers report under their current numbers, and the registry manages, once a second.</summary>
    private static List<PartitionChanged> Tick(Registry registry, IReadOnlyList<(int X, int Z)> players, DateTimeOffset now, ref long next)
    {
        foreach (var server in new[] { 1, 2 })
        {
            Assert.Equal(Verdict.Accepted, registry.Report(server, Entry(registry.Map, server).Current, Count(registry.Partition, server, players), LoadsOf(registry.Partition, server, players), now));
        }

        var fence = next;
        var change = registry.Manage(now, () => fence++);
        next = fence;
        return change is null ? [] : [change];
    }

    private static List<(int X, int Z)> Crowd() =>
        [.. Enumerable.Range(0, 40).Select(i => (-150_000 + (i * 3_750), 100)), (-500, 100), (500, 100)];

    private static Registry BothRegistered()
    {
        var registry = Split();
        registry.Register(1, 1, T0);
        registry.Register(2, 2, T0);
        return registry;
    }

    [Fact]
    public void AMoveGivesBothServersNewNumbers()
    {
        var registry = BothRegistered();
        var players = Crowd();
        long next = 10;
        var changes = new List<PartitionChanged>();
        for (var s = 1; s <= 12; s++)
        {
            changes.AddRange(Tick(registry, players, T0 + TimeSpan.FromSeconds(s), ref next));
        }

        var move = changes.First(c => Entry(c.Map, 1).Current != 1);
        Assert.Equal(10, Entry(move.Map, 1).Current);
        Assert.Equal(11, Entry(move.Map, 2).Current);
        Assert.Equal(1, Entry(move.Map, 1).Registered);
        Assert.Equal(2, Entry(move.Map, 2).Registered);
        Assert.Equal(2, registry.Partition.OwnerOf(-500, 100));
    }

    [Fact]
    public void ASplitOnlyRaisesTheVersion()
    {
        var registry = BothRegistered();
        var before = registry.Map;
        long next = 10;

        var change = Assert.Single(Tick(registry, Crowd(), T0 + TimeSpan.FromSeconds(1), ref next));

        Assert.Empty(change.Moves);
        Assert.Equal(before.Version + 1, change.Map.Version);
        Assert.Equal(before.Servers, change.Map.Servers);
        Assert.Equal(10, next);
        Assert.False(registry.Partition.Leaves.ContainsKey(new CellKey(0, -1, 0)));
        Assert.True(registry.Partition.Leaves.ContainsKey(new CellKey(1, -1, 0)));
    }

    [Fact]
    public void LoadsOfARefusedReportAreNotUsed()
    {
        var registry = BothRegistered();
        var now = T0 + TimeSpan.FromSeconds(1);
        registry.Report(1, 1, 0, LoadsOf(registry.Partition, 1, []), now);
        registry.Report(2, 2, 0, LoadsOf(registry.Partition, 2, []), now);

        Assert.NotEqual(Verdict.Accepted, registry.Report(1, 7, 41, LoadsOf(registry.Partition, 1, Crowd()), now));

        Assert.Null(registry.Manage(now, () => 99));
    }

    [Fact]
    public void LoadsFromBeforeAChangeAreNotUsed()
    {
        var registry = BothRegistered();
        long next = 10;
        Assert.Single(Tick(registry, Crowd(), T0 + TimeSpan.FromSeconds(1), ref next));

        // No report since the split: its four children are unknown, so they do not merge, and nothing else happens.
        Assert.Null(registry.Manage(T0 + TimeSpan.FromSeconds(2), () => 99));
        Assert.True(registry.Partition.Leaves.ContainsKey(new CellKey(1, -1, 0)));
    }

    [Fact]
    public void ARestartedDefaultOwnerGetsEverythingBack()
    {
        var registry = BothRegistered();
        registry.Report(2, 2, T0 + TimeSpan.FromSeconds(3));
        var replaced = registry.ReplaceSilent(T0 + TimeSpan.FromSeconds(4), () => 3)!;
        Assert.Equal(2, replaced.Map.DefaultOwner);
        registry.Register(1, 4, T0 + TimeSpan.FromSeconds(4));
        long next = 10;
        var changes = new List<PartitionChanged>();

        for (var s = 5; s <= 300; s++)
        {
            changes.AddRange(Tick(registry, [], T0 + TimeSpan.FromSeconds(s), ref next));
        }

        Assert.Equal(51, changes.Count);
        Assert.All(changes, c => Assert.Empty(c.Moves));
        Assert.Equal(1, registry.Map.DefaultOwner);
        Assert.Equal(Partition.SplitAtX(0, 1, 2).ToMap(0, []).Cells, registry.Map.Cells);
    }

    /// <summary>
    /// The gateway reads a Move as "route every player of From to To"; a move by load hands its players over one by
    /// one, by the cell servers' own hand-over, so it lists none.
    /// </summary>
    [Fact]
    public void AMoveByLoadListsNoMove()
    {
        var registry = BothRegistered();
        long next = 10;
        var changes = new List<PartitionChanged>();
        for (var s = 1; s <= 12; s++)
        {
            changes.AddRange(Tick(registry, Crowd(), T0 + TimeSpan.FromSeconds(s), ref next));
        }

        Assert.Equal(2, registry.Partition.OwnerOf(-500, 100));
        Assert.NotEmpty(changes);
        Assert.All(changes, c => Assert.Empty(c.Moves));
    }

    [Fact]
    public void EachManagedChangeSaysWhatItDid()
    {
        var registry = BothRegistered();
        long next = 10;
        var said = new List<string>();
        for (var s = 1; s <= 12; s++)
        {
            if (Tick(registry, Crowd(), T0 + TimeSpan.FromSeconds(s), ref next).Count > 0)
            {
                said.Add(registry.LastChange!.Describe());
            }
        }

        Assert.Equal("split cell 0/-1/0", said[0]);
        Assert.Matches(@"^moved cell \d/-?\d+/-?\d+ from cell server 1 to 2 \(load 41 against 1\)$", said.First(s => s.StartsWith("moved", StringComparison.Ordinal)));
        Assert.Equal("merged cell 2/-1/0", new ManagedChange(new CellChange(CellChangeKind.Merge, new CellKey(2, -1, 0), 1), 1, 3, 3).Describe());
        Assert.Equal("cell 3/-7/1 drifts back to cell server 1", new ManagedChange(new CellChange(CellChangeKind.Drift, new CellKey(3, -7, 1), 1), 2, 0, 0).Describe());
        Assert.Equal("the default area drifts back to cell server 1", new ManagedChange(new CellChange(CellChangeKind.DefaultDrift, default, 1), 2, 0, 0).Describe());
    }

    [Fact]
    public void ReplaceSilentAmongThreeGivesToOneSurvivor()
    {
        var registry = new Registry(Partition.CornerAt(0, 0, 1, 2, 3), new CellManagerSettings());
        registry.Register(1, 1, T0);
        registry.Register(2, 2, T0);
        registry.Register(3, 3, T0);
        registry.Report(2, 2, T0 + TimeSpan.FromSeconds(3));
        registry.Report(3, 3, T0 + TimeSpan.FromSeconds(3));

        var change = registry.ReplaceSilent(T0 + TimeSpan.FromSeconds(4), () => 9)!;

        // Servers 2 and 3 hold 25 cells each; the lower number is the survivor.
        Assert.Equal([new Move(1, 2)], change.Moves);
        Assert.Equal(2, registry.Partition.OwnerOf(-100_000, 0));
        Assert.Equal(2, registry.Partition.OwnerOf(100_000, -100_000));
        Assert.Equal(3, registry.Partition.OwnerOf(100_000, 100_000));
        Assert.Equal(76, registry.Partition.CellsOf(2)); // 25 of its own, 50 of server 1, and the default area
        Assert.Equal(9, Entry(registry.Map, 2).Current);
        Assert.Equal(3, Entry(registry.Map, 3).Current);
        Assert.True(Entry(registry.Map, 1).Replaced);
        Assert.False(Entry(registry.Map, 3).Replaced);
        Assert.True(registry.Partition.IsContiguous(2));
    }

    [Fact]
    public void ReplaceSilentAmongThreePicksTheServerWithFewestCells()
    {
        // Server 3 gives its corner cell to server 2: 26 cells against 24, so 3 is the survivor though 2 has the lower number.
        var start = Partition.CornerAt(0, 0, 1, 2, 3).Move(new CellKey(0, 0, 0), 2);
        var registry = new Registry(start, new CellManagerSettings());
        registry.Register(1, 1, T0);
        registry.Register(2, 2, T0);
        registry.Register(3, 3, T0);
        registry.Report(2, 2, T0 + TimeSpan.FromSeconds(3));
        registry.Report(3, 3, T0 + TimeSpan.FromSeconds(3));

        var change = registry.ReplaceSilent(T0 + TimeSpan.FromSeconds(4), () => 9)!;

        Assert.Equal([new Move(1, 3)], change.Moves);
        Assert.Equal(9, Entry(registry.Map, 3).Current);
        Assert.Equal(2, Entry(registry.Map, 2).Current);
        Assert.Equal(2, registry.Partition.OwnerOf(100, 100));
    }
}
