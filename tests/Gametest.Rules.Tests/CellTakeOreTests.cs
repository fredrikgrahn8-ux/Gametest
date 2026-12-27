using Gametest.Logic;
using Gametest.Logic.Ledger;
using Gametest.Logic.Things;
using Gametest.Logic.Work;
using Gametest.Rules.Ledger;
using Gametest.Rules.Protocol;

namespace Gametest.Rules.Tests;

// The ore taken at the lift's finish (Cell.TakesOre), side by side and with two hands: the hands that lift the vessel
// aboard take what the silo holds, split by Silo.Split in ascending id, each as much of its share as fits in its backpack. Member 1 stands at (AtX, 0), member 2 at
// (AtX, -500), member 3 two metres east of the silo's centre, all within reach; fast, both holding, the casing, the lock
// and the vessel are done by turn 700, the vessel fast so 900 ore are left; both hold from 701, so the lift ends at 900.
// With the vessel freed safely all 1000 are left, at turn 1300, and the lift ends at 1500.
public class CellTakeOreTests
{
    private const int AtX = Silo.XCm;

    // What a member sends in one turn: whether it holds F, where it stands, and the way it wants.
    private readonly record struct Input(bool Working, int X, int Z, WorkWay Way);

    private static readonly (int X, int Z)[] Places = [(AtX, 0), (AtX, -500), (AtX + 200, Silo.ZCm)];

    private static Input Holds(int playerId, WorkWay way = WorkWay.Fast) => new(true, Places[playerId - 1].X, Places[playerId - 1].Z, way);

    private static Input LetGo(int playerId) => new(false, Places[playerId - 1].X, Places[playerId - 1].Z, WorkWay.Fast);

    // A silo cell side by side, with two hands and the take unless said, and members 1 to count at their places (in
    // reverse when said).
    private static Cell Cell(int count = 2, bool twoHands = true, bool takesOre = true, bool reversed = false)
    {
        var cell = new Cell { Silo = true, SideBySide = true, TwoHands = twoHands, TakesOre = takesOre };
        var ids = Enumerable.Range(1, count);
        foreach (var id in reversed ? ids.Reverse() : ids)
        {
            cell.Join(id, new State(Places[id - 1].X, Places[id - 1].Z, 0), "abc");
        }

        return cell;
    }

    // Turns from one to another, both included: each member's state, the work, the tick and the moves that end; every
    // take is listed with its turn.
    private static List<(uint Turn, (int PlayerId, int Ore, bool OneAnchor) Take)> Steps(Cell cell, uint from, uint to, params Input[] inputs)
    {
        List<(uint, (int, int, bool))> taken = [];
        for (var turn = from; turn <= to; turn++)
        {
            for (var i = 0; i < inputs.Length; i++)
            {
                var input = inputs[i];
                cell.Update(i + 1, PlayerState.Of(turn, new State(input.X, input.Z, 0), false, input.Working, (byte)input.Way));
            }

            cell.Work(turn);
            taken.AddRange(cell.Taken.Select(t => (turn, t)));
            cell.Tick(turn);
            cell.FinishMoves(turn);
        }

        return taken;
    }

    // Puts things in members' backpacks, as the ledger has them: each a new thing, numbered from 41 in the order given.
    internal static void Give(Cell cell, params (int PlayerId, CrateRecipe Recipe)[] things)
    {
        cell.GroundThings = [.. cell.GroundThings, .. things.Select((t, i) => (41 + i, AtX, 0, t.Recipe))];
        cell.TakeThings(new ThingsReply([.. things.Select((t, i) => new ThingOwner(LedgerAssets.Crate(41 + i), LedgerAccount.Player(t.PlayerId), 0, 0))]), cell.Turn);
    }

