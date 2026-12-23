using Gametest.Logic.Ledger;
using Gametest.Logic.Outposts;
using Gametest.Logic.Things;
using Gametest.Rules.Ledger;
using Gametest.Rules.Protocol;

namespace Gametest.Rules.Tests.Outposts;

public class CellLockerTests
{
    private const int Tool = 100_011;
    private const int Torch = 100_012;
    private const int Pack = 100_013;
    private const int Suit = 100_014;

    private static readonly State AtLocker = OutpostWorld.At(OutpostPlace.Locker);

    private readonly OutpostWorld world = new();

    private Cell WithPlayer(int player = 1, State? at = null)
    {
        var cell = world.Cell();
        Stock(player);
        world.Join(cell, player, 0, at ?? AtLocker);
        return cell;
    }

    private void Stock(int player)
    {
        foreach (var booking in OutpostBookings.StockLocker(player))
        {
            Assert.Equal(BookOutcome.Booked, world.Book.Book(OutpostWorld.ToTransfer(booking)));
        }
    }

    // One press at the locker, booked and answered; the refusal when there was none to book.
    private ThingRefusal Move(Cell cell, int player, int thing, bool takeOut, uint turn)
    {
        var (booking, refusal) = cell.TryMoveLocker(player, thing, takeOut, turn);
        return booking is null
            ? refusal
            : (ThingRefusal)cell.Settle(booking.Key, world.Book.Book(OutpostWorld.ToTransfer(booking)), turn).Single().Message.Refusal;
    }

    private string OwnerOf(int thing) => world.Book.Things().Single(t => t.Asset == LedgerAssets.Crate(thing)).Owner;

    [Fact]
    public void TwoGoWithMeAndTheRestStaysMine()
    {
        var cell = WithPlayer();
        Assert.Equal([Tool, Torch, Pack, Suit], cell.InLockerOf(1));

        Assert.Equal(ThingRefusal.None, Move(cell, 1, Torch, true, 101));
        Assert.Equal(ThingRefusal.None, Move(cell, 1, Pack, true, 102));
        Assert.Equal(ThingRefusal.EnoughAlong, Move(cell, 1, Tool, true, 103));

        Assert.Equal([Torch, Pack], cell.CarriedBy(1));
        Assert.Equal([Tool, Suit], cell.InLockerOf(1));
        Assert.Equal(("player:1", "locker:1"), (OwnerOf(Torch), OwnerOf(Tool)));

        // Put back, and the other comes along.
        Assert.Equal(ThingRefusal.None, Move(cell, 1, Pack, false, 104));
        Assert.Equal(ThingRefusal.None, Move(cell, 1, Tool, true, 105));
        Assert.Equal([Torch, Tool], cell.CarriedBy(1));
        Assert.Equal([Pack, Suit], cell.InLockerOf(1));
    }

    [Fact]
    public void TheToolFromTheLockerIsAToolInTheHand()
    {
        var cell = WithPlayer();
        Move(cell, 1, Tool, true, 101);

        Assert.Equal(ThingRefusal.None, cell.TryPlace(1, Tool, (byte)GearPlace.Tool, 102));
        cell.FinishMoves(200);
        Assert.Equal(ToolWhere.InHand, cell.ToolWhereOf(1, ThingKind.Tool));
        Assert.Equal(1_000, WithPack(cell).ChargesWh![^1]);
    }

    private BackpackNow WithPack(Cell cell)
    {
        Move(cell, 1, Pack, true, 201);
        return cell.BackpackOf(1)!;
    }

    [Fact]
    public void ThePressIsRefusedWithItsReason()
    {
        var cell = WithPlayer();
        Stock(2);
        world.Join(cell, 2, 0, OutpostWorld.AtCounter);

        Assert.Equal(ThingRefusal.OutOfReach, Move(cell, 2, 100_021, true, 101));
        Assert.Equal(ThingRefusal.NotYours, Move(cell, 1, 100_021, true, 101));
        Assert.Equal(ThingRefusal.NotYours, Move(cell, 1, Tool, false, 101));
        Assert.Equal(ThingRefusal.NotYours, Move(cell, 1, 0, false, 101));
        Assert.Equal(ThingAction.Ignored, cell.TryMoveLocker(9, Tool, true, 101));
        Assert.NotNull(cell.TryMoveLocker(1, Tool, true, 101).Booking);
        Assert.Equal(ThingRefusal.NotFree, Move(cell, 1, Tool, true, 101));
    }

