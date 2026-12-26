using Gametest.Logic;
using Gametest.Logic.Ledger;
using Gametest.Logic.Outposts;
using Gametest.Logic.Things;
using Gametest.Rules.Ledger;
using Gametest.Rules.Protocol;
using Gametest.Rules.Tests.Outposts;

namespace Gametest.Rules.Tests.Saving;

/// <summary>What was worn is worn again: the saved row says where, and the ledger alone says what one has.</summary>
public class WearAgainTests
{
    private const byte Chest = (byte)GearPlace.ChestPlate;
    private const byte Hand = (byte)GearPlace.Tool;

    // A join is handled before its turn's tick, as the cell server does it: the last tick was 100, and this is the turn of the join.
    private const uint Joined = 101;

    // An evening on which the time of one who called for help in turn 1 is long up.
    private const uint Evening = 10_000;

    private static readonly int Tool = Locker.StockOf(1)[0].Id;
    private static readonly int Torch = Locker.StockOf(1)[1].Id;
    private static readonly int Suit = Locker.StockOf(1)[3].Id;

    private readonly OutpostWorld world = new();
    private Cell cell;

    public WearAgainTests()
    {
        foreach (var booking in OutpostBookings.StockLocker(1))
        {
            world.Book.Book(OutpostWorld.ToTransfer(booking));
        }

        cell = world.Cell();
        cell.Join(1, OutpostWorld.At(OutpostPlace.Locker), "abc");
    }

    [Fact]
    public void WhatWasWornIsWornAgain()
    {
        Fetch(Suit, Tool);
        cell.WearAgain(1, Saved((Suit, Chest), (Tool, Hand)));

        var (playerId, told) = Assert.Single(world.Tell(cell, Joined));

        Assert.Equal(1, playerId);
        Assert.Equal([(Tool, Hand), (Suit, Chest)], Worn(told));
        Assert.Equal((0, 0), (told.MovingThingId, told.MovingTurnsLeft));
        Assert.Equal(GearPlace.ChestPlate, cell.PlaceOf(1, Suit));

        // And so it is saved, and goes with it over a border.
        Assert.Equal([Hand, Chest], cell.SaveOf(1)!.Places);
        Assert.False(cell.WaitsToWear(1));
    }

    [Fact]
    public void AThingTheLedgerDoesNotGiveIsNotWorn()
    {
        Fetch(Tool);
        cell.WearAgain(1, Saved((Suit, Chest), (Torch, Hand)));

        var (_, told) = Assert.Single(world.Tell(cell, Joined));

        Assert.Equal([(Tool, (byte)0)], Worn(told));
        Assert.Equal([Tool], cell.CarriedBy(1));

        // Not later either, when it has fetched it.
        Fetch(Suit);
        Assert.Equal([(Tool, (byte)0), (Suit, (byte)0)], Worn(Assert.Single(world.Tell(cell, 121)).Message));
    }

    [Fact]
    public void AnAnswerAskedForBeforeTheJoinDoesNotPutAnythingOn()
    {
        Fetch(Suit);
        cell.WearAgain(1, Saved((Suit, Chest)));

        Assert.Equal([(Suit, (byte)0)], Worn(Assert.Single(world.Tell(cell, Joined - 1)).Message));
        Assert.True(cell.WaitsToWear(1));

        // It has the thing already, and is told all the same.
        Assert.Equal([(Suit, Chest)], Worn(Assert.Single(world.Tell(cell, Joined)).Message));
    }

    [Fact]
    public void TheSavedRowMayComeAfterTheLedger()
    {
        Fetch(Suit);
        cell.AwaitWorn(1, Joined);
        Assert.Equal([(Suit, (byte)0)], Worn(Assert.Single(world.Tell(cell, Joined)).Message));
        Assert.True(cell.WaitsToWear(1));

        cell.WearAgain(1, Saved((Suit, Chest)));

        Assert.True(cell.WaitsToWear(1));
        Assert.Equal([(Suit, Chest)], Worn(Assert.Single(world.Tell(cell, 121)).Message));
        Assert.False(cell.WaitsToWear(1));
    }

