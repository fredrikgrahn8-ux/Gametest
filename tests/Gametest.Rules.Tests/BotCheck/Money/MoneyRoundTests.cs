using Gametest.Logic.Ledger;
using Gametest.Rules.BotCheck.Money;
using Gametest.Rules.Protocol;

namespace Gametest.Rules.Tests.BotCheck.Money;

// Where the cells and the ore came from and are, from the ledger's rows: what came in by the entries, what is left by the
// stored balances.
public class MoneyRoundTests
{
    private static readonly MoneyRound Cells = MoneyRound.Of(MoneyRows.Evening, LedgerAssets.Cells);

    [Fact]
    public void AnEveningAddsUp()
    {
        Assert.Equal(
            [
                new("source:starting-kit", "starting kit", 2_000),
                new("source:world-capital", "set aside by the foundry", 48_000),
                new("source:world-capital", "starting capital", 20_000),
            ],
            Cells.CameIn.OrderBy(l => l.Account, StringComparer.Ordinal).ThenBy(l => l.Way, StringComparer.Ordinal));
        Assert.Equal(0, Cells.Off);
        Assert.Equal(70_000, Cells.Left.Sum(l => l.Amount) + Cells.UsedUp.Sum(l => l.Amount));
        Assert.Equal((48_000, 19_965, 35, 0), (LeftAt(Cells, "player:1"), LeftAt(Cells, "player:2"), LeftAt(Cells, "actor:buyer"), LeftAt(Cells, "order:1")));
        var lamps = Assert.Single(Cells.UsedUp);
        Assert.Equal(("sink:burned", "burned"), (lamps.Account, lamps.Way));
        Assert.InRange(lamps.Amount, 200, 600);
        Assert.Empty(Cells.At);
        Assert.Empty(Cells.Unbalanced);
        Assert.Empty(Cells.WithoutName);
        Assert.True(Cells.Holds);
    }

    [Fact]
    public void AMissingCellIsFoundAndItsHolderNamed()
    {
        var round = MoneyRound.Of(MoneyRows.Evening.Stored("player:1", -1_000), LedgerAssets.Cells);

        Assert.Equal(1_000, round.Off);
        Assert.Equal([new("player:1", 48_000, 47_000)], round.At);
        Assert.False(round.Holds);
    }

    [Fact]
    public void ACellTooManyIsFoundToo()
    {
        var round = MoneyRound.Of(MoneyRows.Evening.Stored("player:1", 1_000), LedgerAssets.Cells);

        Assert.Equal(-1_000, round.Off);
        Assert.Equal([new("player:1", 48_000, 49_000)], round.At);
        Assert.False(round.Holds);
    }

    [Fact]
    public void TwoFaultsThatHideEachOtherAreBothFound()
    {
        var round = MoneyRound.Of(MoneyRows.Evening.Stored("player:1", -1_000).Stored("player:2", 1_000), LedgerAssets.Cells);

        Assert.Equal(0, round.Off);
        Assert.Equal([new("player:1", 48_000, 47_000), new("player:2", 19_965, 20_965)], round.At);
        Assert.False(round.Holds);
    }

    // An account that lost its row, or has one that nothing was ever booked to.
    [Fact]
    public void ABalanceThatIsGoneOrFromNowhereIsFound()
    {
        var rows = MoneyRows.Evening;
        rows = rows with { Balances = [.. rows.Balances.Where(b => b.Account != "actor:buyer" || b.Asset != "cells"), new("player:9", 5)] };

        var round = MoneyRound.Of(rows, LedgerAssets.Cells);

        Assert.Equal([new("actor:buyer", 35, 0), new("player:9", 0, 5)], round.At);
        Assert.Equal(30, round.Off);
    }

    // A source's own balance is stored as well, and is in no sum on the page.
    [Fact]
    public void ASourceWhoseBalanceIsWrongIsFound()
    {
        var round = MoneyRound.Of(MoneyRows.Evening.Stored("source:world-capital", 7), LedgerAssets.Cells);

        Assert.Equal((0, "source:world-capital"), (round.Off, Assert.Single(round.At).Account));
        Assert.False(round.Holds);
    }

    [Fact]
    public void ABookingWithOneSideIsRed()
    {
        var rows = MoneyRows.Evening;
        var lost = rows.Entries.Last(e => e is { Account: "player:2", Asset: "cells" });

        var round = MoneyRound.Of(rows with { Entries = [.. rows.Entries.Where(e => e != lost)] }, LedgerAssets.Cells);

        Assert.Equal([lost.Key], round.Unbalanced);
        Assert.False(round.Holds);
        Assert.Empty(MoneyRound.Of(rows with { Entries = [.. rows.Entries.Where(e => e != lost)] }, LedgerAssets.Ore).Unbalanced);
    }

    // Both sides are there, but they are not what the booking says.
    [Fact]
    public void ABookingWhoseSidesAreNotItsOwnIsRed()
    {
        var rows = MoneyRows.Evening;
        var sold = rows.Transfers.First(t => t is { From: "actor:buyer", Asset: "cells" });

        var round = MoneyRound.Of(rows with { Transfers = [.. rows.Transfers.Select(t => t == sold ? t with { Amount = 1 } : t)] }, LedgerAssets.Cells);

        Assert.Equal([sold.Key], round.Unbalanced);
    }

