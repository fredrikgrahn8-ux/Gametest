using Gametest.Logic;
using Gametest.Logic.Ledger;
using Gametest.Logic.Things;
using Gametest.Logic.Work;
using Gametest.Rules.Protocol;
using Gametest.Rules.Tests.Outposts;

namespace Gametest.Rules.Tests;

// The ore after the lift's finish (Cell.TakesOre), side by side and with two hands: the lift gives nobody anything, the silo stands
// open with all it holds, and whoever stands at it takes what it asks for and has room for (Cell.TryFetchOre). Member 1 stands at (AtX, 0), member 2 at
// (AtX, -500), member 3 two metres east of the silo's centre, all within reach; fast, both holding, the casing, the lock
// and the vessel are done by turn 700, the vessel fast so 900 ore are left; both hold from 701, so the lift ends at 900.
// With the vessel freed safely all 1000 are left, at turn 1300, and the lift ends at 1500.
public class CellTakeOreTests
{
    private const int AtX = Silo.XCm;

    // What a member sends in one turn: whether it holds F, where it stands, and the way it wants.
    private readonly record struct Input(bool Working, int X, int Z, WorkWay Way);

    private static readonly int[] Both = [1, 2];
    private static readonly int[] AllThree = [1, 2, 3];

    private static readonly (int X, int Z)[] Places = [(AtX, 0), (AtX, -500), (AtX + 200, Silo.ZCm)];

    private static Input Holds(int playerId, WorkWay way = WorkWay.Fast) => new(true, Places[playerId - 1].X, Places[playerId - 1].Z, way);

    private static Input LetGo(int playerId) => new(false, Places[playerId - 1].X, Places[playerId - 1].Z, WorkWay.Fast);

    // A silo cell side by side, with two hands and its ore to be taken unless said, and members 1 to count at their places (in
    // reverse when said).
    private static Cell Cell(int count = 2, bool twoHands = true, bool takesOre = true, bool reversed = false, bool repairs = false)
    {
        var cell = new Cell { Silo = true, SideBySide = true, TwoHands = twoHands, TakesOre = takesOre, Repairs = repairs };
        var ids = Enumerable.Range(1, count);
        foreach (var id in reversed ? ids.Reverse() : ids)
        {
            cell.Join(id, new State(Places[id - 1].X, Places[id - 1].Z, 0), "abc");
        }

        return cell;
    }

    // Turns from one to another, both included: each member's state, the work, what it lost, booked at once, the tick and the moves
    // that end. Nobody has more ore after the work of a turn than before it.
    private static void Steps(Cell cell, uint from, uint to, params Input[] inputs)
    {
        for (var turn = from; turn <= to; turn++)
        {
            for (var i = 0; i < inputs.Length; i++)
            {
                var input = inputs[i];
                cell.Update(i + 1, PlayerState.Of(turn, new State(input.X, input.Z, 0), false, input.Working, (byte)input.Way));
            }

            int[] before = [.. Enumerable.Range(1, inputs.Length).Select(cell.OreOf)];
            cell.Work(turn);
            Assert.Equal(before, Enumerable.Range(1, inputs.Length).Select(cell.OreOf));
            foreach (var loss in cell.OreLosses(turn))
            {
                Assert.NotNull(cell.SettleOre(loss.Key, BookOutcome.Booked));
            }

            cell.Tick(turn);
            cell.FinishMoves(turn);
        }
    }

    // Puts things in members' backpacks, as the ledger has them: each a new thing, numbered from 41 in the order given.
    internal static void Give(Cell cell, params (int PlayerId, CrateRecipe Recipe)[] things)
    {
        cell.GroundThings = [.. cell.GroundThings, .. things.Select((t, i) => (41 + i, AtX, 0, t.Recipe))];
        cell.TakeThings(new ThingsReply([.. things.Select((t, i) => new ThingOwner(LedgerAssets.Crate(41 + i), LedgerAccount.Player(t.PlayerId), 0, 0))]), cell.Turn);
    }

