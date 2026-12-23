using Gametest.Logic;
using Gametest.Logic.Ledger;
using Gametest.Logic.Outposts;
using Gametest.Rules.Protocol;

namespace Gametest.Rules.Tests.Outposts;

public class CellSellTests
{
    private readonly OutpostWorld world = new();

    private static Told Told(ToldWhat what, int ore = 0, int wh = 0) => new((byte)what, ore, wh);

    [Fact]
    public void OnePressSellsOneWeighingAtHerPrice()
    {
        var cell = world.Cell();
        world.Join(cell, 1, 450);

        Assert.Equal(Told(ToldWhat.Sold, 100, 6_000), world.Sell(cell, 1, 101));
        Assert.Equal(Told(ToldWhat.Sold, 100, 5_500), world.Sell(cell, 1, 102));

        Assert.Equal(250, cell.OreOf(1));
        Assert.Equal((250, 11_500L), (cell.BackpackOf(1)!.Ore, cell.BackpackOf(1)!.CellsWh));
        Assert.Equal((250, 200L), (world.Ore("player:1"), world.Ore("actor:buyer")));
        world.Holds();
    }

    [Fact]
    public void WhenHerCellsAreGoneSheDoesNotBuy()
    {
        var cell = world.Cell();
        world.Join(cell, 1, 1000);
        Told last;
        var turn = 101u;
        do
        {
            last = world.Sell(cell, 1, turn++);
        }
        while (last.What == (byte)ToldWhat.Sold);

        Assert.Equal(Told(ToldWhat.BuyerIsOut), last);
        Assert.Equal((623, 19_965L), (cell.OreOf(1), cell.BackpackOf(1)!.CellsWh));
        Assert.Equal(35, world.Book.BalanceOf("actor:buyer"));
        world.Holds();
    }

    [Fact]
    public void ThePressIsRefusedWithItsReason()
    {
        var cell = world.Cell();
        world.Join(cell, 1, 100, OutpostWorld.At(OutpostPlace.Board));
        world.Join(cell, 2, 0);
        world.Join(cell, 3, 100);

        Assert.Equal((null, Told(ToldWhat.OutOfReach)), cell.TrySell(1, OutpostWorld.By(), 101));
        Assert.Equal((null, Told(ToldWhat.NoOre)), cell.TrySell(2, OutpostWorld.By(), 101));
        Assert.Equal(default, cell.TrySell(9, OutpostWorld.By(), 101));
        Assert.NotNull(cell.TrySell(3, OutpostWorld.By(), 101).Booking);
        Assert.Equal((null, Told(ToldWhat.OneAtATime)), cell.TrySell(3, OutpostWorld.By(), 101));
        Assert.Equal((null, Told(ToldWhat.OneAtATime)), cell.TrySell(2, OutpostWorld.By(), 102));
    }

    [Fact]
    public void BeforeTheLedgerHasToldOfHerNothingIsSoldAndNothingToldOfTheOutpost()
    {
        var cell = new Cell { Outpost = true };
        cell.Join(1, OutpostWorld.AtCounter, "abc");

        Assert.Equal((null, Told(ToldWhat.OneAtATime)), cell.TrySell(1, OutpostWorld.By(), 1));
        Assert.Empty(cell.OutpostToTell());
    }

    [Fact]
    public void AWorldWithoutTheOutpostHasNoBuyer()
    {
        var cell = new Cell();
        cell.Join(1, OutpostWorld.AtCounter, "abc");

        Assert.Equal(default, cell.TrySell(1, OutpostWorld.By(), 1));
        Assert.False(cell.AsksHoldings);
        Assert.False(cell.AsksThings(20));
        Assert.True(world.Cell().AsksThings(20));
    }

