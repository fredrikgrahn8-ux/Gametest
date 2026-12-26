using Gametest.Logic;
using Gametest.Logic.Ledger;
using Gametest.Logic.Things;
using Gametest.Rules.Protocol;

namespace Gametest.Rules.Tests;

// The cell keeps each member's places: a move takes its seconds on the server's turns, and the places go with a
// hand-over and a save; a move under way does not.
public class CellGearTests
{
    // The test tool 5 and the test suit 6, and any other things, a metre east of member 1; member 2 two metres east.
    private static Cell Laid(params (int Id, CrateRecipe Recipe)[] others)
    {
        var cell = new Cell
        {
            GroundThings =
            [
                (5, 100, 0, GearThings.TestTool),
                (6, 100, 0, GearThings.TestSuit),
                .. others.Select(o => (o.Id, 100, 0, o.Recipe)),
            ],
        };
        cell.Join(1, new State(0, 0, 0), "abc");
        cell.Join(2, new State(200, 0, 0), "abc");
        cell.TakeThings(new ThingsReply([]), 0);
        return cell;
    }

    // Small crates of 96 g: with fourteen beside two things all sixteen slots are taken.
    private static readonly (int Id, CrateRecipe Recipe)[] Fourteen =
        [.. Enumerable.Range(20, 14).Select(id => (id, new CrateRecipe(100, 100, 100, 6, 300, 1)))];

    // As Carrying, with the fourteen in the backpack too, and a first crate on the ground.
    private static Cell CarryingSixteen()
    {
        var cell = Carrying([(2, CrateRecipe.First), .. Fourteen]);
        foreach (var (id, _) in Fourteen)
        {
            PickUp(cell, 1, id, 2);
        }

        return cell;
    }

    // A cell that knows the things and has no member, to take one over.
    private static Cell Taker(params (int Id, CrateRecipe Recipe)[] others) => new()
    {
        GroundThings =
        [
            (5, 100, 0, GearThings.TestTool),
            (6, 100, 0, GearThings.TestSuit),
            .. others.Select(o => (o.Id, 100, 0, o.Recipe)),
        ],
    };

    private static void PickUp(Cell cell, int player, int thing, uint turn)
    {
        var action = cell.TryPickUp(player, thing, turn);
        Assert.Equal(ThingRefusal.None, action.Refusal);
        cell.Settle(action.Booking!.Key, BookOutcome.Booked, turn);
    }

    // Member 1 carrying the tool and the suit, both in the backpack, at turn 2.
    private static Cell Carrying(params (int Id, CrateRecipe Recipe)[] others)
    {
        var cell = Laid(others);
        cell.Tick(1);
        PickUp(cell, 1, 5, 1);
        PickUp(cell, 1, 6, 1);
        cell.Tick(2);
        return cell;
    }

    // Ticks from one turn to another, both included, and returns what the moves that ended sent.
    private static List<(int PlayerId, BackpackNow Message)> Run(Cell cell, uint from, uint to)
    {
        List<(int PlayerId, BackpackNow Message)> sent = [];
        for (var turn = from; turn <= to; turn++)
        {
            cell.Tick(turn);
            sent.AddRange(cell.FinishMoves(turn));
        }

        return sent;
    }

    // Puts a thing of member 1's in a place, starting at the turn, and runs until the move has ended; returns the turn after.
    private static uint Place(Cell cell, int thing, GearPlace place, uint turn)
    {
        cell.Tick(turn);
        Assert.Equal(ThingRefusal.None, cell.TryPlace(1, thing, (byte)place, turn));
        var seconds = GearPlaces.MoveSeconds(cell.PlaceOf(1, thing), place);
        var end = turn + (uint)(seconds * 10);
        Run(cell, turn + 1, end);
        Assert.Equal(place, cell.PlaceOf(1, thing));
        return end + 1;
    }

    // Member 1 with the tool in hand and the suit worn; returns the turn after.
    private static uint Dressed(Cell cell)
    {
        var next = Place(cell, 5, GearPlace.Tool, 3);
        return Place(cell, 6, GearPlace.ChestPlate, next);
    }

