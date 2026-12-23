using Gametest.Logic.Ledger;

namespace Gametest.Logic.Tests.Ledger;

// A booking of several legs: ore one way and cells the other, both or neither.
public class TransferLegsTests
{
    private static Transfer Sale(string key = "sell-1", int ore = 100, int wh = 6_000) =>
        new(key, "player:1", "actor:buyer", ore, "sold", LedgerAssets.Ore) { And = [new("actor:buyer", "player:1", wh, LedgerAssets.Cells)] };

    private static LedgerBook Book(int ore = 100, int treasury = 20_000)
    {
        var book = new LedgerBook();
        Assert.Equal(BookOutcome.Booked, book.Book(new("fill", "source:world-ore", "player:1", ore, "x", LedgerAssets.Ore)));
        Assert.Equal(BookOutcome.Booked, book.Book(new("capital", "source:world-capital", "actor:buyer", treasury, "x")));
        return book;
    }

    [Fact]
    public void BothLegsAreBookedUnderOneKeyOnce()
    {
        var book = Book();

        Assert.Equal(BookOutcome.Booked, book.Book(Sale()));
        Assert.Equal(BookOutcome.Duplicate, book.Book(Sale()));

        Assert.Equal(0, book.BalanceOf("player:1", LedgerAssets.Ore));
        Assert.Equal(6_000, book.BalanceOf("player:1"));
        Assert.Equal(100, book.BalanceOf("actor:buyer", LedgerAssets.Ore));
        Assert.Equal(14_000, book.BalanceOf("actor:buyer"));
        Assert.Equal(4, book.Entries.Count(e => e.Key == "sell-1"));
        Assert.True(book.Sum().Holds);
        Assert.True(book.Sum(LedgerAssets.Ore).Holds);
        Assert.Equal(20_000, book.Sum().Exists);
    }

    [Theory]
    [InlineData(99, 20_000)]
    [InlineData(100, 5_999)]
    public void WhenEitherSideLacksNothingMoves(int ore, int treasury)
    {
        var book = Book(ore, treasury);

        Assert.Equal(BookOutcome.Lacking, book.Book(Sale()));

        Assert.Equal(ore, book.BalanceOf("player:1", LedgerAssets.Ore));
        Assert.Equal(treasury, book.BalanceOf("actor:buyer"));
        Assert.Equal(0, book.BalanceOf("player:1"));
        Assert.Equal(BookOutcome.Booked, book.Book(Sale(ore: 1, wh: 60)));
    }

    [Fact]
    public void ALegMayGiveWhatAnEarlierLegBrought()
    {
        var book = Book();
        var through = new Transfer("t", "actor:buyer", "player:1", 500, "x") { And = [new("player:1", "player:2", 500, LedgerAssets.Cells)] };

        Assert.Equal(BookOutcome.Booked, book.Book(through));
        Assert.Equal(500, book.BalanceOf("player:2"));
        Assert.Equal(0, book.BalanceOf("player:1"));
    }

    [Theory]
    [InlineData("source:world-capital", "player:1", 5, "cells", BookOutcome.Invalid)]
    [InlineData("actor:buyer", "actor:buyer", 5, "cells", BookOutcome.Invalid)]
    [InlineData("actor:buyer", "player:1", 0, "cells", BookOutcome.Invalid)]
    [InlineData("actor:buyer", "player:1", 1, "crate-1", BookOutcome.Invalid)]
    [InlineData("actor:nobody", "player:1", 5, "cells", BookOutcome.UnknownAccount)]
    [InlineData("actor:buyer", "sink:lost", 5, "ore", BookOutcome.Booked)]
    public void EveryLegIsHeldToTheRules(string from, string to, long amount, string asset, BookOutcome outcome) =>
        Assert.Equal(outcome, Transfer.Check(Sale() with { And = [new(from, to, amount, asset)] }));

    [Fact]
    public void AKeyMovesFourLegsAtMost()
    {
        var leg = new TransferLeg("actor:buyer", "player:1", 1, LedgerAssets.Cells);

        Assert.Equal(BookOutcome.Booked, Transfer.Check(Sale() with { And = [leg, leg, leg] }));
        Assert.Equal(BookOutcome.Invalid, Transfer.Check(Sale() with { And = [leg, leg, leg, leg] }));
        Assert.Equal(BookOutcome.Invalid, Transfer.Check(Sale() with { And = null! }));
    }

    [Fact]
    public void TheHoldingsAreWhatPlayersAndActorsHave()
    {
        var book = Book();
        book.Book(new("charge", "source:world-charged", "thing:7", 1_000, "x"));
        book.Book(new("crate", "source:world-placed", "player:1", 1, "x", "crate-7"));
        book.Book(Sale());

        Assert.Equal(
            [
                new LedgerHolding("actor:buyer", "cells", 14_000),
                new LedgerHolding("actor:buyer", "ore", 100),
                new LedgerHolding("player:1", "cells", 6_000),
            ],
            book.Holdings());
    }

    [Fact]
    public void AnActorIsNamedAndHoldsCellsAndOreOnly()
    {
        Assert.True(LedgerAccount.TryParse("actor:buyer", out var account));
        Assert.Equal((AccountKind.Actor, "buyer", "actor:buyer"), (account.Kind, account.Name, account.ToString()));
        Assert.True(account.IsHolder);
        Assert.True(LedgerNames.IsNamed(account));
        Assert.False(LedgerAccount.TryParse("actor:", out _));
        Assert.Equal("actor:buyer", LedgerAccount.Actor("buyer"));
        Assert.Equal(BookOutcome.Invalid, Transfer.Check(new("c", "player:1", "actor:buyer", 1, "x", "crate-1")));
    }
}