    [Fact]
    public void ARefusalOfTheLedgerChangesNothing()
    {
        var cell = world.Cell();
        world.Join(cell, 1, 100);
        var booking = cell.TrySell(1, OutpostWorld.By(), 101).Booking!;

        Assert.Equal((1, Told(ToldWhat.LedgerSaidNo)), cell.SettleDeal(booking.Key, BookOutcome.Lacking, 102));

        Assert.Equal(100, cell.OreOf(1));
        Assert.Null(cell.SettleDeal(booking.Key, BookOutcome.Booked, 102));
        Assert.Null(cell.SettleDeal(null!, BookOutcome.Booked, 102));
    }

    [Fact]
    public void ALostAnswerIsAskedForAgainAndCountsOnce()
    {
        var cell = world.Cell();
        world.Join(cell, 1, 450);
        var booking = cell.TrySell(1, OutpostWorld.By(), 101).Booking!;
        Assert.Equal(BookOutcome.Booked, world.Book.Book(OutpostWorld.ToTransfer(booking)));

        // The answer is lost; the outbox sends the booking again.
        var again = world.Book.Book(OutpostWorld.ToTransfer(booking));

        Assert.Equal(BookOutcome.Duplicate, again);
        Assert.Equal((1, Told(ToldWhat.Sold, 100, 6_000)), cell.SettleDeal(booking.Key, again, 111, resent: true));
        Assert.Equal((350, 6_000L), (cell.OreOf(1), cell.BackpackOf(1)!.CellsWh));
        world.Holds();
    }

    [Fact]
    public void AnAnswerFromBeforeTheDealDoesNotUndoIt()
    {
        var cell = world.Cell();
        world.Join(cell, 1, 450);
        var before = world.Answer();
        world.Sell(cell, 1, 105);

        cell.TakeThings(before, 105);
        Assert.Equal(350, cell.OreOf(1));

        world.Tell(cell, 106);
        Assert.Equal(350, cell.OreOf(1));
        Assert.Equal(Told(ToldWhat.Sold, 100, 5_500), world.Sell(cell, 1, 107));
    }

    [Fact]
    public void AServerThatFellBetweenTheSaleAndItsAnswerLeavesNothingDoubledAndNothingLost()
    {
        var fallen = world.Cell();
        world.Join(fallen, 1, 450);
        var save = fallen.SaveOf(1)!;
        var booking = fallen.TrySell(1, OutpostWorld.By(), 101).Booking!;
        Assert.Equal(BookOutcome.Booked, world.Book.Book(OutpostWorld.ToTransfer(booking)));

        // Another server takes the player up from the save made before the sale: it shows the old ore for a moment.
        var taker = world.Cell(140);
        taker.TakeSave([new SavedPlayer(save, 0, -1, 0, 95)]);
        taker.Expect(1);
        Assert.Equal(UpdateResult.TakenUp, taker.Update(1, new PlayerState(1, save.State)));
        Assert.Equal(450, taker.OreOf(1));

        world.Tell(taker, 140);
        Assert.Equal((350, 6_000L), (taker.OreOf(1), taker.BackpackOf(1)!.CellsWh));
        Assert.Equal(Told(ToldWhat.Sold, 100, 5_500), world.Sell(taker, 1, 141));
        world.Holds();
    }

    [Fact]
    public void OreAndCellsGoWithTheHandOver()
    {
        var west = world.Cell();
        world.Join(west, 1, 450);
        world.Sell(west, 1, 101);

        var handOver = west.Release(1)!;
        var east = world.Cell(101);
        east.Adopt(handOver);

        Assert.Equal((350, 6_000L), (handOver.Ore, handOver.CellsWh));
        Assert.Equal((350, 6_000L), (east.OreOf(1), east.BackpackOf(1)!.CellsWh));
        Assert.Equal(14_000, east.CarriedG(1));
        world.Tell(east, 120);
        Assert.Equal(350, east.OreOf(1));
    }

    [Fact]
    public void AMemberWithADealOnItsWayWaitsToBeHandedOver()
    {
        var cell = world.Cell();
        world.Join(cell, 1, 100);
        var booking = cell.TrySell(1, OutpostWorld.By(), 101).Booking!;

        Assert.True(cell.WaitsForThings(1, 101));
        cell.SettleDeal(booking.Key, BookOutcome.Booked, 102);
        Assert.False(cell.WaitsForThings(1, 102));
    }

