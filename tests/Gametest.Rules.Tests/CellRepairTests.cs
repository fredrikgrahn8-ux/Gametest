using Gametest.Logic;
using Gametest.Logic.Ledger;
using Gametest.Logic.Things;
using Gametest.Logic.Work;
using Gametest.Rules.Protocol;

namespace Gametest.Rules.Tests;

// The lock's break and repair (Cell.Repairs): the fast lock step breaks the lock, and once the silo is done the cell
// works the lock's repair, three steps in order with one hand. Member 1 stands at (AtX, 0), member 2 two metres east of the silo's centre (a safe step is heard from 150 m: Safely.Hears measures a radius from the silo's centre, so member 2 hears it), both
// within reach; both fast, the casing is done at 400, the lock (by 1) and the vessel (by 2) at 700 (the lock's
// countdown goes off unanswered at 650), the lift (by both) at 900. The silo's wall is 9 mm, which does not bind.
public class CellRepairTests
{
    private const int AtX = Silo.XCm;
    private const int Tool = 5;

    private static readonly (int X, int Z)[] Places = [(AtX, 0), (AtX + 200, Silo.ZCm)];

    // What a member sends in every turn of a run: whether it holds F, and the way it wants.
    private readonly record struct Input(bool Working, WorkWay Way, int Press = 0);

    private static Input Holds(WorkWay way) => new(true, way);

    private static readonly Input LetGo = new(false, WorkWay.Fast);

    // What one counting call told, with the turn.
    private sealed record Seen(
        uint Turn,
        (int PlayerId, int Step, WorkWay Way, int OreLost)[] Finished,
        HandChange[] Hands,
        (int PlayerId, int Step, WorkWay Way, DisturbanceKind Kind, DisturbanceChange Change)[] Disturbed,
        SafelyChange[] Safely,
        (int PlayerId, int Ore, bool OneAnchor)[] Taken,
        JobKind Worked,
        int BrokenBy,
        Durability? Mended,
        JobNow? One,
        JobNow? Two)
    {
        public string Text => string.Join(
            "|", Turn, string.Join(",", Finished), string.Join(",", Hands), string.Join(",", Disturbed),
            string.Join(",", Safely), string.Join(",", Taken), Worked, BrokenBy, Mended, One, Two);
    }

    private static Cell Build(bool repairs = true, bool reversed = false, bool things = false, int count = 2, bool twoHands = true)
    {
        var cell = new Cell
        {
            Silo = true,
            Disturbs = true,
            SideBySide = true,
            TwoHands = twoHands,
            TakesOre = true,
            Repairs = repairs,
            SiloNumbers = new SiloNumbers(30, 9),
            GroundThings = things ? [(Tool, AtX + 100, 0, GearThings.TestTool)] : [],
        };
        int[] ids = reversed ? [.. Enumerable.Range(1, count).Reverse()] : [.. Enumerable.Range(1, count)];
        foreach (var id in ids)
        {
            cell.Join(id, new State(Places[id - 1].X, Places[id - 1].Z, 0), "abc");
        }

        if (things)
        {
            cell.TakeThings(new ThingsReply([]), 0);
        }

        return cell;
    }

    private static Seen Step(Cell cell, uint turn, Input[] inputs)
    {
        for (var i = 0; i < inputs.Length; i++)
        {
            cell.Update(i + 1, PlayerState.Of(turn, new State(Places[i].X, Places[i].Z, 0), false, inputs[i].Working, (byte)inputs[i].Way, inputs[i].Press));
        }

        cell.Work(turn);
        var seen = new Seen(
            turn, [.. cell.Finished], [.. cell.HandsChanged], [.. cell.Disturbed], [.. cell.SafelyChanged], [.. cell.Taken],
            cell.WorkedJob, cell.LockBrokenBy, cell.LockMended, cell.JobOf(1), cell.JobOf(2));
        cell.Tick(turn);
        cell.FinishMoves(turn);
        return seen;
    }

    // Turns from one to another, both included, each member holding as the inputs say.
    private static List<Seen> Run(Cell cell, uint from, uint to, params Input[] inputs)
    {
        List<Seen> seen = [];
        for (var turn = from; turn <= to; turn++)
        {
            seen.Add(Step(cell, turn, inputs));
        }

        return seen;
    }

    private static Seen At(List<Seen> seen, uint turn) => seen.Single(s => s.Turn == turn);

