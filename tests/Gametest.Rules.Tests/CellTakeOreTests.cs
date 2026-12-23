using Gametest.Logic;
using Gametest.Logic.Ledger;
using Gametest.Logic.Work;
using Gametest.Rules.Ledger;
using Gametest.Rules.Protocol;

namespace Gametest.Rules.Tests;

// The ore taken at the lift's finish (Cell.TakesOre), side by side and with two hands: the hands that lift the vessel
// aboard take what the silo holds, split by Silo.Split in ascending id. Member 1 stands at (AtX, 0), member 2 at
// (AtX, -500), member 3 two metres east of the silo's centre, all within reach; fast, both holding, the casing, the lock
// and the vessel are done by turn 700, the vessel fast so 900 ore are left; both hold from 701, so the lift ends at 900.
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

    // Both hold to turn 700, the others let go: the casing, the lock and the vessel are done, 900 ore left.
    private static Cell LiftNext(int count = 2, bool twoHands = true, bool takesOre = true, bool reversed = false)
    {
        var cell = Cell(count, twoHands, takesOre, reversed);
        var others = Enumerable.Range(3, count - 2).Select(LetGo);
        Assert.Empty(Steps(cell, 1, 700, [Holds(1), Holds(2), .. others]));
        Assert.Equal((byte)0b0111, cell.JobOf(1)!.DoneSteps);
        Assert.Equal(900, cell.SiloOre);
        return cell;
    }

    // The lift next, then both hold it to its end in the way given, the others letting go.
    private static (Cell Cell, List<(uint Turn, (int PlayerId, int Ore, bool OneAnchor) Take)> Taken) Lifted(
        int count = 2, bool takesOre = true, bool reversed = false, WorkWay way = WorkWay.Fast, uint to = 900)
    {
        var cell = LiftNext(count, takesOre: takesOre, reversed: reversed);
        var others = Enumerable.Range(3, count - 2).Select(LetGo);
        var taken = Steps(cell, 701, to, [Holds(1, way), Holds(2, way), .. others]);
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

        var bookings = cell.OreTakes(900, 1, 3);
        Assert.Equal([ThingBookings.TakeOre(1, 450, 1, 3, 900), ThingBookings.TakeOre(2, 450, 1, 3, 900)], bookings);
        Assert.Equal(["take-ore-1-1-3-900", "take-ore-2-1-3-900"], bookings.Select(b => b.Key));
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
        Assert.Empty(cell.OreTakes(899, 1, 3));
        Assert.Equal(2, cell.OreTakes(900, 1, 3).Count);
        Assert.Empty(cell.OreTakes(900, 1, 3));

        Assert.Empty(Steps(cell, 901, 1000, Holds(1), Holds(2)));
        Assert.Equal(0, cell.SiloOre);
        Assert.Equal(450, cell.OreCarried(1));
        Assert.Empty(cell.OreTakes(1000, 1, 3));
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
        Assert.Equal(["take-ore-1-1-3-900", "take-ore-2-1-3-900"], cell.OreTakes(900, 1, 3).Select(b => b.Key));
    }

    [Fact]
    public void ALoneLifterTakesItAll()
    {
        var cell = LiftNext(twoHands: false);
        var taken = Steps(cell, 701, 900, Holds(1), LetGo(2));

        Assert.Equal([(900u, (1, 900, true))], taken);
        Assert.Equal(0, cell.SiloOre);
        Assert.Equal(900, cell.OreCarried(1));
        Assert.Equal(0, cell.OreCarried(2));
        Assert.Equal(0, cell.JobOf(2)!.Carried);
        Assert.Equal(["take-ore-1-1-3-900"], cell.OreTakes(900, 1, 3).Select(b => b.Key));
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
        var bookings = cell.OreTakes(900, 1, 3);

        Assert.Equal(450, cell.SettleTake(bookings[0].Key, BookOutcome.Booked));
        Assert.Equal(450, cell.OreTakenBooked);
        Assert.Null(cell.SettleTake(bookings[0].Key, BookOutcome.Booked));

        Assert.Equal(450, cell.SettleTake(bookings[1].Key, BookOutcome.Duplicate));
        Assert.Equal(1, cell.OreTakesRefused);
        Assert.Equal(450, cell.OreTakenBooked);

        Assert.Null(cell.SettleTake("take-ore-9-1-3-900", BookOutcome.Booked));
        Assert.Null(cell.SettleTake(null!, BookOutcome.Booked));
        Assert.Equal(0, cell.SiloOre);
        Assert.Equal(450, cell.OreCarried(2));
    }

    [Fact]
    public void AResentDuplicateCountsAsBooked()
    {
        var (cell, _) = Lifted();
        var bookings = cell.OreTakes(900, 1, 3);

        Assert.Equal(450, cell.SettleTake(bookings[1].Key, BookOutcome.Duplicate, resent: true));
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
        Assert.Empty(cell.OreTakes(900, 1, 3));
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

        Assert.Equal(first.OreTakes(900, 1, 3), second.OreTakes(900, 1, 3));
    }
}
