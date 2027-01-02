using Gametest.Logic.Ledger;
using Gametest.Logic.Outposts;
using Gametest.Logic.Work;
using Gametest.Rules.Ledger;
using Gametest.Rules.Protocol;

namespace Gametest.Rules.Tests.Ledger;

// The silo as a box, and what is thrown away, in the ledger's own book: nothing is made, lost or thrown away by half.
public class BoxBookingsTests
{
    private const int Torch = 12;
    private const int Cassette = 17;
    private const int EmptyPack = 18;
    private static readonly BookedBy By = new(2, 7);
    private static readonly string TheSilo = LedgerAccount.Thing(Silo.ThingId);

    private static Transfer ToTransfer(BookRequest b) => new(b.Key, b.From, b.To, b.Amount, b.Reason, b.Asset)
    {
        And = [.. b.And.Select(l => new TransferLeg(l.From, l.To, l.Amount, l.Asset))],
        Expects = [.. b.Expects.Select(x => new ExpectedBalance(x.Account, x.Asset, x.Balance))],
    };

    private static BookOutcome Book(LedgerBook book, BookRequest b) => book.Book(ToTransfer(b), b.XCm, b.ZCm);

    private static BookRequest Has(int thing) => ThingBookings.Place(thing, 0, 0) with { To = LedgerAccount.Player(1) };

    // Player 1 with a torch, a cassette with 7 250 Wh left, an empty pack and 500 ore; 500 more lies in the silo.
    private static LedgerBook AtTheSilo()
    {
        var book = new LedgerBook();
        foreach (var booking in new[]
        {
            ThingBookings.FillSilo(), OldBookings.TakeOre(1, 500), Has(Torch), Has(Cassette), Has(EmptyPack),
            ThingBookings.Charge(Cassette, 10_000), ThingBookings.Burn(Cassette, 2_750, 1, 1, 5),
            ThingBookings.Charge(EmptyPack, 1_000), ThingBookings.Burn(EmptyPack, 1_000, 1, 1, 5),
        })
        {
            Assert.Equal((booking.Key, BookOutcome.Booked), (booking.Key, Book(book, booking)));
        }

        return book;
    }

    private static string OwnerOf(LedgerBook book, int thing) => Assert.Single(book.Things(), t => t.Asset == LedgerAssets.Crate(thing)).Owner;

    private static void AssertSame(BookRequest expected, BookRequest actual)
    {
        Assert.Equal(expected with { And = actual.And, Expects = actual.Expects }, actual);
        Assert.Equal(expected.And, actual.And);
        Assert.Equal(expected.Expects, actual.Expects);
    }

    [Fact]
    public void AThingGoesIntoTheSiloAndAnotherTakesItOut()
    {
        var book = AtTheSilo();
        var putIn = BoxBookings.In(1, Cassette, By, 1234);
        var takenOut = BoxBookings.Out(3, Cassette, By, 1240);
        AssertSame(new("box-in-17-1-2-7-1234", "player:1", "thing:1000000", 1, "put in the silo", "crate-17"), putIn);
        AssertSame(new("box-out-17-3-2-7-1240", "thing:1000000", "player:3", 1, "taken from the silo", "crate-17"), takenOut);

        Assert.Equal(BookOutcome.Booked, Book(book, putIn));
        Assert.Equal(new ThingHolding("crate-17", TheSilo, 0, 0, 7_250), book.Things().Single(t => t.Asset == "crate-17"));
        Assert.Equal(BookOutcome.Duplicate, Book(book, putIn));
        Assert.Equal(500, book.BalanceOf(TheSilo, LedgerAssets.Ore));

        Assert.Equal(BookOutcome.Booked, Book(book, takenOut));
        Assert.Equal(BookOutcome.Lacking, Book(book, BoxBookings.Out(1, Cassette, By, 1240)));
        Assert.Equal("player:3", OwnerOf(book, Cassette));
    }

    [Fact]
    public void ABackpackGoesNeitherIntoTheSiloNorAway()
    {
        var book = AtTheSilo();
        var backpack = Backpacks.IdOf(1, 1);
        Assert.Equal(BookOutcome.Booked, Book(book, BackpackBookings.First(1)));

        Assert.Equal(BookOutcome.Invalid, Book(book, BoxBookings.In(1, backpack, By, 1)));
        Assert.Equal(BookOutcome.Invalid, Book(book, BoxBookings.ThrowAway(1, backpack, 0, By, 1)));
        Assert.Equal("player:1", OwnerOf(book, backpack));
    }