    [Fact]
    public void TwoPressesAtOnceStillGiveTwoThingsAtMost()
    {
        var cell = WithPlayer();
        Assert.NotNull(cell.TryMoveLocker(1, Tool, true, 101).Booking);
        Assert.NotNull(cell.TryMoveLocker(1, Torch, true, 101).Booking);

        Assert.Equal(ThingRefusal.EnoughAlong, cell.TryMoveLocker(1, Pack, true, 101).Refusal);
    }

    [Fact]
    public void AWorldWithoutTheOutpostHasNoLockers()
    {
        var cell = new Cell();
        cell.Join(1, AtLocker, "abc");

        Assert.Equal(ThingAction.Ignored, cell.TryMoveLocker(1, Tool, true, 1));
        Assert.Empty(cell.LockersToTell());
    }

    [Fact]
    public void EachIsToldOfItsOwnLockerWhenItChanges()
    {
        var cell = WithPlayer();
        Stock(2);
        world.Join(cell, 2, 0, OutpostWorld.AtCounter);

        var told = cell.LockersToTell();
        Assert.Equal([1, 2], told.Select(t => t.PlayerId));
        Assert.Equal([Tool, Torch, Pack, Suit], told[0].Message.Things.Select(t => t.Id));
        Assert.Equal([100_021, 100_022, 100_023, 100_024], told[1].Message.Things.Select(t => t.Id));
        Assert.Empty(cell.LockersToTell());

        Move(cell, 1, Torch, true, 101);
        Assert.Equal([Tool, Pack, Suit], Assert.Single(cell.LockersToTell()).Message.Things.Select(t => t.Id));
    }

    [Fact]
    public void WhatWasTakenAndWhatWasLeftOutliveTheServer()
    {
        var fallen = WithPlayer();
        Move(fallen, 1, Torch, true, 101);
        var save = fallen.SaveOf(1)!;

        // One more is taken, booked, and the server falls before it hears so.
        world.Book.Book(OutpostWorld.ToTransfer(fallen.TryMoveLocker(1, Tool, true, 102).Booking!));

        var taker = world.Cell(200);
        taker.TakeSave([new SavedPlayer(save, 0, -1, 0, 100)]);
        taker.Expect(1);
        taker.Update(1, new PlayerState(1, save.State));
        Assert.Equal([Torch], taker.CarriedBy(1));

        world.Tell(taker, 201);
        Assert.Equal([Torch, Tool], taker.CarriedBy(1));
        Assert.Equal([Pack, Suit], taker.InLockerOf(1));
    }

    [Fact]
    public void ACellThatHasNeverSeenTheLockerKnowsWhatItIsHandedOver()
    {
        var west = WithPlayer();
        Move(west, 1, Torch, true, 101);
        var east = new Cell { Outpost = true };

        east.Adopt(west.Release(1)!);

        Assert.Equal(CrateMeasures.Of(GearThings.CuttingTorch).WeightG, east.CarriedG(1));
        Assert.Equal(CrateRecipeWire.Of(GearThings.CuttingTorch), Assert.Single(east.BackpackOf(1)!.Carried).Recipe);
    }

    [Fact]
    public void AThingPutDownOutsideIsPickedUpAsAnyOther()
    {
        var cell = WithPlayer();
        Move(cell, 1, Torch, true, 101);
        var drop = cell.TryPutDown(1, Torch, 102).Booking!;
        cell.Settle(drop.Key, world.Book.Book(OutpostWorld.ToTransfer(drop)), 102);

        Assert.Equal("ground", OwnerOf(Torch));
        Assert.Equal(Torch, Assert.Single(cell.GroundThings).Id);
        Assert.NotNull(cell.TryPickUp(1, 0, 103).Booking);
    }

    [Fact]
    public void AStockIsMadeOnceAndItsPackIsCharged()
    {
        Stock(1);

        Assert.All(OutpostBookings.StockLocker(1), b => Assert.Equal(BookOutcome.Duplicate, world.Book.Book(OutpostWorld.ToTransfer(b))));
        Assert.Equal(1_000, world.Book.BalanceOf("thing:100013"));
        Assert.Equal(4, world.Book.Things().Count(t => t.Owner == "locker:1"));
        Assert.DoesNotContain(world.Book.Holdings(), h => h.Account.StartsWith("locker", StringComparison.Ordinal));
    }

    [Fact]
    public void WhatNewPlayersStartWithIsBookedFromASourceOfItsOwn()
    {
        var kit = OutpostBookings.StockLocker(7);

        Assert.All(kit, b => Assert.Equal("source:starting-kit", b.From));
        Assert.Equal(1_000, kit.Where(b => b.Asset == LedgerAssets.Cells).Sum(b => b.Amount));
        Assert.All(kit, b => Assert.Equal(BookOutcome.Booked, Transfer.Check(OutpostWorld.ToTransfer(b))));
    }
}
