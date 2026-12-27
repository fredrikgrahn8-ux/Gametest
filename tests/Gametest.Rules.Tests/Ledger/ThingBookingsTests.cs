using Gametest.Logic.Ledger;
using Gametest.Rules.Ledger;
using Gametest.Rules.Protocol;

namespace Gametest.Rules.Tests.Ledger;

public class ThingBookingsTests
{
    private static Transfer ToTransfer(BookRequest r) => new(r.Key, r.From, r.To, r.Amount, r.Reason, r.Asset)
    {
        Expects = [.. r.Expects.Select(x => new ExpectedBalance(x.Account, x.Asset, x.Balance))],
    };

    [Fact]
    public void ChargeMovesTheWorldChargedCellsToTheThing()
    {
        var request = ThingBookings.Charge(17, 10_000);

        Assert.Equal(new BookRequest("charge-thing-17", "source:world-charged", "thing:17", 10_000, "world charged", "cells", 0, 0), request);
        Assert.Equal(ThingBookings.WorldCharged, request.From);
    }

    [Fact]
    public void ChargeOfNoThingOrNoChargeIsRefused()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => ThingBookings.Charge(0, 1));
        Assert.Throws<ArgumentOutOfRangeException>(() => ThingBookings.Charge(1, 0));
    }

    [Fact]
    public void ChargeBookedTwiceIsBookedThenDuplicate()
    {
        var book = new LedgerBook();
        var request = ToTransfer(ThingBookings.Charge(17, 10_000));

        Assert.Equal(BookOutcome.Booked, book.Book(request));
        Assert.Equal(BookOutcome.Duplicate, book.Book(request));
        Assert.Equal(10_000, book.BalanceOf("thing:17"));
    }

    [Fact]
    public void ChargeAfterPlaceLeavesTheCrateOnTheGroundAndTheSumHolding()
    {
        var book = new LedgerBook();
        var place = ThingBookings.Place(17, 100, 200);

        Assert.Equal(BookOutcome.Booked, book.Book(ToTransfer(place), place.XCm, place.ZCm));
        Assert.Equal(BookOutcome.Booked, book.Book(ToTransfer(ThingBookings.Charge(17, 10_000))));

        Assert.Equal(1, book.BalanceOf("ground", LedgerAssets.Crate(17)));
        Assert.Equal(10_000, book.BalanceOf("thing:17"));
        Assert.True(book.Sum().Holds);
    }

    [Fact]
    public void BurnMovesCellsFromTheThingToTheBurnedSink()
    {
        var request = ThingBookings.Burn(18, 5, 2, 7, 1234);

        Assert.Equal(new BookRequest("burn-18-2-7-1234", "thing:18", "sink:burned", 5, "burned", "cells", 0, 0), request);
        Assert.Equal(ThingBookings.Burned, request.To);
    }

    [Fact]
    public void BurnOfNoThingNoChargeOrANegativeServerIsRefused()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => ThingBookings.Burn(0, 1, 1, 1, 1));
        Assert.Throws<ArgumentOutOfRangeException>(() => ThingBookings.Burn(1, 0, 1, 1, 1));
        Assert.Throws<ArgumentOutOfRangeException>(() => ThingBookings.Burn(1, 1, -1, 1, 1));
    }

    [Fact]
    public void TheLongestBurnKeyIsWithinTheLimitAndBooked()
    {
        var request = ThingBookings.Burn(int.MaxValue, 1, int.MaxValue, long.MaxValue, uint.MaxValue);

        Assert.Equal(57, request.Key.Length);
        Assert.Equal(BookOutcome.Booked, Transfer.Check(ToTransfer(request)));
    }

    [Fact]
    public void BurnBookedThenSentAgainIsDuplicateAndMoreThanTheChargeLacks()
    {
        var book = new LedgerBook();
        book.Book(ToTransfer(ThingBookings.Charge(18, 20)));
        var burn = ToTransfer(ThingBookings.Burn(18, 5, 1, 1, 10));

        Assert.Equal(BookOutcome.Booked, book.Book(burn));
        Assert.Equal(BookOutcome.Duplicate, book.Book(burn));
        Assert.Equal(15, book.BalanceOf("thing:18"));
        Assert.Equal(BookOutcome.Lacking, book.Book(ToTransfer(ThingBookings.Burn(18, 16, 1, 1, 11))));
    }

    [Fact]
    public void FillSiloPutsTheThousandOreInTheSilo()
    {
        var book = new LedgerBook();
        var request = ThingBookings.FillSilo();

        Assert.Equal(new BookRequest("fill-silo-ore", "source:world-ore", "thing:1000000", 1000, "world filled", "ore", 0, 0), request);
        Assert.Equal(BookOutcome.Booked, book.Book(ToTransfer(request)));
        Assert.Equal(1000, book.BalanceOf("thing:1000000", LedgerAssets.Ore));
    }

    [Fact]
    public void FillSiloSentByEveryServerIsBookedOnce()
    {
        var book = new LedgerBook();
        var fill = ToTransfer(ThingBookings.FillSilo());

        Assert.Equal(BookOutcome.Booked, book.Book(fill));
        Assert.Equal(BookOutcome.Duplicate, book.Book(fill));
        Assert.Equal(BookOutcome.Duplicate, book.Book(fill));
        Assert.Equal(1000, book.BalanceOf("thing:1000000", LedgerAssets.Ore));
    }

    [Fact]
    public void TakingOreMovesItFromTheSiloToThePlayer()
    {
        var request = ThingBookings.TakeOre(1, 450);

        Assert.Equal("take-ore-1000000-1", request.Key);
        Assert.Equal("thing:1000000", request.From);
        Assert.Equal("player:1", request.To);
        Assert.Equal(450, request.Amount);
        Assert.Equal(LedgerAssets.Ore, request.Asset);
        Assert.Equal("lifted aboard", request.Reason);

        var book = new LedgerBook();
        book.Book(ToTransfer(ThingBookings.FillSilo()));
        Assert.Equal(BookOutcome.Booked, book.Book(ToTransfer(request)));
        Assert.Equal(BookOutcome.Duplicate, book.Book(ToTransfer(request)));
        Assert.Equal(550, book.BalanceOf("thing:1000000", LedgerAssets.Ore));
        Assert.Equal(450, book.BalanceOf("player:1", LedgerAssets.Ore));

        Assert.Throws<ArgumentOutOfRangeException>(() => ThingBookings.TakeOre(0, 1));
        Assert.Throws<ArgumentOutOfRangeException>(() => ThingBookings.TakeOre(1, 0));
    }

    [Fact]
    public void AFetchMovesWhatTheLiftLeftAndExpectsJustThat()
    {
        var request = ThingBookings.FetchOre(3, 10, 25, new BookedBy(2, 7), 1234);

        Assert.Equal(
            ("fetch-ore-1000000-3-2-7-1234", "thing:1000000", "player:3", 10L, LedgerAssets.Ore, "fetched from the silo"),
            (request.Key, request.From, request.To, request.Amount, request.Asset, request.Reason));
        Assert.Empty(request.And);
        Assert.Equal([new BookExpect("thing:1000000", LedgerAssets.Ore, 25)], request.Expects);
    }

    // Two reckon on the same 25: one is booked whichever comes first, and none when less lies there than was thought.
    [Fact]
    public void OfTwoFetchesReckonedOnTheSameOreOneIsBooked()
    {
        var book = new LedgerBook();
        book.Book(ToTransfer(ThingBookings.FillSilo()));
        book.Book(ToTransfer(ThingBookings.TakeOre(1, 975)));
        var first = ToTransfer(ThingBookings.FetchOre(1, 10, 25, new BookedBy(1, 1), 50));

        Assert.Equal(BookOutcome.Booked, book.Book(first));
        Assert.Equal(BookOutcome.Changed, book.Book(ToTransfer(ThingBookings.FetchOre(2, 10, 25, new BookedBy(2, 1), 50))));
        Assert.Equal(BookOutcome.Duplicate, book.Book(first));
        Assert.Equal(BookOutcome.Booked, book.Book(ToTransfer(ThingBookings.FetchOre(1, 15, 15, new BookedBy(1, 1), 51))));
        Assert.Equal((0L, 1000L), (book.BalanceOf("thing:1000000", LedgerAssets.Ore), book.BalanceOf("player:1", LedgerAssets.Ore)));
    }

    [Fact]
    public void AFetchOfNothingOrOfMoreThanThereIsThrowsAndTheLongestKeyIsWithinTheLimit()
    {
        var by = new BookedBy(1, 1);
        Assert.Throws<ArgumentOutOfRangeException>(() => ThingBookings.FetchOre(0, 1, 1, by, 1));
        Assert.Throws<ArgumentOutOfRangeException>(() => ThingBookings.FetchOre(1, 0, 1, by, 1));
        Assert.Throws<ArgumentOutOfRangeException>(() => ThingBookings.FetchOre(1, 26, 25, by, 1));

        var longest = ThingBookings.FetchOre(int.MaxValue, 1, 1, new BookedBy(int.MaxValue, long.MaxValue), uint.MaxValue);
        Assert.Equal(BookOutcome.Booked, Transfer.Check(ToTransfer(longest)));
    }

    [Fact]
    public void LoseOreMovesOreFromTheSiloToTheLostSink()
    {
        var book = new LedgerBook();
        book.Book(ToTransfer(ThingBookings.FillSilo()));
        var request = ThingBookings.LoseOre(3, 100);

        Assert.Equal(BookOutcome.Booked, book.Book(ToTransfer(request)));
        Assert.Equal(ThingBookings.Lost, request.To);
        Assert.Equal(900, book.BalanceOf("thing:1000000", LedgerAssets.Ore));
        Assert.Equal(100, book.BalanceOf("sink:lost", LedgerAssets.Ore));
    }

    [Fact]
    public void LoseOreBookedTwiceIsBookedThenDuplicate()
    {
        var book = new LedgerBook();
        book.Book(ToTransfer(ThingBookings.FillSilo()));
        var loss = ToTransfer(ThingBookings.LoseOre(3, 100));

        Assert.Equal(BookOutcome.Booked, book.Book(loss));
        Assert.Equal(BookOutcome.Duplicate, book.Book(loss));
        Assert.Equal(900, book.BalanceOf("thing:1000000", LedgerAssets.Ore));
    }

    [Fact]
    public void AStepLosesItsOreOnceAndAnotherStepItsOwn()
    {
        var book = new LedgerBook();
        book.Book(ToTransfer(ThingBookings.FillSilo()));

        Assert.Equal(BookOutcome.Booked, book.Book(ToTransfer(ThingBookings.LoseOre(3, 100))));
        Assert.Equal(BookOutcome.Booked, book.Book(ToTransfer(ThingBookings.LoseOre(4, 100))));
        Assert.Equal(BookOutcome.Duplicate, book.Book(ToTransfer(ThingBookings.LoseOre(3, 100))));
        Assert.Equal(800, book.BalanceOf("thing:1000000", LedgerAssets.Ore));
    }

    [Fact]
    public void LoseOreKeyNamesTheSiloAndTheStep()
    {
        Assert.Equal("lose-ore-1000000-3", ThingBookings.LoseOre(3, 100).Key);
    }

    [Fact]
    public void LoseOreOutsideItsRangesThrows()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => ThingBookings.LoseOre(0, 1));
        Assert.Throws<ArgumentOutOfRangeException>(() => ThingBookings.LoseOre(5, 1));
        Assert.Throws<ArgumentOutOfRangeException>(() => ThingBookings.LoseOre(1, 0));
    }

    [Fact]
    public void LoseOreBeforeTheFillIsLacking()
    {
        var book = new LedgerBook();

        Assert.Equal(BookOutcome.Lacking, book.Book(ToTransfer(ThingBookings.LoseOre(1, 100))));
    }
}