    [Fact]
    public void AThingAndItsChargeGoTogether()
    {
        var book = AtTheSilo();
        var before = (book.Entries.Count, book.Sum());

        // The cell server thinks there is a Wh less, or one more, than there is: then nothing goes, not even the cassette.
        Assert.Equal(BookOutcome.Changed, Book(book, BoxBookings.ThrowAway(1, Cassette, 7_249, By, 50)));
        Assert.Equal(BookOutcome.Changed, Book(book, BoxBookings.ThrowAway(1, Cassette, 7_251, By, 50)));
        Assert.Equal(BookOutcome.Changed, Book(book, BoxBookings.ThrowAway(1, Cassette, 0, By, 50)));
        // And who does not have it throws neither it nor its charge away.
        Assert.Equal(BookOutcome.Lacking, Book(book, BoxBookings.ThrowAway(2, Cassette, 7_250, By, 50)));
        Assert.Equal((before, "player:1", 7_250L), ((book.Entries.Count, book.Sum()), OwnerOf(book, Cassette), book.BalanceOf("thing:17")));

        var thrown = BoxBookings.ThrowAway(1, Cassette, 7_250, By, 50);
        AssertSame(
            new("throw-17-1-2-7-50", "player:1", "sink:thrown-away", 1, "thrown away", "crate-17")
            {
                And = [new BookLeg("thing:17", "sink:thrown-away", 7_250, LedgerAssets.Cells)],
                Expects = [new BookExpect("thing:17", LedgerAssets.Cells, 7_250)],
            },
            thrown);
        Assert.Equal(BookOutcome.Booked, Book(book, thrown));
        Assert.Equal(BookOutcome.Duplicate, Book(book, thrown));

        Assert.Equal((BoxBookings.ThrownAway, 0L), (OwnerOf(book, Cassette), book.BalanceOf("thing:17")));
        Assert.Equal((1L, 7_250L), (book.BalanceOf(BoxBookings.ThrownAway, "crate-17"), book.BalanceOf(BoxBookings.ThrownAway)));
        Assert.Equal((0L, true, true), (book.Sum().Exists, book.Sum().Holds, book.Sum("crate-17").Holds));
    }

    // With 7 249 in it, the 7 250 the cell server reckons on is as wrong the other way.
    [Fact]
    public void ACassetteWithAWhLessThanWasThoughtStays()
    {
        var book = AtTheSilo();
        Assert.Equal(BookOutcome.Booked, Book(book, ThingBookings.Burn(Cassette, 1, 1, 1, 6)));

        Assert.Equal(BookOutcome.Changed, Book(book, BoxBookings.ThrowAway(1, Cassette, 7_250, By, 50)));

        Assert.Equal(("player:1", 7_249L), (OwnerOf(book, Cassette), book.BalanceOf("thing:17")));
        Assert.Equal((0L, 0L), (book.BalanceOf(BoxBookings.ThrownAway, "crate-17"), book.BalanceOf(BoxBookings.ThrownAway)));
    }

    // A leg of nothing would be refused, so a pack with no charge, or a thing that never holds any, is the thing alone; what was
    // thought still has to be so.
    [Theory]
    [InlineData(EmptyPack)]
    [InlineData(Torch)]
    public void AnEmptyPackIsOneLeg(int thing)
    {
        var book = AtTheSilo();
        var thrown = BoxBookings.ThrowAway(1, thing, 0, By, 50);

        Assert.Empty(thrown.And);
        Assert.Equal([new BookExpect(LedgerAccount.Thing(thing), LedgerAssets.Cells, 0)], thrown.Expects);
        Assert.Equal(BookOutcome.Booked, Book(book, thrown));
        Assert.Equal(BoxBookings.ThrownAway, OwnerOf(book, thing));
        Assert.Equal(7_250, book.Sum().Exists);
    }

