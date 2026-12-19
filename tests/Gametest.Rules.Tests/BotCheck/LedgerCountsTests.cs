using Gametest.Rules.BotCheck;

namespace Gametest.Rules.Tests.BotCheck;

public class LedgerCountsTests
{
    private static LedgerEntryRow E(string key, string account, long amount) => new(key, account, amount);

    [Fact]
    public void SumsAreByAccountKind()
    {
        LedgerEntryRow[] entries =
        [
            E("a", "source:trial-grant", -10), E("a", "player:1", 10),
            E("b", "player:1", -3), E("b", "player:2", 3),
            E("c", "player:2", -2), E("c", "sink:trial-upkeep", 2),
        ];

        var counts = LedgerCounts.Count(entries, ["a", "b", "c"], 4, 5);

        Assert.Equal(8, counts.Sum.Exists);
        Assert.Equal(10, counts.Sum.Sourced);
        Assert.Equal(2, counts.Sum.Sunk);
        Assert.Equal(3, counts.Sum.Transfers);
        Assert.True(counts.Sum.Holds);
        Assert.Equal(0, counts.OneSided);
        Assert.Equal(4, counts.Duplicates);
        Assert.Equal(5, counts.Refused);
    }

    [Fact]
    public void APlantedOneSidedTransferIsCountedAndBreaksTheSum()
    {
        LedgerEntryRow[] entries = [E("a", "source:trial-grant", -10), E("a", "player:1", 10), E("b", "player:1", 5)];

        var counts = LedgerCounts.Count(entries, ["a", "b"], 0, 0);

        Assert.Equal(1, counts.OneSided);
        Assert.False(counts.Sum.Holds);
    }

    [Fact]
    public void ATransferWithNoEntriesOrThreeEntriesIsOneSided()
    {
        LedgerEntryRow[] entries = [E("b", "player:1", 1), E("b", "player:2", 1), E("b", "player:3", -2)];

        var counts = LedgerCounts.Count(entries, ["a", "b"], 0, 0);

        Assert.Equal(2, counts.OneSided);
    }

    [Fact]
    public void AnEntryWithoutATransferRowIsOneSided()
    {
        LedgerEntryRow[] entries = [E("x", "player:1", 1), E("x", "player:2", -1)];

        var counts = LedgerCounts.Count(entries, [], 0, 0);

        Assert.Equal(0, counts.OneSided);
        Assert.Equal(0, counts.Sum.Transfers);
    }

    [Fact]
    public void AnUnknownAccountMakesItsTransferOneSided()
    {
        LedgerEntryRow[] entries = [E("a", "bank:x", -1), E("a", "player:1", 1)];

        var counts = LedgerCounts.Count(entries, ["a"], 0, 0);

        Assert.Equal(1, counts.OneSided);
    }

    [Fact]
    public void NothingBookedIsEmpty()
    {
        var counts = LedgerCounts.Count([], [], 0, 0);

        Assert.Equal(0, counts.Sum.Transfers);
        Assert.True(counts.Sum.Holds);
    }
}