    private static IEnumerable<(uint Turn, (int PlayerId, int Step, WorkWay Way, int OreLost) Done)> Done(List<Seen> seen) =>
        seen.SelectMany(s => s.Finished.Select(f => (s.Turn, f)));

    // Both fast from turn 1 to 900: the casing, the lock (broken), the vessel and the lift.
    private static (Cell Cell, List<Seen> Seen) Silo900(bool repairs = true, bool reversed = false)
    {
        var cell = Build(repairs, reversed);
        var seen = Run(cell, 1, 900, Holds(WorkWay.Fast), Holds(WorkWay.Fast));
        return (cell, seen);
    }

    [Fact]
    public void TheFastLockBreaksTheLock()
    {
        var cell = Build();
        var seen = Run(cell, 1, 700, Holds(WorkWay.Fast), Holds(WorkWay.Fast));

        var before = At(seen, 699);
        Assert.Equal(0, before.BrokenBy);
        var broke = At(seen, 700);
        Assert.Equal(1, broke.BrokenBy);
        Assert.Equal(new Durability(0, 100), cell.SiloLock);
        var one = broke.One!;
        Assert.Equal(0, one.LockNow);
        Assert.Equal(100, one.LockMax);
        Assert.Equal(0, one.Job);
    }

    [Fact]
    public void TheLockIsWornUntilItBreaks()
    {
        var cell = Build();
        var seen = Run(cell, 1, 699, Holds(WorkWay.Fast), Holds(WorkWay.Fast));

        Assert.Equal(new Durability(70, 100), cell.SiloLock);
        Assert.Equal(70, At(seen, 699).One!.LockNow);
        Assert.Equal(0, cell.LockBrokenBy);
    }

    [Fact]
    public void TheRepairOpensWhenTheSiloIsDone()
    {
        var (cell, seen) = Silo900();

        var last = At(seen, 900);
        Assert.Equal([(1, 450, true), (2, 450, true)], last.Taken);
        Assert.Equal(JobKind.Breaching, last.Worked);
        var one = last.One!;
        Assert.Equal(1, one.Job);
        Assert.Equal(0, one.StepsDone);
        Assert.Equal(450, one.Carried);
        Assert.True(one.OneAnchor);

        var next = Step(cell, 901, [Holds(WorkWay.Safe), LetGo]);
        Assert.Equal(JobKind.Repair, next.Worked);
        Assert.True(next.One!.Working);
    }

    [Fact]
    public void TheLockIsMendedInStepsAndIsNotWhatItWas()
    {
        var (cell, _) = Silo900();
        var seen = Run(cell, 901, 2700, Holds(WorkWay.Safe), LetGo);

        Assert.Equal([(1400u, (1, 1, WorkWay.Safe, 0)), (2300u, (1, 2, WorkWay.Safe, 0)), (2700u, (1, 3, WorkWay.Safe, 0))], Done(seen));
        var end = At(seen, 2700);
        Assert.Equal(new Durability(70, 80), end.Mended);
        Assert.Equal(new Durability(70, 80), cell.SiloLock);
        Assert.Equal(new Durability(70, 80), cell.LockMended);
        var one = end.One!;
        Assert.Equal(1, one.Job);
        Assert.Equal(3, one.StepsDone);
        Assert.Equal(70, one.LockNow);
        Assert.Equal(80, one.LockMax);
        Assert.False(one.Working);
        Assert.All(seen.Where(s => s.Turn < 2700), s => Assert.Null(s.Mended));
    }

    [Fact]
    public void AFastRepairLowersTheMaximumMore()
    {
        var (cell, _) = Silo900();
        List<(uint, int)> lowered = [];
        var seen = new List<Seen>();
        for (uint turn = 901; turn <= 1650; turn++)
        {
            var one = Step(cell, turn, [Holds(WorkWay.Fast), LetGo]);
            seen.Add(one);
            if (one.Finished.Length > 0)
            {
                lowered.Add((turn, cell.SiloLockLowered));
            }
        }

        Assert.Equal([(1100u, 10), (1400u, 20), (1650u, 30)], lowered);
        Assert.Equal(new Durability(50, 50), At(seen, 1650).Mended);
        Assert.Equal(30, At(seen, 1650).One!.LockLowered);
        Assert.Equal(new Durability(50, 50), cell.SiloLock);
    }

