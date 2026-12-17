using Gametest.Rules.Protocol;

namespace Gametest.Rules.Tests;

public class RegistryTests
{
    private static readonly DateTimeOffset T0 = new(2026, 12, 17, 12, 0, 0, TimeSpan.Zero);

    private static Registry Split() => new(Partition.SplitAtX(0, 1, 2));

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

    [Fact]
    public void ACellsSurvivorIsTheLiveServerWithFewestCells()
    {
        var start = Partition.SplitAtX(0, 1, 2).Reassign(1, 1);
        var registry = new Registry(start);
        registry.Register(1, 1, T0);
        registry.Register(2, 2, T0);
        registry.Register(3, 3, T0);
        registry.Report(1, 1, T0 + TimeSpan.FromSeconds(3));
        registry.Report(3, 3, T0 + TimeSpan.FromSeconds(3));

        var change = registry.ReplaceSilent(T0 + TimeSpan.FromSeconds(4), () => 4)!;

        Assert.Equal([new Move(2, 3)], change.Moves);
        Assert.Equal(3, registry.Partition.OwnerOf(500, 0));
    }
}
