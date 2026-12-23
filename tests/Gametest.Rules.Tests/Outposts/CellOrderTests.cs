using Gametest.Logic.Ledger;
using Gametest.Logic.Outposts;
using Gametest.Rules.Ledger;
using Gametest.Rules.Protocol;

namespace Gametest.Rules.Tests.Outposts;

public class CellOrderTests
{
    private static readonly State AtBoard = OutpostWorld.At(OutpostPlace.Board);

    private readonly OutpostWorld world = new();

    private static Told Told(ToldWhat what, int ore = 0, int wh = 0, int missing = 0) => new((byte)what, ore, wh, missing);

    private Told Settle(Cell cell, (BookRequest? Booking, Told? Told) press, uint turn) =>
        press.Booking is { } booking
            ? cell.SettleDeal(booking.Key, world.Book.Book(OutpostWorld.ToTransfer(booking)), turn)!.Value.Message
            : press.Told!;

    private Told Take(Cell cell, int player, uint turn) => Settle(cell, cell.TryTakeOrder(player, OutpostWorld.By(), turn), turn);

    private Told Deliver(Cell cell, int player, uint turn) => Settle(cell, cell.TryDeliver(player, OutpostWorld.By(), turn), turn);

    private static OrderNow Order(Cell cell) => cell.OutpostToTell()[0].Message.Order!;

    [Fact]
    public void OneTakesTheOrderAndTheOtherIsToldSo()
    {
        var cell = world.Cell();
        world.Join(cell, 1, 450, AtBoard);
        world.Join(cell, 2, 450, AtBoard);
        Assert.Equal(new OrderNow(OrderNow.NoOne, 0, 0), Order(cell));

        Assert.Equal(Told(ToldWhat.OrderIsYours), Take(cell, 1, 101));

        Assert.Equal(new OrderNow(1, 0, 0), Order(cell));
        Assert.Equal(Told(ToldWhat.OrderIsTaken), Take(cell, 2, 102));
        Assert.Equal(Told(ToldWhat.OrderIsTaken), Deliver(cell, 2, 102));
        Assert.Equal(Told(ToldWhat.OrderIsYours), Take(cell, 1, 103));
        world.Tell(cell, 110);
        Assert.Equal(new OrderNow(1, 0, 0), OrderAfter(cell));
        world.Holds();
    }

    [Fact]
    public void TheTakerIsPaidForEachWeighingAndToldWhatIsShort()
    {
        var cell = world.Cell();
        world.Join(cell, 1, 450, AtBoard);
        Assert.Equal(Told(ToldWhat.TakeItFirst), Deliver(cell, 1, 101));
        Take(cell, 1, 102);

        Assert.Equal(Told(ToldWhat.Delivered, 100, 8_000, 300), Deliver(cell, 1, 103));
        Assert.Equal((350, 8_000L), (cell.OreOf(1), cell.BackpackOf(1)!.CellsWh));
        Assert.Equal(new OrderNow(1, 100, 100), Order(cell));
        Assert.Equal(Told(ToldWhat.Delivered, 100, 8_000, 200), Deliver(cell, 1, 104));
        Assert.Equal(Told(ToldWhat.Delivered, 100, 8_000, 100), Deliver(cell, 1, 105));
        Assert.Equal(Told(ToldWhat.Delivered, 100, 8_000), Deliver(cell, 1, 106));

        Assert.Equal(new OrderNow(OrderNow.Filled, 400, 400), Order(cell));
        Assert.Equal(Told(ToldWhat.OrderIsFilled), Deliver(cell, 1, 107));
        Assert.Equal(Told(ToldWhat.OrderIsFilled), Take(cell, 1, 107));
        Assert.Equal((50L, 32_000L), (world.Ore("player:1"), world.Book.BalanceOf("player:1")));
        Assert.Equal((400L, 0L), (world.Ore("actor:foundry"), world.Book.BalanceOf("order:1")));
        Assert.Equal(1, world.Book.BalanceOf("sink:filled", "order-1"));
        world.Holds();
    }

    [Fact]
    public void ALedgerThatHasSeenTheOrderFilledSaysSoToAFreshCell()
    {
        var cell = world.Cell();
        world.Join(cell, 1, 450, AtBoard);
        Take(cell, 1, 101);
        for (var turn = 102u; turn < 106; turn++)
        {
            Deliver(cell, 1, turn);
        }

        var fresh = world.Cell(200);
        fresh.Join(5, AtBoard, "abc");

        Assert.Equal(new OrderNow(OrderNow.Filled, 400, 400), Order(fresh));
    }

    [Fact]
    public void AHalfFilledOrderAndItsTakerOutliveTheServer()
    {
        var fallen = world.Cell();
        world.Join(fallen, 1, 450, AtBoard);
        Take(fallen, 1, 101);
        Deliver(fallen, 1, 102);
        var save = fallen.SaveOf(1)!;

        // One more delivery is booked, and the server falls before it hears so.
        var lost = fallen.TryDeliver(1, OutpostWorld.By(), 103).Booking!;
        world.Book.Book(OutpostWorld.ToTransfer(lost));

        var taker = world.Cell(200);
        taker.TakeSave([new SavedPlayer(save, 0, -1, 0, 100)]);
        taker.Expect(1);
        taker.Update(1, new PlayerState(1, save.State));
        world.Tell(taker, 200);

        Assert.Equal(new OrderNow(1, 200, 200), Order(taker));
        Assert.Equal((250, 16_000L), (taker.OreOf(1), taker.BackpackOf(1)!.CellsWh));
        Assert.Equal(Told(ToldWhat.Delivered, 100, 8_000, 100), Deliver(taker, 1, 201));
        world.Holds();
    }

