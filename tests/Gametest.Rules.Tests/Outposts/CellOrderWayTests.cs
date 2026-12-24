using Gametest.Logic.Outposts;
using Gametest.Rules.Ledger;
using Gametest.Rules.Protocol;

namespace Gametest.Rules.Tests.Outposts;

// Whose the order is, told to one who comes into the world outside town, as it could have been read off the board.
public class CellOrderWayTests
{
    private static readonly State Outside = new(-160_000, 33_000, 0);

    private readonly OutpostWorld world = new();

    private void Take(Cell cell, int player) =>
        cell.SettleDeal(cell.TryTakeOrder(player, OutpostWorld.By(), 101).Booking!.Key, world.Book.Book(OutpostWorld.ToTransfer(OutpostBookings.TakeOrder(player, OutpostWorld.By(), 101))), 101);

    [Fact]
    public void OneWhoseWindowWasClosedOnTheWayIsToldOnceWhoseOrderItIs()
    {
        var cell = world.Cell();
        world.Join(cell, 1, 0, OutpostWorld.At(OutpostPlace.Board));
        Take(cell, 1);
        cell.Join(2, Outside, "abc");

        Assert.Equal([(2, new OrderNow(1, 0, 0))], cell.OrderToTell());
        Assert.Empty(cell.OrderToTell());
        Assert.DoesNotContain(cell.OutpostToTell(), t => t.PlayerId == 2);
    }

    [Fact]
    public void ItIsToldWhenTheLedgerHasSaidWhoseItIs()
    {
        var cell = world.Cell();
        world.Join(cell, 1, 0, OutpostWorld.At(OutpostPlace.Board));
        Take(cell, 1);
        var fresh = new Cell { Outpost = true };
        fresh.Tick(200);
        fresh.Join(2, Outside, "abc");

        Assert.Empty(fresh.OrderToTell());
        world.Tell(fresh, 201);
        Assert.Equal([(2, new OrderNow(1, 0, 0))], fresh.OrderToTell());
    }

    [Fact]
    public void WhatIsTakenWhileAPlayerIsOutIsNotToldOutThere()
    {
        var cell = world.Cell();
        world.Join(cell, 1, 0, OutpostWorld.At(OutpostPlace.Board));
        world.Join(cell, 2, 0, OutpostWorld.At(OutpostPlace.Locker));
        Assert.Empty(cell.OrderToTell());
        cell.Update(2, new PlayerState(1, Outside));
        Take(cell, 1);

        Assert.Empty(cell.OrderToTell());
    }

    [Fact]
    public void AWorldWithoutTheOutpostTellsOfNoOrder()
    {
        var cell = new Cell();
        cell.Join(2, Outside, "abc");

        Assert.Empty(cell.OrderToTell());
    }
}