    // Both hold until the casing, the lock and the vessel are done, the others let go: 900 ore left, or 1000 when the vessel is freed safely.
    private static Cell LiftNext(
        int count = 2, bool twoHands = true, bool takesOre = true, bool reversed = false, WorkWay vessel = WorkWay.Fast, bool repairs = false, Action<Cell>? before = null)
    {
        var cell = Cell(count, twoHands, takesOre, reversed, repairs);
        before?.Invoke(cell);
        Input[] others = [.. Enumerable.Range(3, count - 2).Select(LetGo)];
        Steps(cell, 1, 400, [Holds(1), Holds(2), .. others]);
        Steps(cell, 401, LiftFrom(vessel) - 1, [Holds(1), Holds(2, vessel), .. others]);
        Assert.Equal((byte)0b0111, cell.JobOf(1)!.DoneSteps);
        Assert.Equal(vessel == WorkWay.Fast ? 900 : 1000, cell.SiloOre);
        return cell;
    }

    // The first turn of the lift, by the way the vessel is freed.
    private static uint LiftFrom(WorkWay vessel) => vessel == WorkWay.Fast ? 701u : 1301u;

    // The lift next, then both hold it to its end in the way given, the others letting go: not a turn sooner, and all the ore lies there.
    private static Cell Lifted(
        int count = 2, bool takesOre = true, bool reversed = false, WorkWay way = WorkWay.Fast, uint to = 900, WorkWay vessel = WorkWay.Fast,
        bool repairs = false, (int PlayerId, CrateRecipe Recipe)[]? carries = null, Action<Cell>? before = null)
    {
        var cell = LiftNext(count, takesOre: takesOre, reversed: reversed, vessel: vessel, repairs: repairs, before: c =>
        {
            Give(c, carries ?? []);
            before?.Invoke(c);
        });
        Input[] inputs = [Holds(1, way), Holds(2, way), .. Enumerable.Range(3, count - 2).Select(LetGo)];
        var ends = vessel == WorkWay.Fast ? to : to + 600;
        Steps(cell, LiftFrom(vessel), ends - 1, inputs);
        Assert.Equal(3, cell.JobOf(1)!.StepsDone);
        Steps(cell, ends, ends, inputs);
        Assert.Equal(4, cell.SiloSave()!.Done.Length);
        Assert.Equal(vessel == WorkWay.Fast ? 900 : 1000, cell.SiloOre);
        return cell;
    }

    // One asks for ore and has it, by the ledger's yes; how much that was.
    private static int Takes(Cell cell, int player, int asked = 0)
    {
        var (booking, told) = cell.TryFetchOre(player, OutpostWorld.By(), cell.Turn, asked);
        Assert.Null(told);
        Assert.Equal((LedgerAccount.Thing(Silo.ThingId), LedgerAccount.Player(player), LedgerAssets.Ore), (booking!.From, booking.To, booking.Asset));
        Assert.True(cell.SettleFetch(booking.Key, BookOutcome.Booked, cell.Turn));
        return (int)booking.Amount;
    }

    private static EmptiedWhat Told(Cell cell, int player) => (EmptiedWhat)cell.TryFetchOre(player, OutpostWorld.By(), cell.Turn).Told!.What;

    [Fact]
    public void TheLiftGivesNobodyAnythingAndTheSiloStandsOpen()
    {
        var cell = Cell(3);
        Steps(cell, 1, 900, Holds(1), Holds(2), LetGo(3));

        Assert.All(AllThree, id => Assert.Equal((0, 0, 900), (cell.OreOf(id), cell.JobOf(id)!.Carried, cell.JobOf(id)!.Ore)));
        Assert.Equal(4, cell.JobOf(1)!.StepsDone);

        // Who did nothing takes like the others, and as often as it likes.
        var (booking, _) = cell.TryFetchOre(3, OutpostWorld.By(), 901);
        Assert.Equal((750L, "player:3"), (booking!.Amount, booking.To));
    }

