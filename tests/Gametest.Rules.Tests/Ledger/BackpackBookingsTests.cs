using Gametest.Logic.Ledger;
using Gametest.Logic.Outposts;
using Gametest.Logic.Work;
using Gametest.Rules.Ledger;
using Gametest.Rules.Protocol;

namespace Gametest.Rules.Tests.Ledger;

// The backpack left where its owner fell, in the ledger's own book: whatever happens, nothing is made and nothing is lost.
public class BackpackBookingsTests
{
    private const int Torch = 100_012;
    private const int Pack = 100_013;
    private static readonly BookedBy By = new(1, 10);
    private static readonly BookedBy Next = new(2, 11);
    private static readonly int First = Backpacks.IdOf(1, 1);
    private static readonly (int XCm, int ZCm) Fell = (-700, 81_000);
    private static readonly int[] Both = [Torch, Pack];

    private static BookOutcome Book(LedgerBook book, BookRequest b) => book.Book(
        new(b.Key, b.From, b.To, b.Amount, b.Reason, b.Asset)
        {
            And = [.. b.And.Select(l => new TransferLeg(l.From, l.To, l.Amount, l.Asset))],
            Expects = [.. b.Expects.Select(x => new ExpectedBalance(x.Account, x.Asset, x.Balance))],
        },
        b.XCm,
        b.ZCm);

    // Player 1 with 500 ore, the torch and a full pack, player 2 with 500 ore, and the first backpack of each.
    private static LedgerBook AtTheSilo()
    {
        var book = new LedgerBook();
        foreach (var booking in new[]
        {
            ThingBookings.FillSilo(), ThingBookings.TakeOre(1, 500), ThingBookings.TakeOre(2, 500), BackpackBookings.First(1), BackpackBookings.First(2),
        }.Concat(OutpostBookings.StockLocker(1)).Append(OutpostBookings.TakeFromLocker(Torch, 1, 5)).Append(OutpostBookings.TakeFromLocker(Pack, 1, 6)))
        {
            Assert.Equal((booking.Key, BookOutcome.Booked), (booking.Key, Book(book, booking)));
        }

        return book;
    }

    private static string[] Owned(LedgerBook book, string account) => [.. book.Things().Where(t => t.Owner == account).Select(t => t.Asset)];

    private static long Ore(LedgerBook book, string account) => book.BalanceOf(account, LedgerAssets.Ore);

    private static readonly string Inside = LedgerAccount.Thing(First);

    // Every ore, cell and thing there is, wherever it is: the same before and after anything here.
    private static (long Ore, long Cells, string Things) All(LedgerBook book)
    {
        Assert.True(book.Sum(LedgerAssets.Ore).Holds && book.Sum().Holds);
        return (book.Sum(LedgerAssets.Ore).Exists, book.Sum().Exists, string.Join(' ', book.Things().Select(t => t.Asset)));
    }

    [Fact]
    public void AFallLeavesAllOfItInOneBackpackAtThePlace()
    {
        var book = AtTheSilo();
        var before = All(book);

        Assert.Equal(BookOutcome.Booked, Book(book, BackpackBookings.Leave(First, true, Fell, 500, Both, By, 100)));

        Assert.Equal((0, 500), (Ore(book, "player:1"), Ore(book, Inside)));
        Assert.Empty(Owned(book, "player:1"));
        Assert.Equal([LedgerAssets.Crate(Torch), LedgerAssets.Crate(Pack)], Owned(book, Inside));
        Assert.Contains(new ThingHolding(LedgerAssets.Crate(First), LedgerAccount.Ground, Fell.XCm, Fell.ZCm, Placed: 1), book.Things());
        Assert.Contains(new LedgerHolding(Inside, LedgerAssets.Ore, 500), book.Holdings());
        Assert.Equal(1_000, book.Things().Single(t => t.Asset == LedgerAssets.Crate(Pack)).ChargeWh);
        Assert.Equal(before, All(book));
    }

    // The answer was lost and it is sent again, or the server fell and the next one, that does not know, books it anew.
    [Fact]
    public void TheSameFallBookedTwiceIsBookedOnce()
    {
        var book = AtTheSilo();
        var fall = BackpackBookings.Leave(First, true, Fell, 500, Both, By, 100);
        Assert.Equal(BookOutcome.Booked, Book(book, fall));
        var after = (All(book), book.Entries.Count);

        Assert.Equal(BookOutcome.Duplicate, Book(book, fall));
        Assert.Equal(BookOutcome.Changed, Book(book, BackpackBookings.Leave(First, true, Fell, 500, Both, Next, 130)));
        Assert.Equal(BookOutcome.Lacking, Book(book, BackpackBookings.Leave(First, true, Fell, 0, Both, Next, 131)));
        Assert.Equal(BookOutcome.Lacking, Book(book, BackpackBookings.Leave(Backpacks.IdOf(1, 2), false, Fell, 0, Both, Next, 132)));

        Assert.Equal(after, (All(book), book.Entries.Count));
        Assert.Empty(Owned(book, "player:1"));
    }