    [Fact]
    public void TakingTheToolInHandTakesThreeSeconds()
    {
        var cell = Carrying();
        cell.Tick(10);

        Assert.Equal(ThingRefusal.None, cell.TryPlace(1, 5, 17, 10));

        var moving = cell.BackpackOf(1)!;
        Assert.Equal(5, moving.MovingThingId);
        Assert.Equal(17, moving.MovingTo);
        Assert.Equal(30, moving.MovingTurnsLeft);
        Assert.Equal(new byte[] { 0, 0 }, moving.Places);
        Assert.Empty(Run(cell, 11, 39));
        Assert.Equal(1, cell.BackpackOf(1)!.MovingTurnsLeft);
        var (player, done) = Assert.Single(Run(cell, 40, 40));
        Assert.Equal(1, player);
        Assert.Equal(new byte[] { 17, 0 }, done.Places);
        Assert.Equal(0, done.MovingThingId);
        Assert.Equal(0, done.MovingTo);
        Assert.Equal(0, done.MovingTurnsLeft);
        Assert.Equal(GearPlace.Tool, cell.PlaceOf(1, 5));
        Assert.Empty(Run(cell, 41, 45));
    }

    [Fact]
    public void ThingZeroTakesTheFirstThatGoesThere()
    {
        var cell = Carrying();
        cell.Tick(10);

        Assert.Equal(ThingRefusal.None, cell.TryPlace(1, 0, 17, 10));
        Assert.Equal(5, cell.BackpackOf(1)!.MovingThingId);
        Run(cell, 11, 40);
        Assert.Equal(ThingRefusal.None, cell.TryPlace(1, 0, 3, 41));

        var moving = cell.BackpackOf(1)!;
        Assert.Equal(6, moving.MovingThingId);
        Assert.Equal(3, moving.MovingTo);
    }

    [Fact]
    public void ASecondPressDuringAMoveIsBusy()
    {
        var cell = Carrying();
        cell.Tick(10);

        Assert.Equal(ThingRefusal.None, cell.TryPlace(1, 0, 17, 10));
        Assert.Equal(ThingRefusal.Busy, cell.TryPlace(1, 0, 17, 11));
        Assert.Equal(ThingRefusal.Busy, cell.TryPlace(1, 0, 3, 11));
        Assert.Equal(ThingRefusal.Busy, cell.TryPlace(1, 0, 0, 11));
        Assert.Equal(5, cell.BackpackOf(1)!.MovingThingId);
    }

    [Fact]
    public void ASecondWearPressDuringAMoveIsBusy()
    {
        var cell = Carrying();
        cell.Tick(10);

        Assert.Equal(ThingRefusal.None, cell.TryPlace(1, 0, 3, 10));
        Assert.Equal(ThingRefusal.Busy, cell.TryPlace(1, 0, 3, 11));
        Assert.Equal(6, cell.BackpackOf(1)!.MovingThingId);
    }

    // On the live server a client's request is handled before the turn's tick, so the cell's turn is one behind.
    [Fact]
    public void AMoveRequestedBeforeTheTurnsTickStillCountsItsFullSeconds()
    {
        var cell = Carrying();
        cell.Tick(9);

        Assert.Equal(ThingRefusal.None, cell.TryPlace(1, 5, 17, 10));
        Assert.Equal(30, cell.BackpackOf(1)!.MovingTurnsLeft);
        cell.Tick(10);
        Assert.Equal(30, cell.BackpackOf(1)!.MovingTurnsLeft);
        Assert.Empty(Run(cell, 11, 39));
        Assert.Equal(1, cell.BackpackOf(1)!.MovingTurnsLeft);
        Assert.Single(Run(cell, 40, 40));

        Assert.Equal(ThingRefusal.None, cell.TryPlace(1, 6, 3, 41));
        Assert.Equal(100, cell.BackpackOf(1)!.MovingTurnsLeft);
    }