    [Fact]
    public void ATakenPlaceAndAThingOnItsWayAreLeftAlone()
    {
        Fetch(Tool, Torch, Suit);
        world.Tell(cell, Joined);
        Place(Torch, Hand, 102);

        // The tool hand is taken since, and the suit is on its way back into the locker.
        Assert.NotNull(cell.TryMoveLocker(1, Suit, takeOut: false, 140).Booking);
        cell.WearAgain(1, Saved((Tool, Hand), (Suit, Chest)));
        Assert.Empty(world.Tell(cell, 141));

        Assert.Equal((GearPlace.None, GearPlace.Tool, GearPlace.None), (cell.PlaceOf(1, Tool), cell.PlaceOf(1, Torch), cell.PlaceOf(1, Suit)));
    }

    // The move goes on as it was, and what it brings is there at its end.
    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void AMoveUnderWayGoesOn(bool ofTheSameThing)
    {
        Fetch(Tool, Torch);
        world.Tell(cell, Joined);
        var moving = ofTheSameThing ? Tool : Torch;
        Assert.Equal(ThingRefusal.None, cell.TryPlace(1, moving, Hand, 102));

        cell.WearAgain(1, Saved((Tool, Hand)));
        Assert.Empty(world.Tell(cell, 103));

        Assert.Equal((GearPlace.None, GearPlace.None), (cell.PlaceOf(1, Tool), cell.PlaceOf(1, Torch)));
        Assert.Single(cell.FinishMoves(132));
        Assert.Equal(GearPlace.Tool, cell.PlaceOf(1, moving));
        Assert.Equal(1, cell.CarriedBy(1).Count(id => cell.PlaceOf(1, id) != GearPlace.None));
    }

    [Fact]
    public void APlaceTheKindDoesNotGoToIsPassedOver()
    {
        Fetch(Tool, Suit);
        cell.WearAgain(1, Saved((Tool, Chest), (Suit, Hand)));

        var (_, told) = Assert.Single(world.Tell(cell, Joined));

        Assert.Equal([(Tool, (byte)0), (Suit, (byte)0)], Worn(told));
    }

    [Fact]
    public void PlacesOfAnotherLengthThanTheThingsAreReadAsNone()
    {
        Fetch(Tool, Suit);
        cell.AwaitWorn(1, Joined);
        cell.WearAgain(1, new HandOver(1, OutpostWorld.AtCounter, 40, Carried: [Tool, Suit], Places: [Hand]));

        Assert.False(cell.WaitsToWear(1));
        Assert.Equal([(Tool, (byte)0), (Suit, (byte)0)], Worn(Assert.Single(world.Tell(cell, Joined)).Message));
    }

    [Fact]
    public void ItIsDoneOnce()
    {
        Fetch(Suit);
        cell.WearAgain(1, Saved((Suit, Chest)));
        world.Tell(cell, Joined);
        Place(Suit, 0, 102);

        Assert.Empty(world.Tell(cell, 221));

        Assert.Equal(GearPlace.None, cell.PlaceOf(1, Suit));
    }

    [Fact]
    public void OneOfWhomNothingIsSavedWaitsForNothing()
    {
        cell.AwaitWorn(1, Joined);
        Assert.True(cell.WaitsToWear(1));
        cell.WearAgain(1, null);
        Assert.False(cell.WaitsToWear(1));

        // Nor does one who is not here, or who has left meanwhile.
        cell.AwaitWorn(2, Joined);
        cell.WearAgain(2, Saved((Suit, Chest)));
        Assert.False(cell.WaitsToWear(2));
        cell.AwaitWorn(1, Joined);
        cell.Leave(1);
        Assert.False(cell.WaitsToWear(1));
        cell.Join(1, OutpostWorld.AtCounter, "abc");
        Assert.False(cell.WaitsToWear(1));
    }

    // It would come to the next cell server with its things in the backpack; but nobody is held for long.
    [Fact]
    public void OneIsNotHandedOverBeforeItIsKnownWhatItWore()
    {
        cell.AwaitWorn(1, Joined);
        Assert.True(cell.WaitsForThings(1, 102));
        Assert.True(cell.WaitsForThings(1, Joined + Cell.WearWaitTurns - 1));
        Assert.False(cell.WaitsForThings(1, Joined + Cell.WearWaitTurns));

        cell.WearAgain(1, Saved((Suit, Chest)));
        Assert.True(cell.WaitsForThings(1, 103));
        world.Tell(cell, Joined);
        Assert.False(cell.WaitsForThings(1, 104));
    }