    [Fact]
    public void TheRepairsCountdownSoundsTheAlarm()
    {
        var (cell, _) = Silo900();
        var seen = Run(cell, 901, 2600, Holds(WorkWay.Safe), LetGo);

        Assert.Equal([(1, 3, WorkWay.Safe, DisturbanceKind.LockCountdown, DisturbanceChange.Came)], At(seen, 2500).Disturbed);
        Assert.Equal([(1, 3, WorkWay.Safe, DisturbanceKind.LockCountdown, DisturbanceChange.WentOff)], At(seen, 2600).Disturbed);
        Assert.True(At(seen, 2600).One!.Alarm);
    }

    [Fact]
    public void TheToolInHandAnswersTheRepairsCountdown()
    {
        var cell = Build(things: true);
        Holding(cell, 1, 2);
        var action = cell.TryPickUp(1, Tool, 2);
        Assert.Equal(ThingRefusal.None, action.Refusal);
        cell.Settle(action.Booking!.Key, BookOutcome.Booked, 2);
        Holding(cell, 3, 3);
        Assert.Equal(ThingRefusal.None, cell.TryPlace(1, Tool, (byte)GearPlace.Tool, 3));
        Holding(cell, 4, 900);
        Assert.Equal(GearPlace.Tool, cell.PlaceOf(1, Tool));
        var seen = Run(cell, 901, 2550, Holds(WorkWay.Safe), LetGo);
        Assert.Equal([(1, 3, WorkWay.Safe, DisturbanceKind.LockCountdown, DisturbanceChange.Came)], At(seen, 2500).Disturbed);

        var press = cell.TryUseAbility(1, Tool, 1);
        Assert.Equal(new AbilityPress(ThingRefusal.None, ThingKind.Tool, ToolAbility.FreezeTheCounter, DisturbanceKind.LockCountdown, true), press);
        var rest = Run(cell, 2551, 2650, Holds(WorkWay.Safe), LetGo);

        Assert.Empty(At(rest, 2600).Disturbed);
        Assert.DoesNotContain(rest, s => s.One!.Alarm);
    }

    private static void Holding(Cell cell, uint from, uint to) => Run(cell, from, to, Holds(WorkWay.Fast), Holds(WorkWay.Fast));

    [Fact]
    public void EveryStepIsACheckpoint()
    {
        var (cell, _) = Silo900();
        Run(cell, 901, 1700, Holds(WorkWay.Safe), LetGo);
        Assert.Equal(300, cell.JobOf(1)!.TurnsIntoStep);

        var two = Run(cell, 1701, 2600, LetGo, Holds(WorkWay.Safe) with { Press = 1 });
        Assert.Equal([new HandChange(1, 2, 2, 300, false)], At(two, 1701).Hands);
        Assert.Equal([(2600u, (2, 2, WorkWay.Safe, 0))], Done(two));

        var one = Run(cell, 2601, 2601, Holds(WorkWay.Safe), LetGo);
        Assert.Equal([new HandChange(2, 1, 3, 0, false)], At(one, 2601).Hands);
    }

    [Fact]
    public void TheRepairsFinishTakesNoOre()
    {
        var (cell, _) = Silo900();
        var seen = Run(cell, 901, 2700, Holds(WorkWay.Safe), LetGo);

        Assert.Empty(At(seen, 2700).Taken);
        Assert.Empty(cell.Taken);
        Assert.Equal(0, cell.SiloOre);
        Assert.Empty(cell.OreTakes(2700));
        Assert.Equal(450, cell.OreCarried(1));
        Assert.Equal(450, At(seen, 2700).One!.Carried);
    }