    [Fact]
    public void EveryBadRequestIsARefusalWithABackpack()
    {
        var cell = Carrying((7, GearThings.TestTool));

        Assert.Equal(ThingRefusal.DoesNotGoThere, cell.TryPlace(1, 5, 18, 3));
        Assert.Equal(ThingRefusal.DoesNotGoThere, cell.TryPlace(1, 5, 255, 3));
        Assert.Equal(ThingRefusal.DoesNotGoThere, cell.TryPlace(1, 0, 255, 3));
        Assert.Equal(ThingRefusal.DoesNotGoThere, cell.TryPlace(1, 5, 15, 3));
        Assert.Equal(ThingRefusal.NotYours, cell.TryPlace(1, 9, 17, 3));
        Assert.Equal(ThingRefusal.NotYours, cell.TryPlace(1, -4, 17, 3));
        Assert.Equal(ThingRefusal.NothingGoesThere, cell.TryPlace(1, 0, 0, 3));
        Assert.Equal(ThingRefusal.NothingGoesThere, cell.TryPlace(1, 0, 15, 3));
        Assert.Null(cell.TryPlace(3, 5, 17, 3));
        Assert.Equal((byte)ThingRefusal.NotYours, cell.BackpackOf(1, ThingRefusal.NotYours)!.Refusal);

        var next = Place(cell, 5, GearPlace.Tool, 3);
        PickUp(cell, 1, 7, next);
        Assert.Equal(ThingRefusal.None, cell.TryPlace(1, 6, 3, next));
        Assert.Equal(ThingRefusal.Busy, cell.TryPlace(1, 7, 17, next));
        Assert.Equal(ThingRefusal.Busy, cell.TryPlace(1, 7, 0, next));
        Assert.Equal(ThingRefusal.Busy, cell.TryPlace(1, 6, 0, next));
        Assert.Equal(6, cell.BackpackOf(1)!.MovingThingId);

        var pending = cell.TryPutDown(1, 7, next);
        Assert.NotNull(pending.Booking);
        Assert.Equal(ThingRefusal.NotFree, cell.TryPlace(1, 7, 17, next));

        var onlyACrate = Laid((2, CrateRecipe.First));
        onlyACrate.Tick(1);
        PickUp(onlyACrate, 1, 2, 1);
        Assert.Equal(ThingRefusal.NothingGoesThere, onlyACrate.TryPlace(1, 0, 17, 2));
        Assert.Equal(ThingRefusal.DoesNotGoThere, onlyACrate.TryPlace(1, 2, 17, 2));
        Assert.Equal(ThingRefusal.None, onlyACrate.TryPlace(1, 2, 0, 2));
        Assert.Equal(0, onlyACrate.BackpackOf(1)!.MovingThingId);
    }

    [Fact]
    public void ASecondSuitIntoAWornChestPlateIsRefusedAsTaken()
    {
        var cell = Carrying((7, GearThings.TestSuit));
        var next = Place(cell, 6, GearPlace.ChestPlate, 3);
        cell.Tick(next);
        PickUp(cell, 1, 7, next);
        next++;
        cell.Tick(next);

        Assert.Equal(ThingRefusal.PlaceTaken, cell.TryPlace(1, 7, (byte)GearPlace.ChestPlate, next));
    }

    [Fact]
    public void ATakenPlaceThatIsNoHandNeverStartsASwap()
    {
        var cell = Carrying((7, GearThings.TestSuit));
        var next = Place(cell, 6, GearPlace.ChestPlate, 3);
        cell.Tick(next);
        PickUp(cell, 1, 7, next);
        next++;
        cell.Tick(next);

        Assert.Equal(ThingRefusal.PlaceTaken, cell.TryPlace(1, 7, (byte)GearPlace.ChestPlate, next));
        Assert.Equal(0, cell.BackpackOf(1)!.MovingThingId);
        Assert.Equal(GearPlace.None, cell.PlaceOf(1, 7));
        Assert.Equal(GearPlace.ChestPlate, cell.PlaceOf(1, 6));
        Run(cell, next + 1, next + 100);
        Assert.Equal(GearPlace.None, cell.PlaceOf(1, 7));
        Assert.Equal(GearPlace.ChestPlate, cell.PlaceOf(1, 6));
    }

