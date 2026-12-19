using Gametest.Rules.BotCheck;

namespace Gametest.Rules.Tests.BotCheck;

public class LedgerCountsTests
{
    private static LedgerEntryRow E(string key, string account, long amount) => new(key, account, amount);

    private static LedgerTransferRow T(string key, string from, string to, long amount) => new(key, from, to, amount);

    private static LedgerBalanceRow B(string account, long balance) => new(account, balance);

    private static (LedgerEntryRow[] Entries, LedgerTransferRow[] Transfers, LedgerBalanceRow[] Balances) Fine() =>
    (
        [
            E("a", "source:trial-grant", -10), E("a", "player:1", 10),
            E("b", "player:1", -3), E("b", "player:2", 3),
            E("c", "player:2", -2), E("c", "sink:trial-upkeep", 2),
        ],
        [T("a", "source:trial-grant", "player:1", 10), T("b", "player:1", "player:2", 3), T("c", "player:2", "sink:trial-upkeep", 2)],
        [B("source:trial-grant", -10), B("player:1", 7), B("player:2", 1), B("sink:trial-upkeep", 2)]
    );

    [Fact]
    public void SumsAreByAccountKindAndExistsComesFromTheBalances()
    {
        var (entries, transfers, balances) = Fine();

        var counts = LedgerCounts.Count(entries, transfers, balances, 4, 5);

        Assert.Equal(8, counts.Sum.Exists);
        Assert.Equal(10, counts.Sum.Sourced);
        Assert.Equal(2, counts.Sum.Sunk);
        Assert.Equal(3, counts.Sum.Transfers);
        Assert.True(counts.Sum.Holds);
        Assert.Equal(0, counts.OneSided);
        Assert.Equal(0, counts.BalancesDiffer);
        Assert.Equal(4, counts.Duplicates);
        Assert.Equal(5, counts.Refused);
    }

    [Fact]
    public void ABalanceWrittenWrongIsReportedAndBreaksTheSum()
    {
        var (entries, transfers, _) = Fine();
        LedgerBalanceRow[] balances = [B("source:trial-grant", -10), B("player:1", 8), B("player:2", 1), B("sink:trial-upkeep", 2)];

        var counts = LedgerCounts.Count(entries, transfers, balances, 0, 0);

        Assert.Equal(1, counts.BalancesDiffer);
        Assert.False(counts.Sum.Holds);
        Assert.Equal(0, counts.OneSided);
    }

    [Fact]
    public void AnAccountInOnlyOneOfTheTwoIsReported()
    {
        var (entries, transfers, balances) = Fine();

        var missing = LedgerCounts.Count(entries, transfers, balances.Where(b => b.Account != "player:2").ToArray(), 0, 0);
        var extra = LedgerCounts.Count(entries, transfers, [.. balances, B("player:9", 4)], 0, 0);

        Assert.Equal(1, missing.BalancesDiffer);
        Assert.Equal(1, extra.BalancesDiffer);
    }

    [Fact]
    public void ATransferAmountThatDiffersFromItsEntriesIsReported()
    {
        var (entries, _, balances) = Fine();
        LedgerTransferRow[] transfers = [T("a", "source:trial-grant", "player:1", 11), T("b", "player:1", "player:2", 3), T("c", "player:2", "sink:trial-upkeep", 2)];

        var counts = LedgerCounts.Count(entries, transfers, balances, 0, 0);

        Assert.Equal(1, counts.BalancesDiffer);
        Assert.Equal(0, counts.OneSided);
    }

    [Fact]
    public void APlantedOneSidedTransferIsCounted()
    {
        LedgerEntryRow[] entries = [E("a", "source:trial-grant", -10), E("a", "player:1", 10), E("b", "player:1", 5)];
        LedgerTransferRow[] transfers = [T("a", "source:trial-grant", "player:1", 10), T("b", "player:2", "player:1", 5)];
        LedgerBalanceRow[] balances = [B("source:trial-grant", -10), B("player:1", 15)];

        var counts = LedgerCounts.Count(entries, transfers, balances, 0, 0);

        Assert.Equal(1, counts.OneSided);
        Assert.False(counts.Sum.Holds);
    }

    [Fact]
    public void ATransferWithNoEntriesOrThreeEntriesIsOneSided()
    {
        LedgerEntryRow[] entries = [E("b", "player:1", 1), E("b", "player:2", 1), E("b", "player:3", -2)];
        LedgerTransferRow[] transfers = [T("a", "player:1", "player:2", 1), T("b", "player:1", "player:2", 1)];

        var counts = LedgerCounts.Count(entries, transfers, [], 0, 0);

        Assert.Equal(2, counts.OneSided);
    }

    [Fact]
    public void AnEntryPairWithoutATransferRowIsNotOneSidedAndNotATransfer()
    {
        LedgerEntryRow[] entries = [E("x", "source:s", -1), E("x", "player:1", 1)];

        var counts = LedgerCounts.Count(entries, [], [B("source:s", -1), B("player:1", 1)], 0, 0);

        Assert.Equal(0, counts.Sum.Transfers);
        Assert.Equal(0, counts.OneSided);
    }

    [Fact]
    public void AHolderBelowZeroIsOutOfBounds()
    {
        var counts = LedgerCounts.Count([], [], [B("player:1", -1), B("player:2", 0)], 0, 0);

        Assert.Equal(1, counts.OutOfBounds);
    }

    [Fact]
    public void ASourceAboveZeroAndASinkBelowZeroAreOutOfBounds()
    {
        var counts = LedgerCounts.Count([], [], [B("source:s", 1), B("sink:k", -1), B("source:t", -5), B("sink:j", 5)], 0, 0);

        Assert.Equal(2, counts.OutOfBounds);
    }

    [Fact]
    public void ACorrectLedgerHasNothingOutOfBounds()
    {
        var (entries, transfers, balances) = Fine();

        Assert.Equal(0, LedgerCounts.Count(entries, transfers, balances, 0, 0).OutOfBounds);
    }

    [Fact]
    public void AnUnknownAccountMakesItsTransferOneSided()
    {
        LedgerEntryRow[] entries = [E("a", "bank:x", -1), E("a", "player:1", 1)];

        var counts = LedgerCounts.Count(entries, [T("a", "bank:x", "player:1", 1)], [B("bank:x", -1), B("player:1", 1)], 0, 0);

        Assert.Equal(1, counts.OneSided);
    }

    [Fact]
    public void NothingBookedIsEmpty()
    {
        var counts = LedgerCounts.Count([], [], [], 0, 0);

        Assert.Equal(0, counts.Sum.Transfers);
        Assert.True(counts.Sum.Holds);
    }
}