    // The cell server's copy is behind: a thing or some ore it does not have. Then nothing at all moves, and the key is free.
    [Theory]
    [InlineData(499, Torch, BookOutcome.Changed)]
    [InlineData(501, Torch, BookOutcome.Changed)]
    [InlineData(500, 100_011, BookOutcome.Lacking)]
    public void AFallReckonedWrongMovesNothing(int ore, int thing, BookOutcome outcome)
    {
        var book = AtTheSilo();
        var entries = book.Entries.Count;

        Assert.Equal(outcome, Book(book, BackpackBookings.Leave(First, true, Fell, ore, [Pack, thing], By, 100)));

        Assert.Equal((entries, 500L), (book.Entries.Count, Ore(book, "player:1")));
        Assert.Equal(BookOutcome.Booked, Book(book, BackpackBookings.Leave(First, true, Fell, 500, Both, By, 100)));
    }

    [Fact]
    public void AComradeTakesAPartAndTheRestLiesThere()
    {
        var book = AtTheSilo();
        var before = All(book);
        Book(book, BackpackBookings.Leave(First, true, Fell, 500, Both, By, 100));

        Assert.Equal(BookOutcome.Booked, Book(book, BackpackBookings.Take(First, 500, Both, 2, 240, [Torch], By, 200)));

        Assert.Equal((740, 260), (Ore(book, "player:2"), Ore(book, Inside)));
        Assert.Contains(LedgerAssets.Crate(Torch), Owned(book, "player:2"));
        Assert.Contains(LedgerAssets.Crate(First), Owned(book, LedgerAccount.Ground));

        Assert.Equal(BookOutcome.Booked, Book(book, BackpackBookings.Take(First, 260, [Pack], 2, 260, [Pack], By, 210)));

        Assert.Equal((1_000, 0), (Ore(book, "player:2"), Ore(book, Inside)));
        Assert.Contains(LedgerAssets.Crate(First), Owned(book, "player:1"));
        Assert.Empty(Owned(book, Inside));
        Assert.Equal(before, All(book));
    }

    // Two press at the same moment, on two servers that both see it whole: one gets it and the other hears that it changed,
    // even when they would have taken different things; else an emptied backpack would be left lying.
    [Theory]
    [InlineData(500, 0)]
    [InlineData(240, 260)]
    [InlineData(0, 0)]
    public void OfTwoThatEmptyAtTheSameMomentOneIsBooked(int takesOne, int takesOther)
    {
        var book = AtTheSilo();
        var before = All(book);
        Book(book, BackpackBookings.Leave(First, true, Fell, 500, Both, By, 100));

        var outcomes = new[]
        {
            Book(book, BackpackBookings.Take(First, 500, Both, 1, takesOne, [Torch], By, 200)),
            Book(book, BackpackBookings.Take(First, 500, Both, 2, takesOther, [Pack], Next, 200)),
        };

        Assert.Equal([BookOutcome.Booked, BookOutcome.Changed], outcomes);
        Assert.Equal((500 - takesOne, 500), (Ore(book, Inside), Ore(book, "player:2")));
        Assert.Equal(before, All(book));
    }

    // Each fall leaves one, and each lies until it is empty; what is made anew is the backpack and nothing in it.
    [Fact]
    public void ASecondFallLeavesASecondBackpack()
    {
        var book = AtTheSilo();
        Book(book, BackpackBookings.Leave(First, true, Fell, 500, [Torch], By, 100));
        var (ore, cells, _) = All(book);
        var second = Backpacks.IdOf(1, 2);

        Assert.Equal(BookOutcome.Booked, Book(book, BackpackBookings.Leave(second, false, (5, 6), 0, [Pack], By, 900)));

        Assert.Equal([(LedgerAssets.Crate(First), 1), (LedgerAssets.Crate(second), 2)], book.Things().Where(t => t.Owner == LedgerAccount.Ground).Select(t => (t.Asset, t.Placed)));
        Assert.Equal((500, 0), (Ore(book, Inside), Ore(book, LedgerAccount.Thing(second))));
        var all = All(book);
        Assert.Equal((ore, cells), (all.Ore, all.Cells));
        Assert.Equal(BookOutcome.Duplicate, Book(book, BackpackBookings.Leave(second, false, (5, 6), 0, [Pack], By, 901)));

        // The first is emptied and left again: now it is the one left last.
        Book(book, BackpackBookings.Take(First, 500, [Torch], 1, 500, [Torch], By, 950));
        Book(book, BackpackBookings.Leave(First, true, Fell, 500, [Torch], By, 960));
        Assert.Equal([3, 2], book.Things().Where(t => t.Owner == LedgerAccount.Ground).Select(t => t.Placed));
    }

