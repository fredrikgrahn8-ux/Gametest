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
}
