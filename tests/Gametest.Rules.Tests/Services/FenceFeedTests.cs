using Gametest.Rules.Ledger;
using Gametest.Rules.Protocol;
using Gametest.Rules.Saving;
using Gametest.Rules.Services;
using Gametest.Services.Economy;
using Gametest.Services.Saving;

namespace Gametest.Rules.Tests.Services;

public class FenceFeedTests
{
    private static readonly PartitionMap Map = new(3, [], 1, [new ServerFence(1, 5, 5, true)]);

    private static IFenceKeeper[] Keepers() => [new EconomyModule(new MemoryLedgerStore()), new SavingModule(new MemorySaveStore())];

    [Fact]
    public void APartitionChangeFencesTheLedgerAndTheSaving()
    {
        var keepers = Keepers();
        var said = new HashSet<string>();

        var lines = FenceFeed.Take(keepers, Codec.EncodeInternal(new PartitionChanged(Map, [])), said);

        Assert.Equal(
            ["ledger: fencing numbers from the map of version 3, 1 cell servers", "saving: fencing numbers from the map of version 3, 1 cell servers"],
            lines);
        Assert.All(keepers, k => Assert.False(k.Fences.Accepts(1, 5)));
    }

    [Fact]
    public void ASecondMapIsNotSaidAgain()
    {
        var keepers = Keepers();
        var said = new HashSet<string>();
        var data = Codec.EncodeInternal(new PartitionChanged(Map, []));
        FenceFeed.Take(keepers, data, said);

        Assert.Empty(FenceFeed.Take(keepers, data, said));
    }

    [Fact]
    public void ABareMapIsTakenTheSameWay()
    {
        var keepers = Keepers();

        var lines = FenceFeed.Take(keepers, Codec.EncodeInternal(Map), new HashSet<string>());

        Assert.Equal(2, lines.Count);
        Assert.All(keepers, k => Assert.False(k.Fences.Accepts(1, 5)));
    }

    [Fact]
    public void BadBytesTakeNothing()
    {
        var keepers = Keepers();

        Assert.Empty(FenceFeed.Take(keepers, [1, 2, 3], new HashSet<string>()));
        Assert.All(keepers, k => Assert.True(k.Fences.Accepts(1, 5)));
    }
}