    // Both hold until the casing, the lock and the vessel are done, the others let go: 900 ore left, or 1000 when the vessel is freed safely.
    private static Cell LiftNext(
        int count = 2, bool twoHands = true, bool takesOre = true, bool reversed = false, WorkWay vessel = WorkWay.Fast, Action<Cell>? before = null)
    {
        var cell = Cell(count, twoHands, takesOre, reversed);
        before?.Invoke(cell);
        Input[] others = [.. Enumerable.Range(3, count - 2).Select(LetGo)];
        Assert.Empty(Steps(cell, 1, 400, [Holds(1), Holds(2), .. others]));
        Assert.Empty(Steps(cell, 401, LiftFrom(vessel) - 1, [Holds(1), Holds(2, vessel), .. others]));
        Assert.Equal((byte)0b0111, cell.JobOf(1)!.DoneSteps);
        Assert.Equal(vessel == WorkWay.Fast ? 900 : 1000, cell.SiloOre);
        return cell;
    }

    // The first turn of the lift, by the way the vessel is freed.
    private static uint LiftFrom(WorkWay vessel) => vessel == WorkWay.Fast ? 701u : 1301u;

    // The lift next, then both hold it to its end in the way given, the others letting go.
    private static (Cell Cell, List<(uint Turn, (int PlayerId, int Ore, bool OneAnchor) Take)> Taken) Lifted(
        int count = 2, bool takesOre = true, bool reversed = false, WorkWay way = WorkWay.Fast, uint to = 900, WorkWay vessel = WorkWay.Fast,
        (int PlayerId, CrateRecipe Recipe)[]? carries = null, Action<Cell>? before = null)
    {
        var cell = LiftNext(count, takesOre: takesOre, reversed: reversed, vessel: vessel, before: c =>
        {
            Give(c, carries ?? []);
            before?.Invoke(c);
        });
        var others = Enumerable.Range(3, count - 2).Select(LetGo);
        var taken = Steps(cell, LiftFrom(vessel), vessel == WorkWay.Fast ? to : to + 600, [Holds(1, way), Holds(2, way), .. others]);
        Assert.Equal(4, cell.JobOf(1)!.StepsDone);
        return (cell, taken);
    }

    [Fact]
    public void TheTwoHandsTakeTheOreAtTheLift()
    {
        var (cell, taken) = Lifted();

        Assert.Equal([(900u, (1, 450, true)), (900u, (2, 450, true))], taken);
        Assert.Equal([(1, 450, true), (2, 450, true)], cell.Taken);
        Assert.Equal(0, cell.SiloOre);
        Assert.Equal(450, cell.OreCarried(1));
        Assert.Equal(450, cell.OreCarried(2));
        var one = cell.JobOf(1)!;
        Assert.Equal(450, one.Carried);
        Assert.True(one.OneAnchor);
        Assert.Equal(0, one.Ore);

        var bookings = cell.OreTakes(900);
        Assert.Equal([ThingBookings.TakeOre(1, 450), ThingBookings.TakeOre(2, 450)], bookings);
        Assert.Equal(["take-ore-1000000-1", "take-ore-1000000-2"], bookings.Select(b => b.Key));
    }

    [Fact]
    public void WithBothToolsInTheBagOneTakes475AndTheRestLiesInTheSilo()
    {
        var (cell, taken) = Lifted(vessel: WorkWay.Safe, carries: [(1, GearThings.TestTool), (1, GearThings.CuttingTorch)]);

        Assert.Equal([(1500u, (1, 475, true)), (1500u, (2, 500, true))], taken);
        Assert.Equal((25, 25), (cell.SiloOre, cell.JobOf(2)!.Ore));
        Assert.Equal((475, 500), (cell.OreOf(1), cell.OreOf(2)));
        Assert.Equal((475, 500), (cell.OreCarried(1), cell.OreCarried(2)));
        Assert.Equal([ThingBookings.TakeOre(1, 475), ThingBookings.TakeOre(2, 500)], cell.OreTakes(1500));
    }