    // It came in the cell server's first turn: the cell has had no tick, and knows no turn of its own yet.
    [Fact]
    public void OneIsHeldAsLongInTheFirstTurnOfAll()
    {
        cell.AwaitWorn(1, Evening);

        Assert.True(cell.WaitsForThings(1, Evening + 1));
        Assert.True(cell.WaitsForThings(1, Evening + Cell.WearWaitTurns - 1));
        Assert.False(cell.WaitsForThings(1, Evening + Cell.WearWaitTurns));
    }

    // What is worn stays on one who falls. Which it was is known only when the row has come.
    [Fact]
    public void AFallWaitsForWhatWasWorn()
    {
        Fetch(Tool, Suit);
        Down();
        cell.AwaitWorn(1, Evening);
        world.Tell(cell, Evening + 1);
        Assert.Empty(cell.Falls(OutpostWorld.By(), Evening + 2));

        cell.WearAgain(1, Saved((Tool, Hand), (Suit, Chest)));
        Assert.Empty(cell.Falls(OutpostWorld.By(), Evening + 3));
        world.Tell(cell, Evening + 20);

        var fall = Assert.Single(cell.Falls(OutpostWorld.By(), Evening + 21));
        Assert.Equal([LedgerAssets.Crate(Tool)], fall.And.Select(l => l.Asset));
    }

    [Fact]
    public void AFallDoesNotWaitForAnAnswerThatNeverComes()
    {
        Fetch(Tool, Suit);
        Down();
        cell.AwaitWorn(1, Evening);
        world.Tell(cell, Evening + 1);
        Assert.Empty(cell.Falls(OutpostWorld.By(), Evening + Cell.WearWaitTurns - 1));

        var fall = Assert.Single(cell.Falls(OutpostWorld.By(), Evening + Cell.WearWaitTurns));
        Assert.Equal([LedgerAssets.Crate(Tool), LedgerAssets.Crate(Suit)], fall.And.Select(l => l.Asset));
    }

    // The window closes before it is known what one wore. The body that stands on is dressed as ever, is saved so, and shows it to
    // the window that comes back.
    [Fact]
    public void ABodyThatStandsWithoutAWindowPutsOnWhatItWore()
    {
        cell = new Cell { Outpost = true, LogOut = true };
        cell.Tick(Evening);
        cell.Join(1, new State(-90_000, 0, 0), "abc");
        Fetch(Tool, Suit);
        cell.AwaitWorn(1, Evening + 1);
        Assert.True(cell.WindowLeft(1));
        cell.Tick(Evening + 1);
        Assert.True(cell.WaitsToWear(1));

        cell.WearAgain(1, Saved((Tool, Hand), (Suit, Chest)));
        world.Tell(cell, Evening + 2);

        Assert.False(cell.WaitsToWear(1));
        var saved = cell.SaveOf(1)!;
        Assert.True(saved.Away && saved.LeavesAt > Evening);
        Assert.Equal([Hand, Chest], saved.Places);
        Assert.True(cell.WindowBack(1));
        Assert.Equal([(Tool, Hand), (Suit, Chest)], Worn(Assert.Single(cell.TakeUpBackpacks()).Message));
    }

    // It lay down when all was closed, and called for help then.
    private void Down()
    {
        cell = new Cell { Outpost = true, Distress = true };
        cell.Tick(Evening);
        cell.Join(1, new State(-90_000, 0, 0), "abc", condition: new Condition(0, BodyState.Downed), calledAt: 1);
    }

    private void Fetch(params int[] things)
    {
        foreach (var thing in things)
        {
            Assert.Equal(BookOutcome.Booked, world.Book.Book(OutpostWorld.ToTransfer(OutpostBookings.TakeFromLocker(thing, 1, 1))));
        }
    }

    // A move from its start to its end.
    private void Place(int thing, byte place, uint turn)
    {
        Assert.Equal(ThingRefusal.None, cell.TryPlace(1, thing, place, turn));
        Assert.Single(cell.FinishMoves(turn + 100));
    }

    private static HandOver Saved(params (int Thing, byte Place)[] worn) =>
        new(1, OutpostWorld.AtCounter, 40, Carried: [.. worn.Select(w => w.Thing)], Places: [.. worn.Select(w => w.Place)]);

    private static (int Thing, byte Place)[] Worn(BackpackNow told) => [.. told.Carried.Select(t => t.Id).Zip(told.Places!)];
}
