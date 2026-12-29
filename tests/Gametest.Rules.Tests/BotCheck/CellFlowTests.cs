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
        OutpostBookings.Deliver(1, 100, FoundryOrder.PayWh, By, 50),
        OutpostBookings.Sell(1, 100, 6000, 0, By, 60),
    ];

    private static LedgerCounts Count(
        Func<LedgerTransferRow, IEnumerable<LedgerTransferRow>>? legs = null, (string Account, long By)? stored = null, params LedgerTransferRow[] more)
    {
        var said = Evening().SelectMany(b => new[] { new LedgerTransferRow(b.Key, b.From, b.To, b.Amount, b.Asset) }
            .Concat(b.And.Select(l => new LedgerTransferRow(b.Key, l.From, l.To, l.Amount, l.Asset)))).Concat(more).ToList();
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
        Assert.Equal(new CellFlow(2000, Buyer.TreasuryWh + FoundryOrder.PayWh, 30, 0, 1000, 970, 1000 + Buyer.TreasuryWh + FoundryOrder.PayWh), counts.Flow);
        Assert.Equal(6, counts.DealsBooked);
        Assert.Equal((1, 2, 1), (counts.DealsOfKind["sell-"], counts.DealsOfKind["deposit-"], counts.DealsOfKind["withdraw-"]));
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

    // Charge changes sides at the bank and nowhere else: under any other key it is red in every form, also when it goes back
    // again under one, and when the bank's key is another cell's or the other way's.
    [Theory]
    [InlineData("pick-up-8-1-5", "thing:8", "player:1", 900)]
    [InlineData("pick-up-8-1-5", "player:1", "thing:8", 900)]
    [InlineData("pick-up-8-1-5", "thing:8", "thing:7", 900)]
    [InlineData("deposit-7-1-70", "thing:8", "player:1", 900)]
    [InlineData("deposit-8-1-70", "player:1", "thing:8", 900)]
    [InlineData("withdraw-8-1-70", "thing:8", "player:1", 900)]
    [InlineData("deposit-8-1-70", "thing:8", "ground", 900)]
    public void ChargeThatChangesSidesByAnyOtherBookingIsRed(string key, string from, string to, long wh)
    {
        LedgerTransferRow leg = new(key, from, to, wh, "cells");
        LedgerTransferRow back = new(key + "9", to, from, wh, "cells");

        Assert.False(Count(more: leg).BurnHolds);
        Assert.False(Count(more: [leg, back]).BurnHolds);
    }

    [Fact]
    public void ChargeHandedInAtTheBankUnderItsOwnKeyHolds() =>
        Assert.True(Count(more: new LedgerTransferRow("deposit-8-1-70", "thing:8", "player:1", 900, "cells")).BurnHolds);

    private static Figures Figures => new(HandOvers: 40, CellMoves: 3, BotsConnected: 30, BotsStarted: 30, HistoryRows: 500, Cheaters: 1, CheaterPutBacks: 130, HonestPutBacks: 0, CheaterSeconds: 60, HandOversCarrying: 10);

    private static LedgerTransferRow[] Rows(BookRequest b) =>
        [new(b.Key, b.From, b.To, b.Amount, b.Asset), .. b.And.Select(l => new LedgerTransferRow(b.Key, l.From, l.To, l.Amount, l.Asset))];

    // A cassette of 10 000 Wh, burned from and thrown away with what was left. What is gone with it is no loss and no spending.
    [Fact]
    public void TheSumHoldsWhenACassetteIsGone()
    {
        LedgerTransferRow[] cassette =
        [
            new("place-9", ThingBookings.WorldPlaced, "player:1", 1, "crate-9"),
            .. Rows(ThingBookings.Charge(9, 10_000)),
            .. Rows(ThingBookings.Burn(9, 2_750, 1, 3, 70)),
        ];
        var before = Count(more: cassette);
        var thrown = Rows(BoxBookings.ThrowAway(1, 9, 7_250, By, 80));

        var counts = Count(more: [.. cassette, .. thrown]);

        Assert.True(before.BurnHolds);
        Assert.Equal(before.Flow with { ThrownWh = 7_250, InThingsWh = before.Flow.InThingsWh - 7_250 }, counts.Flow);
        Assert.True(counts.Flow.Holds);
        Assert.True(counts.Flow.ThingsHold);
        Assert.True(counts.BurnHolds);
        Assert.Equal((before.ThingsRunDown, 1), (counts.ThingsRunDown, counts.ThingsThrownAway));
        Assert.Contains(Verdict.Lines(new Counts(0, 0, 0), Figures, null, before), l => l.Contains("charged 12000 - burned 2780 = held 8220 Wh", StringComparison.Ordinal));
        Assert.Contains(Verdict.Lines(new Counts(0, 0, 0), Figures, null, counts), l => l.Contains("charged 12000 - burned 2780 - thrown away 7250 = held 970 Wh", StringComparison.Ordinal));
        Assert.Equal((0L, 0), (counts.Flow.TakenOutWh, counts.OneSided + counts.BalancesDiffer + counts.OutOfBounds + counts.ThingsNowhere));

        // The cassette went and its charge did not, or went twice.
        Assert.False(Count(t => t == thrown[1] ? [] : [t], more: [.. cassette, .. thrown]).BurnHolds);
        Assert.False(Count(t => t == thrown[1] ? [t, t] : [t], more: [.. cassette, .. thrown]).BurnHolds);
    }

    // Only what leaves a thing is thrown away with it: money from an account to that sink is spending like any other.
    [Fact]
    public void CellsThrownFromAnAccountAreTakenOut()
    {
        var flow = Count(more: new LedgerTransferRow("odd", "player:1", BoxBookings.ThrownAway, 5, "cells")).Flow;

        Assert.Equal((0L, 5L, true), (flow.ThrownWh, flow.TakenOutWh, flow.Holds && flow.ThingsHold));
    }

    // The same in every form: with the small's or the full's floors, and with none in town.
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void ThatIsRedWithTheFloorsAndWithout(bool floors)
    {
        var counts = Count(more: new LedgerTransferRow("pick-up-8-1-5", "thing:8", "player:1", 900, "cells"));

        Assert.Contains(Verdict.Lines(new Counts(0, 0, 0), Figures, floors ? new Floors(40, 3) : null, counts), l => l.Contains("burned off", StringComparison.Ordinal));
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
        var lines = Verdict.Lines(new Counts(0, 0, 0), Figures, null, Count() with { DealsRefused = 3 });

        Assert.Contains("bot check: burned: 30 Wh in 1 lumps from 1 things, 1 run down; charged 2000 - burned 30 = held 970 Wh; put in 68000, taken out 0, handed in 1000, on accounts 69000, holds", lines);
        Assert.Contains("bot check: deals: booked 6, refused 3", lines);
    }
}