    // The two who lifted may each take half, as before; they do it themselves.
    [Fact]
    public void TheTwoHandsTakeTheOreAfterTheLift()
    {
        var cell = Lifted();

        Assert.Equal((450, 450), (Takes(cell, 1, 450), Takes(cell, 2, 450)));

        Assert.Equal((450, 450, 0), (cell.OreOf(1), cell.OreOf(2), cell.SiloOre));
        Assert.Equal((450, 0), (cell.JobOf(1)!.Carried, cell.JobOf(1)!.Ore));
        Assert.Equal(EmptiedWhat.NotHere, Told(cell, 1));
    }

    [Fact]
    public void WithBothToolsInTheBagOneTakes475AndTheRestLiesInTheSilo()
    {
        var cell = Lifted(vessel: WorkWay.Safe, carries: [(1, GearThings.TestTool), (1, GearThings.CuttingTorch)]);

        Assert.Equal(475, Takes(cell, 1));
        Assert.Equal((525, 525), (cell.SiloOre, cell.JobOf(2)!.Ore));
        Assert.Equal(500, Takes(cell, 2, 500));

        Assert.Equal((25, 25), (cell.SiloOre, cell.JobOf(2)!.Ore));
        Assert.Equal((475, 500), (cell.OreOf(1), cell.OreOf(2)));
    }

    // The tool in the bag is 5.0 kg, and the torch in the hand, 6.0, takes no room in it.
    [Fact]
    public void AToolInTheHandIsNotInTheBagAndTakesNoRoom()
    {
        var cell = Lifted(
            vessel: WorkWay.Safe,
            carries: [(1, GearThings.TestTool), (1, GearThings.CuttingTorch)],
            before: c => Assert.Equal(ThingRefusal.None, c.TryPlace(1, 42, (byte)GearPlace.Tool, 0)));

        Assert.Equal(GearPlace.Tool, cell.PlaceOf(1, 42));
        Assert.Equal(624, Takes(cell, 1));
        Assert.Equal(376, cell.SiloOre);
    }

    // The heavy crate, 27.5 kg, leaves room for 63. What it leaves is for whoever comes.
    [Fact]
    public void WhatOneHasNoRoomForStaysForTheOther()
    {
        var cell = Lifted(carries: [(1, CrateRecipe.Heavy)]);

        Assert.Equal(63, Takes(cell, 1));
        Assert.Equal(837, cell.SiloOre);
        Assert.Equal(750, Takes(cell, 2));
        Assert.Equal(87, cell.SiloOre);
    }

    [Fact]
    public void WhoHasNoRoomAtAllIsToldSoAndTheOreStays()
    {
        var cell = Lifted(before: c => c.TakeThings(new ThingsReply([], [new HoldingNow(LedgerAccount.Player(1), LedgerAssets.Ore, 750)]), 1));

        Assert.Equal(new Emptied((byte)EmptiedWhat.NoRoom, OreLeft: 900, Stays: (byte)EmptiedStays.Room), cell.TryFetchOre(1, OutpostWorld.By(), cell.Turn).Told);

        Assert.Equal((750, 900), (cell.OreOf(1), cell.SiloOre));
        Assert.Empty(cell.SiloSave()!.Holders);
        Assert.Equal(750, Takes(cell, 2));
    }

    // One thing at a time: no ore is booked against a room that is about to be filled.
    [Fact]
    public void WhoHasAThingOnItsWayIntoTheBagWaitsAndThenHasTheRoomThatIsLeft()
    {
        BookRequest? crate = null;
        var cell = Lifted(before: c =>
        {
            c.GroundThings = [(7, AtX, 0, CrateRecipe.Heavy)];
            c.TakeThings(new ThingsReply([]), 0);
            crate = c.TryPickUp(1, 7, 0).Booking;
            Assert.NotNull(crate);
        });

        Assert.Empty(cell.CarriedBy(1));
        Assert.Equal(EmptiedWhat.OneAtATime, Told(cell, 1));
        cell.Settle(crate!.Key, BookOutcome.Booked, cell.Turn);

        Assert.Equal(63, Takes(cell, 1));
        Assert.Equal(837, cell.SiloOre);
    }