    [Fact]
    public void OreIsPutBackOnlyOnWhatWasThought()
    {
        var book = AtTheSilo();
        var stowed = BoxBookings.OreIn(1, 50, 500, By, 60);
        AssertSame(
            new("stow-ore-1000000-1-2-7-60-500", "player:1", "thing:1000000", 50, "put back in the silo", LedgerAssets.Ore) { Expects = [new BookExpect(TheSilo, LedgerAssets.Ore, 500)] },
            stowed);

        // Another has just taken ten: what I reckoned on is not so, and my fifty stay with me.
        Assert.Equal(BookOutcome.Booked, Book(book, ThingBookings.FetchOre(2, 10, 500, By, 60)));
        Assert.Equal(BookOutcome.Changed, Book(book, stowed));
        Assert.Equal((490L, 500L), (book.BalanceOf(TheSilo, LedgerAssets.Ore), book.BalanceOf("player:1", LedgerAssets.Ore)));

        Assert.Equal(BookOutcome.Booked, Book(book, BoxBookings.OreIn(1, 50, 490, By, 61)));
        Assert.Equal((540L, 450L), (book.BalanceOf(TheSilo, LedgerAssets.Ore), book.BalanceOf("player:1", LedgerAssets.Ore)));
        Assert.Equal(BookOutcome.Lacking, Book(book, BoxBookings.OreIn(1, 451, 540, By, 62)));
        Assert.True(book.Sum(LedgerAssets.Ore).Holds);
    }

    [Fact]
    public void OreGoesBackIntoAnEmptySilo()
    {
        var book = AtTheSilo();
        Assert.Equal(BookOutcome.Booked, Book(book, ThingBookings.FetchOre(2, 500, 500, By, 59)));

        Assert.Equal(BookOutcome.Booked, Book(book, BoxBookings.OreIn(1, 50, 0, By, 60)));

        Assert.Equal(50, book.BalanceOf(TheSilo, LedgerAssets.Ore));
    }

    [Fact]
    public void OreThrownAwayIsGoneAndTheSumHolds()
    {
        var book = AtTheSilo();
        var thrown = BoxBookings.ThrowOreAway(1, 50, By, 60);
        AssertSame(new("throw-ore-1-2-7-60", "player:1", "sink:thrown-away", 50, "thrown away", LedgerAssets.Ore), thrown);

        Assert.Equal(BookOutcome.Booked, Book(book, thrown));

        Assert.Equal(new LedgerSum(950, 1_000, 50, 3), book.Sum(LedgerAssets.Ore));
        Assert.Equal(BookOutcome.Lacking, Book(book, BoxBookings.ThrowOreAway(1, 451, By, 61)));
    }

    [Fact]
    public void ABookingOfNothingThrows()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => BoxBookings.In(0, 7, By, 1));
        Assert.Throws<ArgumentOutOfRangeException>(() => BoxBookings.In(1, 0, By, 1));
        Assert.Throws<ArgumentOutOfRangeException>(() => BoxBookings.Out(0, 7, By, 1));
        Assert.Throws<ArgumentOutOfRangeException>(() => BoxBookings.Out(1, 0, By, 1));
        Assert.Throws<ArgumentOutOfRangeException>(() => BoxBookings.OreIn(0, 1, 0, By, 1));
        Assert.Throws<ArgumentOutOfRangeException>(() => BoxBookings.OreIn(1, 0, 0, By, 1));
        Assert.Throws<ArgumentOutOfRangeException>(() => BoxBookings.OreIn(1, 1, -1, By, 1));
        Assert.Throws<ArgumentOutOfRangeException>(() => BoxBookings.ThrowAway(0, 7, 0, By, 1));
        Assert.Throws<ArgumentOutOfRangeException>(() => BoxBookings.ThrowAway(1, 0, 0, By, 1));
        Assert.Throws<ArgumentOutOfRangeException>(() => BoxBookings.ThrowAway(1, 7, -1, By, 1));
        Assert.Throws<ArgumentOutOfRangeException>(() => BoxBookings.ThrowOreAway(0, 1, By, 1));
        Assert.Throws<ArgumentOutOfRangeException>(() => BoxBookings.ThrowOreAway(1, 0, By, 1));
    }

    [Fact]
    public void TheLongestKeysAreWithinTheLimit()
    {
        var by = new BookedBy(int.MaxValue, long.MaxValue);
        Assert.All(
            [
                BoxBookings.In(int.MaxValue, int.MaxValue, by, uint.MaxValue),
                BoxBookings.Out(int.MaxValue, int.MaxValue, by, uint.MaxValue),
                BoxBookings.OreIn(int.MaxValue, 1, 0, by, uint.MaxValue),
                BoxBookings.ThrowAway(int.MaxValue, int.MaxValue, 1, by, uint.MaxValue),
                BoxBookings.ThrowOreAway(int.MaxValue, 1, by, uint.MaxValue),
            ],
            b => Assert.Equal((b.Key, BookOutcome.Booked), (b.Key, Transfer.Check(ToTransfer(b)))));
    }
}