    [Fact]
    public void AToolInTheHandIsNotInTheBagAndAllOfTheShareFits()
    {
        var (cell, taken) = Lifted(
            vessel: WorkWay.Safe,
            carries: [(1, GearThings.TestTool), (1, GearThings.CuttingTorch)],
            before: c => Assert.Equal(ThingRefusal.None, c.TryPlace(1, 42, (byte)GearPlace.Tool, 0)));

        Assert.Equal(GearPlace.Tool, cell.PlaceOf(1, 42));
        Assert.Equal([(1500u, (1, 500, true)), (1500u, (2, 500, true))], taken);
        Assert.Equal(0, cell.SiloOre);
    }

    // The heavy crate, 27.5 kg, leaves room for 63 of 450.
    [Fact]
    public void WhatOneCannotTakeIsNotGivenToTheOther()
    {
        var (cell, taken) = Lifted(carries: [(1, CrateRecipe.Heavy)]);

        Assert.Equal([(900u, (1, 63, true)), (900u, (2, 450, true))], taken);
        Assert.Equal(387, cell.SiloOre);
        Assert.Equal([ThingBookings.TakeOre(1, 63), ThingBookings.TakeOre(2, 450)], cell.OreTakes(900));
    }

    [Fact]
    public void WhoHasNoRoomAtAllIsNotToldThatItTook()
    {
        var (cell, taken) = Lifted(before: c => c.TakeThings(new ThingsReply([], [new HoldingNow(LedgerAccount.Player(1), LedgerAssets.Ore, 750)]), 1));

        Assert.Equal([(900u, (2, 450, true))], taken);
        Assert.Equal([(2, 450, true)], cell.Taken);
        Assert.Equal((750, 0, 450), (cell.OreOf(1), cell.OreCarried(1), cell.SiloOre));
        Assert.False(cell.JobOf(1)!.OneAnchor);
        Assert.Equal([2], cell.SiloSave()!.Holders);
        Assert.Equal([ThingBookings.TakeOre(2, 450)], cell.OreTakes(900));
    }

    [Fact]
    public void AThingOnItsWayIntoTheBagHasItsRoomAlready()
    {
        var (cell, taken) = Lifted(before: c =>
        {
            c.GroundThings = [(7, AtX, 0, CrateRecipe.Heavy)];
            c.TakeThings(new ThingsReply([]), 0);
            Assert.NotNull(c.TryPickUp(1, 7, 0).Booking);
        });

        Assert.Empty(cell.CarriedBy(1));
        Assert.Equal([(900u, (1, 63, true)), (900u, (2, 450, true))], taken);
        Assert.Equal(387, cell.SiloOre);
    }

    [Fact]
    public void AThirdMemberHoldingTheLiftTooTakesNoShare()
    {
        var cell = LiftNext(count: 3);
        var taken = Steps(cell, 701, 900, Holds(1), Holds(2), Holds(3));

        Assert.Equal(4, cell.JobOf(1)!.StepsDone);
        Assert.Equal([(900u, (1, 450, true)), (900u, (2, 450, true))], taken);
        Assert.Equal(0, cell.OreCarried(3));
    }

    [Fact]
    public void TheOreIsTakenOnce()
    {
        var (cell, _) = Lifted();

        Assert.Empty(cell.Work(900));
        Assert.Empty(cell.Taken);
        Assert.Equal(0, cell.SiloOre);
        Assert.Empty(cell.OreTakes(899));
        Assert.Equal(2, cell.OreTakes(900).Count);
        Assert.Empty(cell.OreTakes(900));

        Assert.Empty(Steps(cell, 901, 1000, Holds(1), Holds(2)));
        Assert.Equal(0, cell.SiloOre);
        Assert.Equal(450, cell.OreCarried(1));
        Assert.Empty(cell.OreTakes(1000));
    }

    [Fact]
    public void ASafeLiftIsOnTwoAnchorPoints()
    {
        // The safe lift is 60 s: 600 turns from 701.
        var (cell, taken) = Lifted(way: WorkWay.Safe, to: 1300);

        Assert.Equal([(1300u, (1, 450, false)), (1300u, (2, 450, false))], taken);
        Assert.False(cell.JobOf(1)!.OneAnchor);
        Assert.Equal(450, cell.JobOf(1)!.Carried);
    }