    [Fact]
    public void AThirdMemberHoldingTheLiftTooGetsNothingByItEither()
    {
        var cell = LiftNext(count: 3);
        Steps(cell, 701, 900, Holds(1), Holds(2), Holds(3));

        Assert.Equal(4, cell.JobOf(1)!.StepsDone);
        Assert.All(AllThree, id => Assert.Equal(0, cell.OreOf(id)));
        Assert.Equal(900, cell.SiloOre);
    }

    [Fact]
    public void WhatWasTakenIsTakenOnceAndTheRestLiesThere()
    {
        var cell = Lifted();

        Assert.Empty(cell.Work(900));
        Assert.Equal(900, cell.SiloOre);
        Assert.Empty(cell.OreLosses(900));
        Steps(cell, 901, 1000, Holds(1), Holds(2));
        Assert.Equal((0, 0, 900), (cell.OreOf(1), cell.OreOf(2), cell.SiloOre));

        Assert.Equal(750, Takes(cell, 1));
        Steps(cell, 1001, 1100, Holds(1), Holds(2));
        Assert.Equal((750, 0, 150), (cell.OreOf(1), cell.OreOf(2), cell.SiloOre));
        Assert.Equal(EmptiedWhat.NoRoom, Told(cell, 1));
        Assert.Equal(150, Takes(cell, 2));
        Assert.Equal((750, 150, 0), (cell.OreOf(1), cell.OreOf(2), cell.SiloOre));
    }

    // The safe lift is 60 s: 600 turns from 701.
    [Theory]
    [InlineData(WorkWay.Fast, 900)]
    [InlineData(WorkWay.Safe, 1300)]
    public void WhicheverWayItIsLiftedNobodyHoldsAny(WorkWay way, uint to)
    {
        var cell = Lifted(way: way, to: to);

        Assert.All(Both, id => Assert.Equal((0, false), (cell.JobOf(id)!.Carried, cell.JobOf(id)!.OneAnchor)));
        Assert.Equal((900, 0), (cell.SiloOre, cell.SiloSave()!.OneAnchor.Length));
    }

    // Neither the lower id nor who joined first: whoever presses first.
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void WhoPressesFirstTakesFirst(bool reversed)
    {
        var cell = Lifted(reversed: reversed);

        var (first, _) = cell.TryFetchOre(2, OutpostWorld.By(), 900);
        Assert.Equal(EmptiedWhat.OneAtATime, Told(cell, 1));
        Assert.True(cell.SettleFetch(first!.Key, BookOutcome.Booked, 900));

        Assert.Equal((750, 150), ((int)first.Amount, Takes(cell, 1)));
        Assert.Equal((150, 750, 0), (cell.OreOf(1), cell.OreOf(2), cell.SiloOre));
    }

    // Where a lone hand is enough for the lift: an empty backpack holds 750 of the 900.
    [Fact]
    public void ALoneLifterTakesWhatItsBackpackHolds()
    {
        var cell = LiftNext(twoHands: false);
        Steps(cell, 701, 900, Holds(1), LetGo(2));
        Assert.Equal((4, 0, 900), (cell.JobOf(1)!.StepsDone, cell.OreOf(1), cell.SiloOre));

        Assert.Equal(750, Takes(cell, 1));

        Assert.Equal((750, 0, 150), (cell.OreOf(1), cell.OreOf(2), cell.SiloOre));
        Assert.Equal(0, cell.JobOf(2)!.Carried);
    }

    [Fact]
    public void AWatcherHoldsNoneAndWhoIsNotHereGetsNoAnswer()
    {
        var cell = Lifted(count: 3);

        var watcher = cell.JobOf(3)!;
        Assert.Equal(0, watcher.Carried);
        Assert.False(watcher.OneAnchor);
        Assert.Equal((0, 0), (cell.OreOf(3), cell.OreOf(9)));
        Assert.Equal(default, cell.TryFetchOre(9, OutpostWorld.By(), 900));
        Assert.Equal(900, cell.SiloOre);
    }

