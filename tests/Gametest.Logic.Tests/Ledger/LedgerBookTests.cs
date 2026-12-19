using Gametest.Logic.Ledger;

namespace Gametest.Logic.Tests.Ledger;

public class LedgerBookTests
{
    private static Transfer T(string key, string from, string to, long amount) => new(key, from, to, amount, "test");

    [Fact]
    public void AnEmptyBookHoldsAtZero()
    {
        var sum = new LedgerBook().Sum();
        Assert.Equal(new LedgerSum(0, 0, 0, 0), sum);
        Assert.True(sum.Holds);
    }

    [Fact]
    public void AGrantThenUpkeepLeavesFiveAndHolds()
    {
        var book = new LedgerBook();
        Assert.Equal(BookOutcome.Booked, book.Book(T("g1", "source:trial-grant", "player:1", 10)));
        Assert.Equal(BookOutcome.Booked, book.Book(T("u1", "player:1", "sink:trial-upkeep", 5)));
        var sum = book.Sum();
        Assert.Equal(new LedgerSum(5, 10, 5, 2), sum);
        Assert.True(sum.Holds);
        Assert.Equal(5, book.BalanceOf("player:1"));
        Assert.Equal(-10, book.BalanceOf("source:trial-grant"));
        Assert.Equal(5, book.BalanceOf("sink:trial-upkeep"));
    }

    [Fact]
    public void ABookedTransferIsExactlyTwoEntriesSummingToZero()
    {
        var book = new LedgerBook();
        book.Book(T("g1", "source:trial-grant", "player:1", 10));
        Assert.Equal(2, book.Entries.Count);
        Assert.Equal(("g1", "source:trial-grant", -10L), book.Entries[0]);
        Assert.Equal(("g1", "player:1", 10L), book.Entries[1]);
    }

    [Fact]
    public void TheSameKeyAgainIsADuplicateAndChangesNothing()
    {
        var book = new LedgerBook();
        book.Book(T("g1", "source:trial-grant", "player:1", 10));
        var before = book.Sum();
        Assert.Equal(BookOutcome.Duplicate, book.Book(T("g1", "source:trial-grant", "player:1", 10)));
        Assert.Equal(before, book.Sum());
        Assert.Equal(2, book.Entries.Count);
        Assert.Equal(10, book.BalanceOf("player:1"));
    }

    [Fact]
    public void ADuplicateKeyWithOtherFieldsIsStillADuplicate()
    {
        var book = new LedgerBook();
        book.Book(T("g1", "source:trial-grant", "player:1", 10));
        Assert.Equal(BookOutcome.Duplicate, book.Book(T("g1", "source:trial-grant", "player:2", 3)));
        Assert.Equal(0, book.BalanceOf("player:2"));
    }

    [Fact]
    public void AHolderWithThreePayingFiveLacksAndNothingChanges()
    {
        var book = new LedgerBook();
        book.Book(T("g1", "source:trial-grant", "player:1", 3));
        var before = book.Sum();
        Assert.Equal(BookOutcome.Lacking, book.Book(T("u1", "player:1", "sink:trial-upkeep", 5)));
        Assert.Equal(before, book.Sum());
        Assert.Equal(2, book.Entries.Count);
        Assert.Equal(3, book.BalanceOf("player:1"));
        Assert.Equal(0, book.BalanceOf("sink:trial-upkeep"));
    }

    [Fact]
    public void AHolderMayPayExactlyAllOfItsBalance()
    {
        var book = new LedgerBook();
        book.Book(T("g1", "source:trial-grant", "player:1", 5));
        Assert.Equal(BookOutcome.Booked, book.Book(T("u1", "player:1", "sink:trial-upkeep", 5)));
        Assert.Equal(0, book.BalanceOf("player:1"));
    }

    [Fact]
    public void AKeyRefusedForLackingMayBeBookedLater()
    {
        var book = new LedgerBook();
        Assert.Equal(BookOutcome.Lacking, book.Book(T("p1", "player:1", "player:2", 1)));
        book.Book(T("g1", "source:trial-grant", "player:1", 1));
        Assert.Equal(BookOutcome.Booked, book.Book(T("p1", "player:1", "player:2", 1)));
    }

    [Fact]
    public void AnUnnamedSourceIsRefusedAndNothingChanges()
    {
        var book = new LedgerBook();
        Assert.Equal(BookOutcome.UnknownAccount, book.Book(T("g1", "source:free-money", "player:1", 10)));
        Assert.Empty(book.Entries);
        Assert.Equal(new LedgerSum(0, 0, 0, 0), book.Sum());
    }

    [Fact]
    public void AnInvalidTransferIsRefusedAndNothingChanges()
    {
        var book = new LedgerBook();
        Assert.Equal(BookOutcome.Invalid, book.Book(T("g1", "source:trial-grant", "player:1", 0)));
        Assert.Empty(book.Entries);
        Assert.Equal(0, book.Sum().Transfers);
    }

    [Fact]
    public void AHolderPaysAnotherHolderWithoutChangingTheTotals()
    {
        var book = new LedgerBook();
        book.Book(T("g1", "source:trial-grant", "player:1", 10));
        Assert.Equal(BookOutcome.Booked, book.Book(T("h1", "player:1", "player:2", 4)));
        var sum = book.Sum();
        Assert.Equal(new LedgerSum(10, 10, 0, 2), sum);
        Assert.True(sum.Holds);
        Assert.Equal(6, book.BalanceOf("player:1"));
        Assert.Equal(4, book.BalanceOf("player:2"));
    }

    [Fact]
    public void ASourceMayPayASinkDirectly()
    {
        var book = new LedgerBook();
        Assert.Equal(BookOutcome.Booked, book.Book(T("s1", "source:trial-grant", "sink:trial-upkeep", 7)));
        var sum = book.Sum();
        Assert.Equal(new LedgerSum(0, 7, 7, 1), sum);
        Assert.True(sum.Holds);
    }

    [Fact]
    public void TheSumHoldsAfterAMixOfBookedAndRefusedTransfers()
    {
        var book = new LedgerBook();
        for (var p = 1; p <= 5; p++)
        {
            book.Book(T($"g{p}", "source:trial-grant", LedgerAccount.Player(p), 10));
        }

        for (var p = 1; p <= 5; p++)
        {
            book.Book(T($"h{p}", LedgerAccount.Player(p), LedgerAccount.Player((p % 5) + 1), p));
            book.Book(T($"u{p}", LedgerAccount.Player(p), "sink:trial-upkeep", 8));
            book.Book(T($"bad{p}", "source:free-money", LedgerAccount.Player(p), 1));
            book.Book(T($"g{p}", "source:trial-grant", LedgerAccount.Player(p), 10));
        }

        var sum = book.Sum();
        Assert.True(sum.Holds);
        Assert.Equal(50, sum.Sourced);
        Assert.Equal(sum.Exists, sum.Sourced - sum.Sunk);
        Assert.Equal(0, book.Entries.Sum(e => e.Amount));
        Assert.All(book.Entries.GroupBy(e => e.Key), g => Assert.Equal(2, g.Count()));
    }

    [Fact]
    public void AOneSidedPlantedBalanceIsReportedAsNotHolding()
    {
        // A holds-check that only looks at the book's own totals cannot see a planted entry; the sum shows it.
        var sum = new LedgerSum(Exists: 11, Sourced: 10, Sunk: 0, Transfers: 1);
        Assert.False(sum.Holds);
    }
}