    [Fact]
    public void AWayWithoutANameIsShownAndIsRed()
    {
        var round = MoneyRound.Of(MoneyRows.Evening.Booked(new BookRequest("gift-1", "player:1", "player:2", 3_000, "gift")), LedgerAssets.Cells);

        Assert.Equal([new("player:2", "gift", 3_000)], round.WithoutName);
        Assert.True(round.Holds);
    }

    [Fact]
    public void AnAccountWithoutANameIsShownToo()
    {
        var round = MoneyRound.Of(MoneyRows.Evening.Booked(new BookRequest("sell-9", "player:1", "actor:smith", 3_000, "sold at the counter")), LedgerAssets.Cells);

        Assert.Equal([new("actor:smith", string.Empty, 3_000)], round.WithoutName);
    }

    [Fact]
    public void ThePayIsReadFromTheLedger() => Assert.Equal(
        [new("player:1", "delivered on the order", 48_000), new("player:2", "sold at the counter", 19_965)],
        Cells.Paid);

    [Fact]
    public void PayIsReadFromTheLegsHoweverManyShareIt()
    {
        BookRequest paid = new("deliver-1-1-1-1-1", "player:1", "actor:foundry", 600, "delivered on the order", LedgerAssets.Ore)
        {
            And = [new("order:1", "player:1", 30_000, LedgerAssets.Cells), new("order:1", "player:2", 18_000, LedgerAssets.Cells)],
        };

        var round = MoneyRound.Of(MoneyRows.Of([(paid, MoneyRows.T)]), LedgerAssets.Cells);

        Assert.Equal([new("player:1", "delivered on the order", 30_000), new("player:2", "delivered on the order", 18_000)], round.Paid);
    }

    [Fact]
    public void OreIsCountedTheSameWay()
    {
        var ore = MoneyRound.Of(MoneyRows.Evening, LedgerAssets.Ore);

        Assert.Equal([new("source:world-ore", "world filled", 1_000)], ore.CameIn);
        Assert.Equal(
            [new("actor:buyer", string.Empty, 377), new("actor:foundry", string.Empty, 600), new("player:2", string.Empty, 23)],
            ore.Left.Where(l => l.Amount != 0));
        Assert.Equal([new("actor:buyer", "sold at the counter", 377), new("actor:foundry", "delivered on the order", 600)], ore.Paid);
        Assert.Empty(ore.UsedUp);
        Assert.Equal(0, ore.Off);
        Assert.True(ore.Holds);
        Assert.Empty(ore.WithoutName);
    }

    [Fact]
    public void AnEmptyLedgerIsAnEmptyRound()
    {
        var round = MoneyRound.Of(MoneyRows.Of([]), LedgerAssets.Cells);

        Assert.Empty(round.CameIn.Concat(round.UsedUp).Concat(round.Left).Concat(round.Paid));
        Assert.True(round.Holds);
    }

    // The ledger agrees with itself, and yet no one can pay with what it has not.
    [Fact]
    public void ABalanceBelowZeroIsFoundThoughTheSumHolds()
    {
        var rows = MoneyRows.Evening.Booked(new BookRequest("sell-2-1-10-99", "player:2", "actor:buyer", 50, "sold at the counter", LedgerAssets.Ore)
        {
            And = [new("actor:buyer", "player:2", 5_000, LedgerAssets.Cells)],
        });

        var (cells, ore) = (MoneyRound.Of(rows, LedgerAssets.Cells), MoneyRound.Of(rows, LedgerAssets.Ore));

        Assert.True(cells.Holds && ore.Holds);
        Assert.Equal([new("actor:buyer", string.Empty, -4_965)], cells.OutOfBounds);
        Assert.Equal([new("player:2", string.Empty, -27)], ore.OutOfBounds);
        Assert.Empty(Cells.OutOfBounds);
    }

    [Fact]
    public void ASourceThatTookBackMoreThanItGaveAndASinkThatGaveMoreAreFoundToo()
    {
        var rows = MoneyRows.Evening
            .Booked(new BookRequest("x-1", "player:1", "source:gifts", 5_000, "starting kit"))
            .Booked(new BookRequest("x-2", "sink:mended", "player:1", 3_000, "starting kit"));

        Assert.Equal([new("sink:mended", string.Empty, -3_000), new("source:gifts", string.Empty, 5_000)], MoneyRound.Of(rows, LedgerAssets.Cells).OutOfBounds);
    }

    [Fact]
    public void WhoGaveTheOreIsReadFromTheLegs() => Assert.Equal(
        [new("player:1", "delivered on the order", 500), new("player:2", "delivered on the order", 100), new("player:2", "sold at the counter", 377)],
        MoneyRound.Of(MoneyRows.Evening, LedgerAssets.Ore).Given);

    private static long LeftAt(MoneyRound round, string account) => Assert.Single(round.Left, l => l.Account == account).Amount;
}
