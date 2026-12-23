using Gametest.Rules.Protocol;

namespace Gametest.Rules.Tests;

public class MemoryRegistryStoreTests
{
    private static async Task<(MemoryRegistryStore Store, PartitionMap Map)> StartedAsync()
    {
        var store = new MemoryRegistryStore();
        var registry = new Registry(Partition.SplitAtX(0, 1, 2), new CellManagerSettings());
        var now = new DateTimeOffset(2026, 12, 17, 12, 0, 0, TimeSpan.Zero);
        var first = await store.NextFenceAsync(CancellationToken.None);
        registry.Register(1, first, now);
        var second = await store.NextFenceAsync(CancellationToken.None);
        var map = registry.Register(2, second, now).Map;
        await store.SaveMapAsync(map, CancellationToken.None);
        return (store, map);
    }

    [Fact]
    public async Task AWriteUnderTheCurrentFenceIsKept()
    {
        var (store, _) = await StartedAsync();

        var ok = await store.WriteOwnedAsync(1, 1, 5, [10, 11], CancellationToken.None);

        Assert.True(ok);
        Assert.Equal([(1, 10, 1L, 5L), (1, 11, 1L, 5L)], store.Owned);
    }

    [Fact]
    public async Task AWriteReplacesTheServersEarlierRowsOnly()
    {
        var (store, _) = await StartedAsync();
        await store.WriteOwnedAsync(1, 1, 5, [10, 11], CancellationToken.None);
        await store.WriteOwnedAsync(2, 2, 5, [20], CancellationToken.None);

        await store.WriteOwnedAsync(1, 1, 6, [11], CancellationToken.None);

        Assert.Equal([(1, 11, 1L, 6L), (2, 20, 2L, 5L)], store.Owned.OrderBy(o => o.Server));
    }

    [Fact]
    public async Task AWriteUnderAnOldFenceIsRefusedAndWritesNothing()
    {
        var (store, map) = await StartedAsync();
        await store.WriteOwnedAsync(1, 1, 5, [10], CancellationToken.None);
        var registry = new Registry(Partition.FromMap(map), new CellManagerSettings());
        registry.Register(1, 1, DateTimeOffset.UnixEpoch);
        registry.Register(2, 2, DateTimeOffset.UnixEpoch);
        registry.Report(1, 1, DateTimeOffset.UnixEpoch + TimeSpan.FromSeconds(3));
        var change = registry.ReplaceSilent(DateTimeOffset.UnixEpoch + TimeSpan.FromSeconds(4), () => 7)!;
        await store.SaveMapAsync(change.Map, CancellationToken.None);

        var ok = await store.WriteOwnedAsync(1, 1, 6, [10, 99], CancellationToken.None);

        Assert.False(ok);
        Assert.Equal([(1, 10, 1L, 5L)], store.Owned);
    }

    [Fact]
    public async Task AWriteFromAReplacedServerIsRefused()
    {
        var (store, map) = await StartedAsync();
        var replaced = map with { Servers = [.. map.Servers.Select(s => s.Server == 2 ? s with { Replaced = true } : s)] };
        await store.SaveMapAsync(replaced, CancellationToken.None);

        var ok = await store.WriteOwnedAsync(2, 2, 5, [20], CancellationToken.None);

        Assert.False(ok);
        Assert.Empty(store.Owned);
    }

    [Fact]
    public async Task AReplacedServersRowsAreDeletedWithTheMapThatReplacesIt()
    {
        var (store, map) = await StartedAsync();
        await store.WriteOwnedAsync(1, 1, 5, [10], CancellationToken.None);
        await store.WriteOwnedAsync(2, 2, 5, [20, 21], CancellationToken.None);
        var replaced = map with { Servers = [.. map.Servers.Select(s => s.Server == 2 ? s with { Replaced = true } : s)] };

        await store.SaveMapAsync(replaced, CancellationToken.None);

        Assert.Equal([(1, 10, 1L, 5L)], store.Owned);
    }