    [Fact]
    public void TheLowerIdComesFirst()
    {
        var (cell, _) = Lifted(reversed: true);

        Assert.Equal([(1, 450, true), (2, 450, true)], cell.Taken);
        Assert.Equal(["take-ore-1000000-1", "take-ore-1000000-2"], cell.OreTakes(900).Select(b => b.Key));
    }

    // The whole silo is its share, and an empty backpack holds 750 of the 900.
    [Fact]
    public void ALoneLifterTakesWhatItsBackpackHolds()
    {
        var cell = LiftNext(twoHands: false);
        var taken = Steps(cell, 701, 900, Holds(1), LetGo(2));

        Assert.Equal([(900u, (1, 750, true))], taken);
        Assert.Equal(150, cell.SiloOre);
        Assert.Equal(750, cell.OreCarried(1));
        Assert.Equal(0, cell.OreCarried(2));
        Assert.Equal(0, cell.JobOf(2)!.Carried);
        Assert.Equal([ThingBookings.TakeOre(1, 750)], cell.OreTakes(900));
    }

    [Fact]
    public void AWatcherHoldsNone()
    {
        var (cell, _) = Lifted(count: 3);

        var watcher = cell.JobOf(3)!;
        Assert.Equal(0, watcher.Carried);
        Assert.False(watcher.OneAnchor);
        Assert.Equal(0, cell.OreCarried(3));
        Assert.Equal(0, cell.OreCarried(9));
        Assert.Equal(2, cell.Taken.Count);
    }

    [Fact]
    public void SettlingATakeCountsIt()
    {
        var (cell, _) = Lifted();
        var bookings = cell.OreTakes(900);

        Assert.Equal(450, cell.SettleTake(bookings[0].Key, BookOutcome.Booked));
        Assert.Equal(450, cell.OreTakenBooked);
        Assert.Null(cell.SettleTake(bookings[0].Key, BookOutcome.Booked));

        Assert.Equal(450, cell.SettleTake(bookings[1].Key, BookOutcome.Lacking));
        Assert.Equal(1, cell.OreTakesRefused);
        Assert.Equal(450, cell.OreTakenBooked);

        Assert.Null(cell.SettleTake("take-ore-1000000-9", BookOutcome.Booked));
        Assert.Null(cell.SettleTake(null!, BookOutcome.Booked));
        Assert.Equal(0, cell.SiloOre);
        Assert.Equal(450, cell.OreCarried(2));
    }

    [Fact]
    public void ADuplicateIsTheSameTakeBookedBefore()
    {
        var (cell, _) = Lifted();
        var bookings = cell.OreTakes(900);

        Assert.Equal(450, cell.SettleTake(bookings[1].Key, BookOutcome.Duplicate));
        Assert.Equal(450, cell.OreTakenBooked);
        Assert.Equal(0, cell.OreTakesRefused);
        Assert.Null(cell.SettleOre(bookings[0].Key, BookOutcome.Booked));
    }

    [Fact]
    public void WithoutTakesOreTheCellIsBatch35s()
    {
        var (cell, taken) = Lifted(takesOre: false);

        Assert.Empty(taken);
        Assert.Empty(cell.Taken);
        Assert.Equal(900, cell.SiloOre);
        Assert.Null(cell.JobOf(1)!.Carried);
        Assert.False(cell.JobOf(1)!.OneAnchor);
        Assert.Equal(0, cell.OreCarried(1));
        Assert.Empty(cell.OreTakes(900));
    }

    [Fact]
    public void TwoCellsTakeAlike()
    {
        var runs = new[] { Lifted(count: 3), Lifted(count: 3, reversed: true) };
        var (first, firstTaken) = runs[0];
        var (second, secondTaken) = runs[1];

        Assert.Equal(firstTaken, secondTaken);
        Assert.Equal(first.Taken, second.Taken);
        foreach (var id in new[] { 1, 2, 3 })
        {
            Assert.Equal(first.JobOf(id), second.JobOf(id));
        }

        Assert.Equal(first.OreTakes(900), second.OreTakes(900));
    }
}