    [Fact]
    public void ThoseInTownAreToldWhenSomethingChanges()
    {
        var cell = world.Cell();
        world.Join(cell, 1, 100);
        world.Join(cell, 2, 0, new State(-170_000, 33_000, 0));

        Assert.Equal([(1, new OutpostNow(60, 20_000, 0, new OrderNow(0, 0, 0), 900))], cell.OutpostToTell());
        Assert.Empty(cell.OutpostToTell());
        world.Sell(cell, 1, 101);
        Assert.Equal([(1, new OutpostNow(55, 14_000, 100, new OrderNow(0, 0, 0), 900))], cell.OutpostToTell());

        // Out of town and in again: told anew.
        cell.Update(1, new PlayerState(1, new State(-170_000, 33_000, 0)));
        Assert.Empty(cell.OutpostToTell());
        cell.Update(1, new PlayerState(2, OutpostWorld.AtCounter));
        Assert.Single(cell.OutpostToTell());
    }

    [Fact]
    public void WhatAPlayerHoldsIsToldOnceForEachChange()
    {
        var cell = world.Cell();
        world.Join(cell, 1, 100);
        world.Join(cell, 2, 0);

        Assert.Equal((1, 100), Assert.Single(cell.HoldingsToTell()) is var (id, now) ? (id, now.Ore) : default);
        Assert.Empty(cell.HoldingsToTell());
    }

    [Fact]
    public void ACopyOneSaleOldPaysNoOldPrice()
    {
        var fallen = world.Cell();
        world.Join(fallen, 1, 450);
        var old = world.Answer();
        world.Sell(fallen, 1, 101);

        // Another server, whose copy is one sale old, reckons with 60 Wh where 55 is right.
        var taker = world.Cell(200);
        taker.Join(1, OutpostWorld.AtCounter, "abc");
        taker.TakeThings(old, 200);
        Assert.Equal(Told(ToldWhat.LedgerSaidNo), world.Sell(taker, 1, 201));
        Assert.Equal((350L, 6_000L), (world.Ore("player:1"), world.Book.BalanceOf("player:1")));

        world.Tell(taker, 220);
        Assert.Equal(Told(ToldWhat.Sold, 100, 5_500), world.Sell(taker, 1, 221));
        world.Holds();
    }

    [Fact]
    public void AnAnswerFromBeforeTheSaleDoesNotUndoTheBuyersSideOfIt()
    {
        var cell = world.Cell();
        world.Join(cell, 1, 450);
        var before = world.Answer();
        world.Sell(cell, 1, 105);

        cell.TakeThings(before, 105);

        Assert.Equal((55, 14_000L, 100L), cell.OutpostToTell().Select(t => (t.Message.PriceWh, t.Message.TreasuryWh, t.Message.StoreOre)).Single());
    }

    [Fact]
    public void ADownedPlayerTradesNothing()
    {
        var cell = world.Cell();
        cell.Adopt(new HandOver(2, OutpostWorld.AtCounter, null, Body: (byte)BodyState.Downed, Suit: 0, Ore: 100));
        cell.Adopt(new HandOver(3, OutpostWorld.AtCounter, null, Ore: 100));

        Assert.Equal(default, cell.TrySell(2, OutpostWorld.By(), 101));
        Assert.Equal(ThingAction.Ignored, cell.TryBank(2, (byte)BankAsk.Deposit, 101));
        Assert.NotNull(cell.TrySell(3, OutpostWorld.By(), 101).Booking);
    }

    [Fact]
    public void AnAnswerFromBeforeAHandOverDoesNotUndoWhatCameWithIt()
    {
        var west = world.Cell();
        world.Join(west, 1, 450);
        var before = world.Answer();
        world.Sell(west, 1, 101);
        var east = world.Cell(101);
        east.Adopt(west.Release(1)!);

        east.TakeThings(before, 101);

        Assert.Equal((350, 6_000L), (east.OreOf(1), east.BackpackOf(1)!.CellsWh));
    }
}