    [Fact]
    public async Task EveryAcceptedWriteIsInTheHistoryInOrder()
    {
        var (store, _) = await StartedAsync();
        await store.WriteOwnedAsync(1, 1, 5, [10, 11], CancellationToken.None);
        await store.WriteOwnedAsync(2, 2, 5, [20], CancellationToken.None);
        await store.WriteOwnedAsync(1, 1, 6, [11], CancellationToken.None);

        var history = await store.HistoryAsync(CancellationToken.None);

        Assert.Equal([1L, 2L, 3L], history.Select(h => h.Seq));
        Assert.Equal([1, 2, 1], history.Select(h => h.Server));
        Assert.Equal([[10, 11], [20], [11]], history.Select(h => h.Players.ToArray()));
        Assert.All(history, h => Assert.Equal(h.CurrentFence, h.Fence));
        Assert.Equal([1L, 2L, 1L], history.Select(h => h.Fence));
        Assert.True(history[0].WrittenAt <= history[1].WrittenAt && history[1].WrittenAt <= history[2].WrittenAt);
    }

    [Fact]
    public async Task ARefusedWriteIsNotInTheHistory()
    {
        var (store, _) = await StartedAsync();
        await store.WriteOwnedAsync(1, 1, 5, [10], CancellationToken.None);

        Assert.False(await store.WriteOwnedAsync(1, 2, 6, [10, 99], CancellationToken.None));
        Assert.False(await store.WriteOwnedAsync(3, 3, 6, [30], CancellationToken.None));

        var history = await store.HistoryAsync(CancellationToken.None);
        Assert.Equal([10], Assert.Single(history).Players);
    }

    [Fact]
    public async Task AReplacementAddsAnEmptyClaim()
    {
        var (store, map) = await StartedAsync();
        await store.WriteOwnedAsync(2, 2, 5, [20, 21], CancellationToken.None);
        var replaced = map with { Version = 9, Servers = [.. map.Servers.Select(s => s.Server == 2 ? s with { Replaced = true } : s)] };

        await store.SaveMapAsync(replaced, CancellationToken.None);
        await store.SaveMapAsync(replaced, CancellationToken.None);

        var history = await store.HistoryAsync(CancellationToken.None);
        Assert.Equal(2, history.Count);
        var claim = history[1];
        Assert.Equal((2L, 2, 2L, 2L, false), (claim.Seq, claim.Server, claim.Fence, claim.CurrentFence, claim.Replaced));
        Assert.Empty(claim.Players);
    }

    [Fact]
    public async Task AWriteTakenForAReplacedServerIsMarkedReplaced()
    {
        var clock = new FixedClock(new DateTimeOffset(2026, 12, 17, 13, 0, 0, TimeSpan.Zero));
        var store = new MemoryRegistryStore(clock, (_, _) => true);
        var registry = new Registry(Partition.SplitAtX(0, 1, 2), new CellManagerSettings());
        registry.Register(1, 1, DateTimeOffset.UnixEpoch);
        var map = registry.Register(2, 2, DateTimeOffset.UnixEpoch).Map;
        await store.SaveMapAsync(map with { Servers = [.. map.Servers.Select(s => s.Server == 2 ? s with { Replaced = true } : s)] }, CancellationToken.None);

        Assert.True(await store.WriteOwnedAsync(2, 2, 5, [20], CancellationToken.None));
        Assert.True(await store.WriteOwnedAsync(1, 1, 5, [10], CancellationToken.None));

        var history = await store.HistoryAsync(CancellationToken.None);
        Assert.Equal([(2, false), (2, true), (1, false)], history.Select(h => (h.Server, h.Replaced)));
        Assert.All(history, h => Assert.Equal(clock.Now, h.WrittenAt));
    }

    [Fact]
    public async Task ResetEmptiesTheHistory()
    {
        var (store, _) = await StartedAsync();
        await store.WriteOwnedAsync(1, 1, 5, [10], CancellationToken.None);

        await store.ResetAsync(CancellationToken.None);

        Assert.Empty(await store.HistoryAsync(CancellationToken.None));
    }

