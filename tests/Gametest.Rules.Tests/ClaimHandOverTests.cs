using Gametest.Rules.Protocol;

namespace Gametest.Rules.Tests;

// The world module's answer to a report, over the memory store: a player handed over stays in its giver's claim until
// the target's own write takes it, and a refused write takes nothing, so the player is never in no claim nor in two.
public class ClaimHandOverTests
{
    private static async Task<(MemoryRegistryStore Store, PartitionMap Map)> StartedAsync(Func<ServerFence, long, bool>? acceptsWrite = null)
    {
        var store = new MemoryRegistryStore(TimeProvider.System, acceptsWrite ?? Fencing.AcceptsWrite);
        var registry = new Registry(Partition.SplitAtX(0, 1, 2), new CellManagerSettings());
        registry.Register(1, await store.NextFenceAsync(CancellationToken.None), DateTimeOffset.UnixEpoch);
        var map = registry.Register(2, await store.NextFenceAsync(CancellationToken.None), DateTimeOffset.UnixEpoch).Map;
        await store.SaveMapAsync(map, CancellationToken.None);
        return (store, map);
    }

    // Cell server 1 (fencing number 1) owns player 4 and hands player 7 to cell server 2 (fencing number 2).
    private static OwnedReport GiverReport(long number) => new(1, 1, [4], [], number, [new InTransit(7, 2)]);

    private static OwnedReport TakerReport(long number) => new(2, 2, [7], [], number);

    private static int[] OwnedBy(MemoryRegistryStore store, int server) =>
        [.. store.Owned.Where(o => o.Server == server).Select(o => o.Player).Order()];

    [Fact]
    public async Task TheGiverListsThePlayerInTransitAndKeepsClaimingIt()
    {
        var (store, map) = await StartedAsync();
        var transit = new ClaimsInTransit();

        var reply = await ClaimHandOver.AnswerAsync(GiverReport(1), Verdict.Accepted, map, transit, store, CancellationToken.None);

        Assert.Equal(Verdict.Accepted, reply.Verdict);
        Assert.Equal(1, reply.Number);
        Assert.Empty(reply.Taken);
        Assert.Equal([4, 7], OwnedBy(store, 1));
    }

    [Fact]
    public async Task TheTakersWriteClaimsThePlayerAndReleasesTheGiver()
    {
        var (store, map) = await StartedAsync();
        var transit = new ClaimsInTransit();
        await ClaimHandOver.AnswerAsync(GiverReport(1), Verdict.Accepted, map, transit, store, CancellationToken.None);

        var reply = await ClaimHandOver.AnswerAsync(TakerReport(1), Verdict.Accepted, map, transit, store, CancellationToken.None);

        Assert.Equal(Verdict.Accepted, reply.Verdict);
        Assert.Equal([4], OwnedBy(store, 1));
        Assert.Equal([7], OwnedBy(store, 2));
        var history = await store.HistoryAsync(CancellationToken.None);
        Assert.Equal([1, 1, 2], history.Select(h => h.Server));
        Assert.Equal([[4, 7], [4], [7]], history.Select(h => h.Players.ToArray()));
    }

    [Fact]
    public async Task TheGiversNextReportIsToldThePlayerWasTakenAndNoLongerClaimsIt()
    {
        var (store, map) = await StartedAsync();
        var transit = new ClaimsInTransit();
        await ClaimHandOver.AnswerAsync(GiverReport(1), Verdict.Accepted, map, transit, store, CancellationToken.None);
        await ClaimHandOver.AnswerAsync(TakerReport(1), Verdict.Accepted, map, transit, store, CancellationToken.None);

        var reply = await ClaimHandOver.AnswerAsync(GiverReport(2), Verdict.Accepted, map, transit, store, CancellationToken.None);

        Assert.Equal(Verdict.Accepted, reply.Verdict);
        Assert.Equal(2, reply.Number);
        Assert.Equal([7], reply.Taken);
        Assert.Equal([4], OwnedBy(store, 1));
        Assert.Equal([7], OwnedBy(store, 2));
    }

    [Fact]
    public async Task ARefusedTakerWriteLeavesTheGiverClaimingAndCompletesNothing()
    {
        // The store refuses every write of cell server 2, as if its number had gone old in the store.
        var (store, map) = await StartedAsync((entry, fence) => entry.Server != 2 && Fencing.AcceptsWrite(entry, fence));
        var transit = new ClaimsInTransit();
        await ClaimHandOver.AnswerAsync(GiverReport(1), Verdict.Accepted, map, transit, store, CancellationToken.None);

        var refused = await ClaimHandOver.AnswerAsync(TakerReport(1), Verdict.Accepted, map, transit, store, CancellationToken.None);

        Assert.Equal(Verdict.Replaced, refused.Verdict);
        Assert.Equal([4, 7], OwnedBy(store, 1));
        Assert.Empty(OwnedBy(store, 2));

        var next = await ClaimHandOver.AnswerAsync(GiverReport(2), Verdict.Accepted, map, transit, store, CancellationToken.None);

        Assert.Empty(next.Taken);
        Assert.Equal([4, 7], OwnedBy(store, 1));
    }

    [Fact]
    public async Task AReportTheRegistryDidNotAcceptWritesNothing()
    {
        var (store, map) = await StartedAsync();
        var transit = new ClaimsInTransit();

        var reply = await ClaimHandOver.AnswerAsync(GiverReport(1), Verdict.Replaced, map, transit, store, CancellationToken.None);

        Assert.Equal(Verdict.Replaced, reply.Verdict);
        Assert.Empty(store.Owned);
        Assert.Empty(await store.HistoryAsync(CancellationToken.None));
    }

    [Fact]
    public async Task TheReplyCarriesTheServersCurrentNumberAndTheMap()
    {
        var (store, map) = await StartedAsync();

        var reply = await ClaimHandOver.AnswerAsync(new OwnedReport(2, 2, [], [], 3), Verdict.Accepted, map, new ClaimsInTransit(), store, CancellationToken.None);

        Assert.Equal(2, reply.Fence);
        Assert.Same(map, reply.Map);
        Assert.Equal(3, reply.Number);
    }
}