    [Fact]
    public void WhatTheLedgerSaysYesToIsInTheBagOnceAndNothingElseIs()
    {
        var cell = Lifted();
        var (one, _) = cell.TryFetchOre(1, OutpostWorld.By(), 900, 450);
        Assert.Equal((0, 900), (cell.OreOf(1), cell.SiloOre));

        Assert.True(cell.SettleFetch(one!.Key, BookOutcome.Booked, 900));
        Assert.False(cell.SettleFetch(one.Key, BookOutcome.Booked, 900));
        Assert.Equal((450, 450), (cell.OreOf(1), cell.SiloOre));

        var (two, _) = cell.TryFetchOre(2, OutpostWorld.By(), 900);
        Assert.True(cell.SettleFetch(two!.Key, BookOutcome.Lacking, 900));
        Assert.False(cell.SettleFetch("take-ore-1000000-9", BookOutcome.Booked, 900));
        Assert.Throws<ArgumentNullException>(() => cell.SettleFetch(null!, BookOutcome.Booked, 900));
        Assert.Equal((450, 0, 450), (cell.OreOf(1), cell.OreOf(2), cell.SiloOre));
    }

    // Sent again since its answer was lost, it is the same ore; a loss it never is.
    [Fact]
    public void ADuplicateOfOneSentAgainIsTheSameOre()
    {
        var cell = Lifted();
        var (booking, _) = cell.TryFetchOre(2, OutpostWorld.By(), 900, 450);

        Assert.Null(cell.SettleOre(booking!.Key, BookOutcome.Booked));
        Assert.True(cell.SettleFetch(booking.Key, BookOutcome.Duplicate, 900, resent: true));

        Assert.Equal((0, 450, 450), (cell.OreOf(1), cell.OreOf(2), cell.SiloOre));
    }

    [Fact]
    public void WithoutTakesOreTheCellIsBatch35s()
    {
        var cell = Lifted(takesOre: false);

        Assert.Equal(900, cell.SiloOre);
        Assert.Null(cell.JobOf(1)!.Carried);
        Assert.False(cell.JobOf(1)!.OneAnchor);
        Assert.Equal(0, cell.OreOf(1));
        Assert.Equal(default, cell.TryFetchOre(1, OutpostWorld.By(), 900));
    }

    [Fact]
    public void WhereTheLockIsBrokenTheRepairBeginsWithTheLiftAndTheOreLiesThere()
    {
        var cell = Lifted(repairs: true);

        Assert.True(cell.SiloLock.Broken);
        Assert.All(Both, id => Assert.Equal(((byte)JobKind.Repair, 0, 0), (cell.JobOf(id)!.Job, (int)cell.JobOf(id)!.StepsDone, cell.JobOf(id)!.Carried)));
        Assert.Equal(900, cell.SiloOre);
        Assert.Equal(750, Takes(cell, 2));
        Assert.Equal((0, 750, 150), (cell.OreOf(1), cell.OreOf(2), cell.SiloOre));
    }

    [Fact]
    public void TwoCellsTakeAlike()
    {
        var (first, second) = (Lifted(count: 3), Lifted(count: 3, reversed: true));
        AreAlike();

        foreach (var (player, asked) in new[] { (2, 100), (3, 500), (1, 0) })
        {
            Assert.Equal(Takes(first, player, asked), Takes(second, player, asked));
            AreAlike();
        }

        Assert.Equal((300, 100, 500, 0), (first.OreOf(1), first.OreOf(2), first.OreOf(3), first.SiloOre));

        void AreAlike()
        {
            Assert.All(AllThree, id => Assert.Equal((first.JobOf(id), first.OreOf(id)), (second.JobOf(id), second.OreOf(id))));
            Assert.Equal(Codec.EncodeInternal(first.SiloSave()!), Codec.EncodeInternal(second.SiloSave()!));
        }
    }
}
