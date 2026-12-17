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
}