    [Fact]
    public void AWornSuitLeavesTheBackpackButStillWeighs()
    {
        var worn = CarryingSixteen();
        var next = Place(worn, 6, GearPlace.ChestPlate, 3);

        Assert.Equal(2486 + 8342 + (14 * 96), worn.CarriedG(1));
        var pickUp = worn.TryPickUp(1, 2, next);
        Assert.Equal(ThingRefusal.None, pickUp.Refusal);
        Assert.NotNull(pickUp.Booking);

        var packed = CarryingSixteen();
        Assert.Equal(worn.CarriedG(1), packed.CarriedG(1));
        Assert.Equal(ThingRefusal.NoSlot, packed.TryPickUp(1, 2, 3).Refusal);
    }

    [Fact]
    public void PuttingBackIntoAFullBackpackIsRefused()
    {
        var full = CarryingSixteen();
        var next = Place(full, 6, GearPlace.ChestPlate, 3);
        PickUp(full, 1, 2, next);

        Assert.Equal(ThingRefusal.NoSlot, full.TryPlace(1, 6, 0, next));
        Assert.Equal(GearPlace.ChestPlate, full.PlaceOf(1, 6));
        Assert.Equal(0, full.BackpackOf(1)!.MovingThingId);

        var returning = CarryingSixteen();
        var after = Place(returning, 6, GearPlace.ChestPlate, 3);
        Assert.Equal(ThingRefusal.None, returning.TryPlace(1, 6, 0, after));
        Assert.Equal(ThingRefusal.NoSlot, returning.TryPickUp(1, 2, after).Refusal);
    }

    [Fact]
    public void AThingPutDownFromTheHandLeavesTheHand()
    {
        var cell = Carrying();
        var next = Place(cell, 5, GearPlace.Tool, 3);

        var booking = cell.TryPutDown(1, 5, next).Booking!;
        var sent = cell.Settle(booking.Key, BookOutcome.Booked, next);

        Assert.Equal(GearPlace.None, cell.PlaceOf(1, 5));
        var message = sent.Single(s => s.PlayerId == 1).Message;
        Assert.Equal([6], message.Carried.Select(t => t.Id));
        Assert.Equal(new byte[] { 0 }, message.Places);

        var moving = Carrying();
        moving.Tick(3);
        Assert.Equal(ThingRefusal.None, moving.TryPlace(1, 5, 17, 3));
        moving.Settle(moving.TryPutDown(1, 5, 4).Booking!.Key, BookOutcome.Booked, 4);

        Assert.Equal(0, moving.BackpackOf(1)!.MovingThingId);
        Assert.Empty(Run(moving, 4, 40));
        Assert.Equal(GearPlace.None, moving.PlaceOf(1, 5));
    }

    [Fact]
    public void AGiftFromTheHandLandsInTheOtherBackpack()
    {
        var cell = Carrying();
        var next = Place(cell, 5, GearPlace.Tool, 3);

        var sent = cell.Settle(cell.TryGive(1, 5, 2, next).Booking!.Key, BookOutcome.Booked, next);

        var two = sent.Single(s => s.PlayerId == 2).Message;
        Assert.Equal([5], two.Carried.Select(t => t.Id));
        Assert.Equal(new byte[] { 0 }, two.Places);
        Assert.Equal(GearPlace.None, cell.PlaceOf(1, 5));
        Assert.Equal(GearPlace.None, cell.PlaceOf(2, 5));
    }

    [Fact]
    public void ALedgerAnswerWithoutTheThingEmptiesItsPlace()
    {
        var cell = Carrying();
        var next = Place(cell, 5, GearPlace.Tool, 3);

        cell.TakeThings(new ThingsReply([new ThingOwner(LedgerAssets.Crate(5), LedgerAccount.Player(9), 0, 0)]), next);

        Assert.Equal([6], cell.CarriedBy(1));
        Assert.Equal(GearPlace.None, cell.PlaceOf(1, 5));
        Assert.Equal(new byte[] { 0 }, cell.BackpackOf(1)!.Places);
    }