    [Fact]
    public void TheSameDeliverySentAgainIsPaidOnce()
    {
        var cell = world.Cell();
        world.Join(cell, 1, 450, AtBoard);
        Take(cell, 1, 101);
        var booking = OutpostWorld.ToTransfer(cell.TryDeliver(1, OutpostWorld.By(), 102).Booking!);

        Assert.Equal(BookOutcome.Booked, world.Book.Book(booking));
        Assert.Equal(BookOutcome.Duplicate, world.Book.Book(booking));

        Assert.Equal(Told(ToldWhat.Delivered, 100, 8_000, 300), cell.SettleDeal(booking.Key, BookOutcome.Duplicate, 112, resent: true)!.Value.Message);
        Assert.Equal(8_000, world.Book.BalanceOf("player:1"));
    }

    [Fact]
    public void ThereIsNoPayForMoreThanWasOrdered()
    {
        var cell = world.Cell();
        world.Join(cell, 1, 1000, AtBoard);
        Take(cell, 1, 101);
        for (var turn = 102u; turn < 105; turn++)
        {
            Deliver(cell, 1, turn);
        }

        // Two deliveries of the last hundred, from a server and the one that replaced it: only one is paid.
        var one = OutpostBookings.Deliver(1, 100, last: true, OutpostWorld.By(1), 105);
        var two = OutpostBookings.Deliver(1, 100, last: true, OutpostWorld.By(2), 105);

        Assert.Equal(BookOutcome.Booked, world.Book.Book(OutpostWorld.ToTransfer(one)));
        Assert.Equal(BookOutcome.Lacking, world.Book.Book(OutpostWorld.ToTransfer(two)));
        Assert.Equal((600L, 32_000L), (world.Ore("player:1"), world.Book.BalanceOf("player:1")));
    }

    [Fact]
    public void TwoWhoTakeItAtOnceOnTwoServersAreOneTaker()
    {
        var west = world.Cell();
        var east = world.Cell();
        world.Join(west, 1, 0, AtBoard);
        world.Join(east, 2, 0, AtBoard);

        var first = west.TryTakeOrder(1, OutpostWorld.By(1), 101);
        var second = east.TryTakeOrder(2, OutpostWorld.By(2), 101);

        Assert.Equal(Told(ToldWhat.OrderIsYours), Settle(west, first, 101));
        Assert.Equal(Told(ToldWhat.OrderIsTaken), Settle(east, second, 101));
        world.Tell(east, 120);
        Assert.Equal(1, Order(east).Taker);
    }

    [Fact]
    public void ThePressIsRefusedWithItsReason()
    {
        var cell = world.Cell();
        world.Join(cell, 1, 100, OutpostWorld.AtCounter);
        world.Join(cell, 2, 0, AtBoard);

        Assert.Equal(Told(ToldWhat.OutOfReach), Take(cell, 1, 101));
        Assert.Equal(Told(ToldWhat.OutOfReach), Deliver(cell, 1, 101));
        Assert.Equal(default, cell.TryTakeOrder(9, OutpostWorld.By(), 101));
        Assert.Equal(default, cell.TryDeliver(9, OutpostWorld.By(), 101));
        Assert.NotNull(cell.TryTakeOrder(2, OutpostWorld.By(), 101).Booking);
        Assert.Equal(Told(ToldWhat.OneAtATime), cell.TryDeliver(2, OutpostWorld.By(), 101).Told);
    }

    [Fact]
    public void TheTakerWithEmptyHandsIsToldSo()
    {
        var cell = world.Cell();
        world.Join(cell, 1, 0, AtBoard);
        Take(cell, 1, 101);

        Assert.Equal(Told(ToldWhat.NoOre), Deliver(cell, 1, 102));
    }

    [Fact]
    public void BeforeTheOrderIsHungUpItIsNotToldOf()
    {
        var cell = new Cell { Outpost = true };
        cell.Join(1, AtBoard, "abc");
        cell.TakeThings(new ThingsReply([], [new HoldingNow("actor:buyer", "cells", 20_000)]), 1);

        Assert.Null(Assert.Single(cell.OutpostToTell()).Message.Order);
        Assert.Equal(Told(ToldWhat.OneAtATime), cell.TryTakeOrder(1, OutpostWorld.By(), 2).Told);

        cell.TakeThings(new ThingsReply([], [new HoldingNow("order:1", "cells", 32_000)]), 3);
        Assert.Equal(Told(ToldWhat.OneAtATime), cell.TryTakeOrder(1, OutpostWorld.By(), 4).Told);
    }

    private static OrderNow? OrderAfter(Cell cell)
    {
        // Out of town and back, so that the outpost is told again.
        cell.Update(1, new PlayerState(1, new State(-170_000, 33_000, 0)));
        cell.OutpostToTell();
        cell.Update(1, new PlayerState(2, AtBoard));
        return cell.OutpostToTell().Single(t => t.PlayerId == 1).Message.Order;
    }
}
