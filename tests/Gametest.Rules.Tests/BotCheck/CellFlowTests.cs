using Gametest.Logic.Ledger;
using Gametest.Logic.Outposts;
using Gametest.Rules.BotCheck;
using Gametest.Rules.Ledger;
using Gametest.Rules.Protocol;
using Verdict = Gametest.Rules.BotCheck.Verdict;

namespace Gametest.Rules.Tests.BotCheck;

// An evening's cells: a pack charged, burned from and another handed in, taken out again, a sale and a delivery.
public class CellFlowTests
{
    private static readonly BookedBy By = new(1, 3);

    private static List<BookRequest> Evening() =>
    [
        new("place-7", ThingBookings.WorldPlaced, "player:1", 1, "placed", "crate-7"),
        ThingBookings.Charge(7, 1000),
        new("place-8", OutpostBookings.StartingKit, "player:1", 1, "placed", "crate-8"),
        ThingBookings.Charge(8, 1000) with { From = OutpostBookings.StartingKit },
        new("burn-8-1", "thing:8", "sink:burned", 30, "light", "cells"),
        OutpostBookings.BuyersTreasury(),
        .. OutpostBookings.HangUpOrder(),
        new("ore", ThingBookings.WorldOre, "player:1", 600, "ore", "ore"),
        OutpostBookings.Deposit(7, 1000, 1, 10),
        OutpostBookings.Withdraw(7, 1000, 1, 20),
        OutpostBookings.Deposit(7, 1000, 1, 30),
        OutpostBookings.TakeOrder(1, By, 40),
        OutpostBookings.Deliver(1, 100, 32_000, By, 50),
        OutpostBookings.Sell(1, 100, 6000, 0, By, 60),
    ];

    private static LedgerCounts Count(Func<LedgerTransferRow, IEnumerable<LedgerTransferRow>>? legs = null, (string Account, long By)? stored = null)
    {
        var said = Evening().SelectMany(b => new[] { new LedgerTransferRow(b.Key, b.From, b.To, b.Amount, b.Asset) }
            .Concat(b.And.Select(l => new LedgerTransferRow(b.Key, l.From, l.To, l.Amount, l.Asset)))).ToList();
        var done = legs is null ? said : [.. said.SelectMany(legs)];
        var entries = done.SelectMany(t => new[] { new LedgerEntryRow(t.Key, t.From, -t.Amount, t.Asset), new LedgerEntryRow(t.Key, t.To, t.Amount, t.Asset) }).ToList();
        var balances = entries.GroupBy(e => (e.Account, e.Asset))
            .Select(g => new LedgerBalanceRow(g.Key.Account, g.Sum(e => e.Amount) + (stored is { } s && s.Account == g.Key.Account && g.Key.Asset == "cells" ? s.By : 0), g.Key.Asset))
            .ToList();
        return LedgerCounts.Count(entries, said, balances, 0, 0);
    }

    [Fact]
    public void ADepositAtTheBankLeavesTheSumWhole()
    {
        var counts = Count();

        Assert.True(counts.BurnHolds);
        Assert.Equal(new CellFlow(2000, 52_000, 30, 0, 1000, 970, 53_000), counts.Flow);
        Assert.Equal(6, counts.DealsBooked);
        Assert.Equal(0, counts.OneSided + counts.BalancesDiffer + counts.OutOfBounds);
    }

    [Theory]
    [InlineData("thing:8", -1)]
    [InlineData("thing:8", 1)]
    [InlineData("player:1", -1)]
    [InlineData("player:1", 1)]
    [InlineData("actor:buyer", -1)]
    [InlineData("actor:buyer", 1)]
    [InlineData("order:1", -1)]
    [InlineData("order:1", 1)]
    public void OneWhLostOrDoubledAnywhereIsRed(string account, long by) => Assert.False(Count(stored: (account, by)).BurnHolds);

    [Theory]
    [InlineData("deposit-7-1-10")]
    [InlineData("withdraw-7-1-20")]
    [InlineData("charge-thing-8")]
    public void ALegOfCellsBookedTwiceOrNotAtAllIsRed(string key)
    {
        Assert.False(Count(t => t.Key == key && t.Asset == "cells" ? [] : [t]).BurnHolds);
        Assert.False(Count(t => t.Key == key && t.Asset == "cells" ? [t, t] : [t]).BurnHolds);
    }

    // The whole is the same, but a Wh has gone from a thing to an account by no booking.
    [Fact]
    public void AWhThatChangesSidesByNoBookingIsRed()
    {
        var whole = Count().Flow;
        var moved = whole with { InThingsWh = whole.InThingsWh - 1, InAccountsWh = whole.InAccountsWh + 1 };

        Assert.True(moved.Holds);
        Assert.False(moved.ThingsHold);
    }

    [Fact]
    public void TheLinesSayWhatTheAccountsHoldAndTheDeals()
    {
        var lines = Verdict.Lines(new Counts(0, 0, 0), new Figures(HandOvers: 40, CellMoves: 3, BotsConnected: 30, BotsStarted: 30, HistoryRows: 500, Cheaters: 1, CheaterPutBacks: 130, HonestPutBacks: 0, CheaterSeconds: 60, HandOversCarrying: 10), null, Count() with { DealsRefused = 3 });

        Assert.Contains("bot check: burned: 30 Wh in 1 lumps from 1 things, 1 run down; charged 2000 - burned 30 = held 970 Wh; put in 52000, taken out 0, handed in 1000, on accounts 53000, holds", lines);
        Assert.Contains("bot check: deals: booked 6, refused 3", lines);
    }
}