    [Fact]
    public void PlacesGoWithAHandOver()
    {
        var cell = Carrying();
        Dressed(cell);

        var handOver = cell.Release(1)!;

        Assert.Equal(new byte[] { 17, 3 }, handOver.Places);
        Assert.True(handOver.IsValid());
        var taker = Taker();
        taker.Adopt(handOver);
        Assert.Equal(GearPlace.Tool, taker.PlaceOf(1, 5));
        Assert.Equal(GearPlace.ChestPlate, taker.PlaceOf(1, 6));
        Assert.Equal(new byte[] { 17, 3 }, taker.BackpackOf(1)!.Places);
    }

    [Fact]
    public void AMoveUnderWayIsDroppedAtAHandOver()
    {
        var cell = Carrying();
        cell.Tick(3);
        Assert.Equal(ThingRefusal.None, cell.TryPlace(1, 5, 17, 3));
        cell.Tick(20);

        var handOver = cell.Release(1)!;

        Assert.Equal(new byte[] { 0, 0 }, handOver.Places);
        var taker = Taker();
        taker.Adopt(handOver);
        Assert.Equal(0, taker.BackpackOf(1)!.MovingThingId);
        Assert.Equal(GearPlace.None, taker.PlaceOf(1, 5));
        Assert.Empty(Run(taker, 21, 40));
        Assert.Equal(GearPlace.None, taker.PlaceOf(1, 5));
    }

    [Fact]
    public void AHandOverWithAPlaceThatDoesNotFitPutsTheThingInTheBackpack()
    {
        var taker = Taker((2, CrateRecipe.First));

        taker.Adopt(new HandOver(1, new State(0, 0, 0), 5, Carried: [2, 5], Places: [17, 3]));

        Assert.Equal(GearPlace.None, taker.PlaceOf(1, 2));
        Assert.Equal(GearPlace.None, taker.PlaceOf(1, 5));
        Assert.Equal(new byte[] { 0, 0 }, taker.BackpackOf(1)!.Places);
    }

    [Fact]
    public void PlacesComeBackFromASave()
    {
        var cell = Carrying();
        var next = Dressed(cell);

        var save = cell.SaveOf(1)!;

        Assert.Equal(new byte[] { 17, 3 }, save.Places);
        var fresh = new Cell
        {
            GroundThings = [(5, 100, 0, GearThings.TestTool), (6, 100, 0, GearThings.TestSuit)],
        };
        fresh.Tick(next);
        fresh.Expect(1);
        Assert.Equal(1, fresh.TakeSave([new SavedPlayer(save, 0, 0, 0, next)]));
        Assert.Equal(UpdateResult.TakenUp, fresh.Update(1, new PlayerState(5, new State(0, 0, 0))));
        Assert.Equal(GearPlace.Tool, fresh.PlaceOf(1, 5));
        Assert.Equal(GearPlace.ChestPlate, fresh.PlaceOf(1, 6));
        Assert.Equal(0, fresh.BackpackOf(1)!.MovingThingId);
    }

    [Fact]
    public void ALampWithAToolBeforeTheCellDrawsFromTheCell()
    {
        var cell = new Cell
        {
            GroundThings = [(5, 100, 0, GearThings.TestTool), (18, 100, 0, CellThings.Pack)],
            Charges = [(18, 1000)],
        };
        cell.Join(1, new State(0, 0, 0), "abc");
        cell.TakeThings(new ThingsReply([]), 0);
        cell.Tick(1);
        PickUp(cell, 1, 5, 1);
        PickUp(cell, 1, 18, 1);
        cell.Tick(2);
        cell.Update(1, new PlayerState(2, new State(0, 0, 0), true));

        Assert.Equal(18, cell.LampOf(1));
        var handOver = cell.Release(1)!;
        Assert.Equal([5, 18], handOver.Carried);
        Assert.Equal(0, handOver.ChargesWh[0]);
        Assert.Equal(1000, handOver.ChargesWh[1]);
    }
}