    [Fact]
    public void ASafeRunStopsWhenTheSiloIsDone()
    {
        // A safe lift is heard by every member within reach, so a lone lifter runs it: no second hand, a lift of one.
        var cell = Build(count: 1, twoHands: false);
        Run(cell, 1, 1000, Holds(WorkWay.Fast));
        Assert.Equal(3, cell.JobOf(1)!.StepsDone);
        Assert.True(cell.SiloLock.Broken);

        // The lock's alarm of 650 sounds for 60 s, and no run starts while it does.
        Run(cell, 1001, 1250, LetGo);
        Assert.True(cell.AskSafely(1, true));
        var first = Step(cell, 1251, [LetGo]);
        Assert.Equal([new SafelyChange(1, SafelyChangeKind.Started, 4, SafelyReason.None)], first.Safely);
        var lift = Run(cell, 1252, 1850, LetGo);
        Assert.Equal(1, cell.SafelyHand);
        Assert.Equal([(1850u, (1, 4, WorkWay.Safe, 0))], Done(lift));

        var next = Step(cell, 1851, [LetGo]);

        Assert.Equal([new SafelyChange(1, SafelyChangeKind.Stopped, 5, SafelyReason.Done)], next.Safely);
        Assert.Equal(0, cell.SafelyHand);
        Assert.Equal(JobKind.Repair, next.Worked);
        Assert.Equal((byte)SafelyReason.Done, next.One!.SafelyWhy);
        var more = Run(cell, 1852, 2000, LetGo);
        Assert.Empty(Done(more));
        Assert.Equal(0, cell.JobOf(1)!.StepsDone);
        Assert.Equal((byte)JobKind.Repair, cell.JobOf(1)!.Job);
        Assert.Equal(0, cell.SafelyHand);
    }

    [Fact]
    public void TheWayAtTheFinishBreaksTheLock()
    {
        // The lock worked fast to its last turn but one, then safe: it finishes safe and does not break.
        var cell = Build();
        Run(cell, 1, 400, Holds(WorkWay.Fast), Holds(WorkWay.Fast));
        Run(cell, 401, 699, Holds(WorkWay.Fast), Holds(WorkWay.Fast));
        var tail = Run(cell, 700, 705, Holds(WorkWay.Safe), Holds(WorkWay.Fast));

        Assert.Single(Done(tail), d => d.Done.PlayerId == 1 && d.Done.Step == 2 && d.Done.Way == WorkWay.Safe);
        Assert.All(tail, s => Assert.Equal(0, s.BrokenBy));
        Assert.Equal(new Durability(70, 100), cell.SiloLock);
        var lifted = Run(cell, 706, 1000, Holds(WorkWay.Fast), Holds(WorkWay.Fast));
        Assert.Contains(Done(lifted), d => d.Done.Step == 4);
        Assert.Equal(0, cell.JobOf(1)!.Job);
        var more = Run(cell, 1001, 1100, Holds(WorkWay.Safe), Holds(WorkWay.Safe));
        Assert.Empty(Done(more));
        Assert.All(more, s => Assert.Equal(0, s.One!.Job));

        // The lock worked safe and turned fast before its end breaks it.
        var other = Build();
        Run(other, 1, 400, Holds(WorkWay.Fast), Holds(WorkWay.Fast));
        Run(other, 401, 600, Holds(WorkWay.Safe), Holds(WorkWay.Fast));
        var broke = Run(other, 601, 1000, Holds(WorkWay.Fast), Holds(WorkWay.Fast));
        Assert.Contains(broke, s => s.BrokenBy == 1);
        Assert.True(other.SiloLock.Broken);
    }

    [Fact]
    public void WithoutRepairsTheCellIsBatch36s()
    {
        var (cell, seen) = Silo900(repairs: false);

        Assert.All(seen, s => Assert.Equal(0, s.BrokenBy));
        var one = At(seen, 900).One!;
        Assert.Equal(0, one.Job);
        Assert.Null(one.LockNow);
        Assert.Equal(0, one.LockMax);
        Assert.Equal(0, one.LockLowered);
        var more = Run(cell, 901, 1000, Holds(WorkWay.Safe), LetGo);
        Assert.Empty(Done(more));
        Assert.All(more, s => Assert.Equal(JobKind.Breaching, s.Worked));
        Assert.Equal(new Durability(70, 100), cell.SiloLock);
    }

    [Fact]
    public void TwoCellsRepairAlike()
    {
        List<string> Script(bool reversed)
        {
            var (cell, seen) = Silo900(reversed: reversed);
            seen.AddRange(Run(cell, 901, 1700, Holds(WorkWay.Safe), LetGo));
            seen.AddRange(Run(cell, 1701, 2600, LetGo, Holds(WorkWay.Safe)));
            seen.AddRange(Run(cell, 2601, 2700, Holds(WorkWay.Safe), Holds(WorkWay.Safe)));
            return [.. seen.Select(s => s.Text)];
        }

        Assert.Equal(Script(false), Script(true));
    }
}