    [Fact]
    public void AHundredFallsAndEmptyingsMakeNothing()
    {
        var book = AtTheSilo();
        var before = All(book);
        for (var i = 0; i < 100; i++)
        {
            Assert.Equal(BookOutcome.Booked, Book(book, BackpackBookings.Leave(First, true, Fell, 500, Both, By, (uint)(1_000 + (i * 10)))));
            Assert.Equal(BookOutcome.Booked, Book(book, BackpackBookings.Take(First, 500, Both, 1, 500, Both, By, (uint)(1_005 + (i * 10)))));
            Assert.Equal(before, All(book));
        }

        Assert.Equal((1, 1), (book.Sum(LedgerAssets.Crate(First)).Sourced, book.Sum(LedgerAssets.Crate(First)).Exists));
    }

    [Theory]
    [InlineData("player:1", "player:2")]
    [InlineData("player:1", "locker:1")]
    [InlineData("player:1", "vault")]
    [InlineData("player:1", "sink:lost")]
    [InlineData("ground", "player:2")]
    [InlineData("source:starting-kit", "player:2")]
    public void ABackpackIsItsOwnersAloneAndIsNeitherGivenNorSold(string from, string to) =>
        Assert.Equal(BookOutcome.Invalid, Transfer.Check(new("k", from, to, 1, "x", LedgerAssets.Crate(First))));

    [Fact]
    public void ThingsLieInABackpackAndInTheSiloAndInNothingElse()
    {
        static BookOutcome Into(int thing, int account) => Transfer.Check(new("k", "player:1", LedgerAccount.Thing(account), 1, "x", LedgerAssets.Crate(thing)));

        Assert.Equal(BookOutcome.Booked, Into(Torch, First));
        Assert.Equal(BookOutcome.Invalid, Into(Torch, Pack));
        Assert.Equal(BookOutcome.Booked, Into(Torch, Silo.ThingId));
        Assert.Equal(BookOutcome.Invalid, Into(Backpacks.IdOf(1, 2), Silo.ThingId));
        Assert.Equal(BookOutcome.Invalid, Into(Backpacks.IdOf(1, 2), First));
        Assert.Equal(BookOutcome.Invalid, Transfer.Check(new("k", "player:1", Inside, 1, "x", LedgerAssets.Paper(1))));
    }

    // A backpack holds more things than a sale has sides, and nothing else may have so many.
    [Fact]
    public void AFallMayMoveAsManyThingsAsABackpackHolds()
    {
        int[] many = [.. Enumerable.Range(1, 62)];

        Assert.Equal(BookOutcome.Booked, CheckOf(BackpackBookings.Leave(First, true, Fell, 500, many, By, 100)));
        Assert.Equal(BookOutcome.Invalid, CheckOf(BackpackBookings.Leave(First, true, Fell, 500, [.. many, 63], By, 100)));
        var fall = BackpackBookings.Leave(First, true, Fell, 500, [1, 2, 3, 4], By, 100);
        Assert.Equal(BookOutcome.Invalid, CheckOf(fall with { And = [.. fall.And, new BookLeg("player:1", "player:2", 1, LedgerAssets.Cells)] }));
    }

    [Fact]
    public void WithNothingOnItNoBackpackIsLeft() =>
        Assert.Throws<ArgumentOutOfRangeException>(() => BackpackBookings.Leave(First, true, Fell, 0, [], By, 100));

    [Fact]
    public void ABackpackTellsItsOwner()
    {
        Assert.Equal((1, 1, 89_999), (Backpacks.OwnerOf(First), Backpacks.OwnerOf(Backpacks.IdOf(1, 9_999)), Backpacks.OwnerOf(Backpacks.IdOf(89_999, 9_999))));
        Assert.All(new[] { 0, 1, -1, Torch, Silo.ThingId, First - 1, int.MaxValue, int.MinValue }, id => Assert.False(Backpacks.Is(id)));
        Assert.Null(Locker.RecipeOf(First));
    }

    private static BookOutcome CheckOf(BookRequest b) =>
        Transfer.Check(new(b.Key, b.From, b.To, b.Amount, b.Reason, b.Asset) { And = [.. b.And.Select(l => new TransferLeg(l.From, l.To, l.Amount, l.Asset))] });
}