    [Fact]
    public async Task AWriteFromAnUnknownServerIsRefused()
    {
        var store = new MemoryRegistryStore();

        Assert.False(await store.WriteOwnedAsync(1, 1, 1, [10], CancellationToken.None));
        Assert.Empty(store.Owned);
    }

    [Fact]
    public async Task ResetEmptiesEverythingButTheFenceCounter()
    {
        var (store, _) = await StartedAsync();
        await store.WriteOwnedAsync(1, 1, 5, [10], CancellationToken.None);

        await store.ResetAsync(CancellationToken.None);

        Assert.Empty(store.Owned);
        Assert.False(await store.WriteOwnedAsync(1, 1, 6, [10], CancellationToken.None));
        Assert.Equal(3, await store.NextFenceAsync(CancellationToken.None));
    }

    [Fact]
    public async Task TheFenceCounterStartsAtOneAndGrows()
    {
        var store = new MemoryRegistryStore();

        Assert.Equal(1, await store.NextFenceAsync(CancellationToken.None));
        Assert.Equal(2, await store.NextFenceAsync(CancellationToken.None));
    }

    [Fact]
    public async Task AReleaseIsWrittenBeforeTheTakersClaim()
    {
        var (store, _) = await StartedAsync();
        await store.WriteOwnedAsync(1, 1, 5, [4, 7], CancellationToken.None);

        Assert.True(await store.WriteOwnedAsync(2, 2, 6, [7], [new ClaimRelease(1, [7])], CancellationToken.None));

        var history = await store.HistoryAsync(CancellationToken.None);
        var (released, taken) = (history[^2], history[^1]);
        Assert.Equal((1, 1L, 1L, false), (released.Server, released.Fence, released.CurrentFence, released.Replaced));
        Assert.Equal([4], released.Players);
        Assert.Equal(2, taken.Server);
        Assert.Equal([7], taken.Players);
        Assert.True(released.Seq < taken.Seq);
        Assert.Equal([(1, 4, 1L, 5L), (2, 7, 2L, 6L)], store.Owned.OrderBy(o => o.Server));
    }

    [Fact]
    public async Task ARefusedWriteReleasesNothing()
    {
        var (store, _) = await StartedAsync();
        await store.WriteOwnedAsync(1, 1, 5, [4, 7], CancellationToken.None);
        var before = await store.HistoryAsync(CancellationToken.None);

        Assert.False(await store.WriteOwnedAsync(2, 1, 6, [7], [new ClaimRelease(1, [7])], CancellationToken.None));

        Assert.Equal(before, await store.HistoryAsync(CancellationToken.None));
        Assert.Equal([(1, 4, 1L, 5L), (1, 7, 1L, 5L)], store.Owned);
    }

    [Fact]
    public async Task AReleaseOfAReplacedServerIsSkipped()
    {
        var (store, map) = await StartedAsync();
        await store.WriteOwnedAsync(1, 1, 5, [4, 7], CancellationToken.None);
        await store.SaveMapAsync(map with { Version = 9, Servers = [.. map.Servers.Select(s => s.Server == 1 ? s with { Replaced = true } : s)] }, CancellationToken.None);
        var before = await store.HistoryAsync(CancellationToken.None);

        Assert.True(await store.WriteOwnedAsync(2, 2, 9, [7], [new ClaimRelease(1, [7])], CancellationToken.None));

        var history = await store.HistoryAsync(CancellationToken.None);
        Assert.Equal(before.Count + 1, history.Count);
        Assert.Equal(2, history[^1].Server);
        Assert.Equal([7], history[^1].Players);
    }

    private sealed class FixedClock(DateTimeOffset now) : TimeProvider
    {
        public DateTimeOffset Now { get; } = now;

        public override DateTimeOffset GetUtcNow() => Now;
    }
}
