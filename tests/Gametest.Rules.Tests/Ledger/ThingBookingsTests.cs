using Gametest.Logic.Ledger;
using Gametest.Rules.Ledger;
using Gametest.Rules.Protocol;

namespace Gametest.Rules.Tests.Ledger;

public class ThingBookingsTests
{
    private static Transfer ToTransfer(BookRequest r) => new(r.Key, r.From, r.To, r.Amount, r.Reason, r.Asset);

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
        var request = ThingBookings.TakeOre(1, 450, 2, 7, 1234);

        Assert.Equal("take-ore-1-2-7-1234", request.Key);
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

        Assert.Throws<ArgumentOutOfRangeException>(() => ThingBookings.TakeOre(0, 1, 0, 1, 1));
        Assert.Throws<ArgumentOutOfRangeException>(() => ThingBookings.TakeOre(1, 0, 0, 1, 1));
        Assert.Throws<ArgumentOutOfRangeException>(() => ThingBookings.TakeOre(1, 1, -1, 1, 1));
    }

    [Fact]
    public void LoseOreMovesOreFromTheSiloToTheLostSink()
    {
        var book = new LedgerBook();
        book.Book(ToTransfer(ThingBookings.FillSilo()));
        var request = ThingBookings.LoseOre(1, 3, 100, 0, 7, 1200);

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
        var loss = ToTransfer(ThingBookings.LoseOre(1, 3, 100, 0, 7, 1200));

        Assert.Equal(BookOutcome.Booked, book.Book(loss));
        Assert.Equal(BookOutcome.Duplicate, book.Book(loss));
        Assert.Equal(900, book.BalanceOf("thing:1000000", LedgerAssets.Ore));
    }

    [Fact]
    public void LoseOreOfAnotherTurnIsANewLoss()
    {
        var book = new LedgerBook();
        book.Book(ToTransfer(ThingBookings.FillSilo()));

        Assert.Equal(BookOutcome.Booked, book.Book(ToTransfer(ThingBookings.LoseOre(1, 3, 100, 0, 7, 10))));
        Assert.Equal(BookOutcome.Booked, book.Book(ToTransfer(ThingBookings.LoseOre(1, 3, 100, 0, 7, 11))));
        Assert.Equal(800, book.BalanceOf("thing:1000000", LedgerAssets.Ore));
    }

    [Fact]
    public void LoseOreKeyNamesEverything()
    {
        Assert.Equal("lose-ore-1-3-0-7-1200", ThingBookings.LoseOre(1, 3, 100, 0, 7, 1200).Key);
    }

    [Fact]
    public void LoseOreOutsideItsRangesThrows()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => ThingBookings.LoseOre(-1, 1, 1, 0, 1, 1));
        Assert.Throws<ArgumentOutOfRangeException>(() => ThingBookings.LoseOre(1, 0, 1, 0, 1, 1));
        Assert.Throws<ArgumentOutOfRangeException>(() => ThingBookings.LoseOre(1, 5, 1, 0, 1, 1));
        Assert.Throws<ArgumentOutOfRangeException>(() => ThingBookings.LoseOre(1, 1, 0, 0, 1, 1));
        Assert.Throws<ArgumentOutOfRangeException>(() => ThingBookings.LoseOre(1, 1, 1, -1, 1, 1));
    }

    [Fact]
    public void LoseOreBeforeTheFillIsLacking()
    {
        var book = new LedgerBook();

        Assert.Equal(BookOutcome.Lacking, book.Book(ToTransfer(ThingBookings.LoseOre(1, 1, 100, 0, 1, 1))));
    }
}
