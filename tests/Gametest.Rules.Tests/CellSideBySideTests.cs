using Gametest.Logic;
using Gametest.Logic.Ledger;
using Gametest.Logic.Things;
using Gametest.Logic.Work;
using Gametest.Rules.Ledger;
using Gametest.Rules.Protocol;

namespace Gametest.Rules.Tests;

// The silo's steps side by side (Cell.SideBySide): after the casing one hand works the lock while another releases the
// vessel, each step with its own turns, way, watch and hand; the lift comes after both. Member 1 stands at (AtX, 0) and
// member 2 at (AtX, -500), both within reach of the silo; fast, the casing is turns 1 to 400, the lock and the vessel
// 300 turns each and the lift 200.
public class CellSideBySideTests
{
    private const int AtX = Silo.XCm;
    private const int TwoZ = -500;
    private const int Far = AtX + 20_000;
    private const int Tool = 5;
    private const int Torch = 7;

    // What a member sends in one turn: whether it holds F, where it stands, and the way it wants.
    private readonly record struct Input(bool Working, int X, int Z, WorkWay Way, int Press = 0);

    private static Input One(bool working = true, WorkWay way = WorkWay.Fast, int x = AtX, int z = 0) => new(working, x, z, way);

    private static Input Two(bool working = true, WorkWay way = WorkWay.Fast, int x = AtX, int z = TwoZ) => new(working, x, z, way);

    // What turns did: every message, the steps finished, the changes of hands, the disturbance changes, the changes of a
    // safe run and the ore lost.
    private sealed class Log
    {
        public List<(uint Turn, int PlayerId, JobNow Message)> Sent { get; } = [];

        public List<(uint Turn, (int PlayerId, int Step, WorkWay Way, int OreLost) Finished)> Finished { get; } = [];

        public List<(uint Turn, HandChange Change)> Hands { get; } = [];

        public List<(uint Turn, (int PlayerId, int Step, WorkWay Way, DisturbanceKind Kind, DisturbanceChange Change) Change)> Disturbed { get; } = [];

        public List<(uint Turn, SafelyChange Change)> Safely { get; } = [];

        public List<BookRequest> Losses { get; } = [];

        public IReadOnlyList<(int PlayerId, WorldState Message)> LastTick { get; set; } = [];
    }

    // A silo cell, side by side unless said, with members 1 and 2 at their places (2 joining first when reversed); with
    // things, the torch lies a metre east of member 1 and the breaching tool a metre east of member 2, as it stands at
    // twoZ.
    private static Cell Pair(
        bool sideBySide = true,
        bool disturbs = false,
        SiloNumbers? numbers = null,
        bool things = false,
        int twoX = AtX,
        int twoZ = TwoZ,
        bool reversed = false)
    {
        var cell = new Cell
        {
            Silo = true,
            SideBySide = sideBySide,
            Disturbs = disturbs,
            SiloNumbers = numbers ?? Silo.Numbers,
            GroundThings = things
                ? [(Torch, AtX + 100, 0, GearThings.CuttingTorch), (Tool, twoX + 100, twoZ, GearThings.TestTool)]
                : [],
        };
        if (reversed)
        {
            cell.Join(2, new State(twoX, twoZ, 0), "abc");
            cell.Join(1, new State(AtX, 0, 0), "abc");
        }
        else
        {
            cell.Join(1, new State(AtX, 0, 0), "abc");
            cell.Join(2, new State(twoX, twoZ, 0), "abc");
        }

        if (things)
        {
            cell.TakeThings(new ThingsReply([]), 0);
        }

        return cell;
    }

    // One server turn: both members' states (a null input sends none), the work, the tick and the moves that end.
    private static Log Step(Cell cell, uint turn, Input? one, Input? two, Log? log = null)
    {
        log ??= new Log();
        foreach (var (id, input) in new[] { (1, one), (2, two) })
        {
            if (input is { } i)
            {
                cell.Update(id, PlayerState.Of(turn, new State(i.X, i.Z, 0), false, i.Working, (byte)i.Way, i.Press));
            }
        }

        log.Sent.AddRange(cell.Work(turn).Select(s => (turn, s.PlayerId, s.Message)));
        log.Finished.AddRange(cell.Finished.Select(f => (turn, f)));
        log.Hands.AddRange(cell.HandsChanged.Select(h => (turn, h)));
        log.Disturbed.AddRange(cell.Disturbed.Select(d => (turn, d)));
        log.Safely.AddRange(cell.SafelyChanged.Select(c => (turn, c)));
        log.Losses.AddRange(cell.OreLosses(turn));
        log.LastTick = cell.Tick(turn);
        cell.FinishMoves(turn);
        return log;
    }

    // Steps from one turn to another, both included.
    private static Log Steps(Cell cell, uint from, uint to, Input? one, Input? two, Log? log = null)
    {
        log ??= new Log();
        for (var turn = from; turn <= to; turn++)
        {
            Step(cell, turn, one, two, log);
        }

        return log;
    }

    private static void PickUp(Cell cell, int playerId, int thing, uint turn)
    {
        var action = cell.TryPickUp(playerId, thing, turn);
        Assert.Equal(ThingRefusal.None, action.Refusal);
        cell.Settle(action.Booking!.Key, BookOutcome.Booked, turn);
    }

    private static You YouOf(IReadOnlyList<(int PlayerId, WorldState Message)> tick, int playerId) =>
        tick.Single(t => t.PlayerId == playerId).Message.You!;

    [Fact]
    public void TwoHoldingAfterTheCasingWorkSideBySide()
    {
        var cell = Pair();
        var log = Steps(cell, 1, 500, One(), Two());

        var one = cell.JobOf(1)!;
        var two = cell.JobOf(2)!;
        Assert.Equal((byte)1, one.Step);
        Assert.Equal((byte)0b0100, one.OthersOn);
        Assert.Equal((byte)0b0001, one.DoneSteps);
        Assert.Equal(100, one.TurnsIntoStep);
        Assert.True(one.Working);
        Assert.Equal((byte)2, two.Step);
        Assert.Equal((byte)0b0010, two.OthersOn);
        Assert.Equal((byte)0b0001, two.DoneSteps);
        Assert.Equal(100, two.TurnsIntoStep);
        Assert.True(two.Working);
        Assert.Equal((byte)JobPause.None, two.Pause);
        Assert.False(two.OtherHand);
        Assert.False(two.DisturbanceElsewhere);

        // The silo's hand is the one last given a step, the steps taken in ascending order: the vessel's.
        Assert.Equal(2, cell.SiloHand);

        Steps(cell, 501, 700, One(), Two(), log);

        Assert.Equal(
            [(400u, (1, 1, WorkWay.Fast, 0)), (700u, (1, 2, WorkWay.Fast, 0)), (700u, (2, 3, WorkWay.Fast, 100))],
            log.Finished);
        Assert.Equal([(401u, new HandChange(1, 2, 3, 0))], log.Hands);
        Assert.Equal((byte)0b0111, cell.JobOf(1)!.DoneSteps);
        Assert.Equal(900, cell.SiloOre);
    }

    [Fact]
    public void AStepThatJustFinishedIsNotAnotherHandForOneTurn()
    {
        // Member 1 finishes the lock at turn 700 while member 2 is still on the vessel: the lock is done, so it is no
        // longer a step another member keeps.
        var cell = Pair();
        Steps(cell, 1, 699, One(), Two());
        Assert.Equal((byte)0b0010, cell.JobOf(2)!.OthersOn);

        Step(cell, 700, One(), Two());

        Assert.Equal((byte)0b0010, cell.JobOf(2)!.DoneSteps & (byte)0b0010);
        Assert.Equal((byte)0, cell.JobOf(2)!.OthersOn & (byte)0b0010);
    }

    [Fact]
    public void TheLiftWaitsForBoth()
    {
        // Member 2 holds from turn 501: member 1 finishes the lock at 700 with the vessel at 200 turns, and waits.
        var cell = Pair();
        var log = Steps(cell, 1, 500, One(), Two(false));
        Steps(cell, 501, 700, One(), Two(), log);
        Assert.Equal([(501u, new HandChange(1, 2, 3, 0))], log.Hands);
        Assert.Equal(200, cell.JobOf(2)!.TurnsIntoStep);

        for (var turn = 701u; turn <= 799; turn++)
        {
            Step(cell, turn, One(), Two(), log);
            var one = cell.JobOf(1)!;
            Assert.Equal((byte)JobPause.OtherHand, one.Pause);
            Assert.Equal((byte)2, one.Step);
            Assert.False(one.Working);
            Assert.Equal((byte)0b0100, one.OthersOn);
        }

        // The vessel done, its hand goes on with the lift alone, and member 1 still waits.
        Steps(cell, 800, 900, One(), Two(), log);
        Assert.Equal((byte)JobPause.OtherHand, cell.JobOf(1)!.Pause);
        Assert.Equal((byte)3, cell.JobOf(1)!.Step);
        Assert.Equal((byte)3, cell.JobOf(2)!.Step);
        Assert.True(cell.JobOf(2)!.Working);
        Steps(cell, 901, 1000, One(), Two(), log);

        Assert.Equal(
            [
                (400u, (1, 1, WorkWay.Fast, 0)),
                (700u, (1, 2, WorkWay.Fast, 0)),
                (800u, (2, 3, WorkWay.Fast, 100)),
                (1000u, (2, 4, WorkWay.Fast, 0)),
            ],
            log.Finished);
        Assert.Single(log.Hands);
        Assert.Equal((byte)4, cell.JobOf(1)!.Step);
        Assert.Equal((byte)0b1111, cell.JobOf(1)!.DoneSteps);

        // Member 2 lets go after the vessel: member 1 alone works the lift.
        var other = Pair();
        var otherLog = Steps(other, 1, 500, One(), Two(false));
        Steps(other, 501, 800, One(), Two(), otherLog);
        Steps(other, 801, 1000, One(), Two(false), otherLog);

        Assert.Equal((1000u, (1, 4, WorkWay.Fast, 0)), otherLog.Finished[^1]);
        Assert.Equal([(501u, new HandChange(1, 2, 3, 0)), (801u, new HandChange(2, 1, 4, 0))], otherLog.Hands);
    }

    [Fact]
    public void TwoHandsOpenTheSiloInFourHundredAndNinetyFiveQuietSeconds()
    {
        var cell = Pair(disturbs: true);
        var log = Steps(cell, 1, 4950, One(way: WorkWay.Quiet), Two(way: WorkWay.Quiet));

        Assert.Equal(
            [
                (2200u, (1, 1, WorkWay.Quiet, 0)),
                (3850u, (1, 2, WorkWay.Quiet, 0)),
                (3850u, (2, 3, WorkWay.Quiet, 0)),
                (4950u, (2, 4, WorkWay.Quiet, 0)),
            ],
            log.Finished);
        Assert.Empty(log.Disturbed);

        var alone = Pair(disturbs: true);
        var aloneLog = Steps(alone, 1, 6600, One(way: WorkWay.Quiet), Two(false));

        Assert.Equal(
            [
                (2200u, (1, 1, WorkWay.Quiet, 0)),
                (3850u, (1, 2, WorkWay.Quiet, 0)),
                (5500u, (1, 3, WorkWay.Quiet, 0)),
                (6600u, (1, 4, WorkWay.Quiet, 0)),
            ],
            aloneLog.Finished);
        Assert.Empty(aloneLog.Hands);
    }

    [Fact]
    public void AHigherIdKeepsItsStep()
    {
        // Member 2 works the casing and then the lock for 50 turns; member 1 holds from turn 451.
        var cell = Pair();
        var log = Steps(cell, 1, 450, One(false), Two());
        Assert.Equal(50, cell.JobOf(2)!.TurnsIntoStep);

        Step(cell, 451, One(), Two(), log);

        Assert.Equal((byte)1, cell.JobOf(2)!.Step);
        Assert.Equal(51, cell.JobOf(2)!.TurnsIntoStep);
        Assert.Equal((byte)2, cell.JobOf(1)!.Step);
        Assert.Equal(1, cell.JobOf(1)!.TurnsIntoStep);
        Assert.Equal([(451u, new HandChange(2, 1, 3, 0))], log.Hands);

        Steps(cell, 452, 750, One(), Two(), log);

        Assert.Equal(
            [(400u, (2, 1, WorkWay.Fast, 0)), (700u, (2, 2, WorkWay.Fast, 0)), (750u, (1, 3, WorkWay.Fast, 100))],
            log.Finished);
        Assert.Single(log.Hands);
    }

    [Fact]
    public void AnotherTakingALetGoHalfStepDoesItOver()
    {
        // Member 2 lets go 100 turns into the vessel; member 1 finishes the lock at 700, holds on, and at 703 presses anew.
        var cell = Pair();
        var log = Steps(cell, 1, 500, One(), Two());
        Steps(cell, 501, 700, One(), Two(false), log);
        Assert.Equal([(401u, new HandChange(1, 2, 3, 0))], log.Hands);

        Steps(cell, 701, 702, One(), Two(false), log);
        Assert.Single(log.Hands);
        Assert.Equal((byte)JobPause.PressAgain, cell.JobOf(1)!.Pause);

        Step(cell, 703, One() with { Press = 1 }, Two(false), log);

        Assert.Equal([(401u, new HandChange(1, 2, 3, 0)), (703u, new HandChange(2, 1, 3, 100))], log.Hands);
        Assert.Equal((byte)2, cell.JobOf(1)!.Step);
        Assert.Equal(1, cell.JobOf(1)!.TurnsIntoStep);
        Assert.True(cell.JobOf(1)!.Working);
    }

    [Fact]
    public void EachStepHasItsOwnWay()
    {
        // Member 1 breaks the casing fast and works the lock quiet; member 2 releases the vessel fast.
        var cell = Pair();
        var log = Steps(cell, 1, 400, One(), Two());
        Steps(cell, 401, 500, One(way: WorkWay.Quiet), Two(), log);

        Assert.Equal((byte)WorkWay.Quiet, cell.JobOf(1)!.Way);
        Assert.Equal((byte)WorkWay.Fast, cell.JobOf(2)!.Way);

        Steps(cell, 501, 2050, One(way: WorkWay.Quiet), Two(), log);

        Assert.Equal(
            [(400u, (1, 1, WorkWay.Fast, 0)), (700u, (2, 3, WorkWay.Fast, 100)), (2050u, (1, 2, WorkWay.Quiet, 0))],
            log.Finished);
    }

    // Both hold from turn 1: member 1 breaks the casing and works the lock fast with the torch in its tool hand; member
    // 2, with the breaching tool in its own, waits and then releases the vessel. The lock of a 1 mm casing counts from
    // turn 550 to 650.
    private static (Cell Cell, Log Log) Watching()
    {
        var cell = Pair(disturbs: true, numbers: new SiloNumbers(30, 1), things: true);
        var log = Step(cell, 1, One(), Two());
        PickUp(cell, 1, Torch, 1);
        PickUp(cell, 2, Tool, 1);
        Step(cell, 2, One(), Two(), log);
        Assert.Equal(ThingRefusal.None, cell.TryPlace(1, Torch, (byte)GearPlace.Tool, 2));
        Assert.Equal(ThingRefusal.None, cell.TryPlace(2, Tool, (byte)GearPlace.Tool, 2));
        Steps(cell, 3, 600, One(), Two(), log);
        Assert.Equal(GearPlace.Tool, cell.PlaceOf(1, Torch));
        Assert.Equal(GearPlace.Tool, cell.PlaceOf(2, Tool));
        Assert.Equal([(550u, (1, 2, WorkWay.Fast, DisturbanceKind.LockCountdown, DisturbanceChange.Came))], log.Disturbed);
        return (cell, log);
    }

    [Fact]
    public void TheOtherHandAnswersTheLock()
    {
        var (cell, log) = Watching();

        var one = cell.JobOf(1)!;
        var two = cell.JobOf(2)!;
        Assert.Equal((byte)1, one.Step);
        Assert.Equal((byte)DisturbanceKind.LockCountdown, one.Disturbance);
        Assert.Equal((byte)DisturbancePhase.Counting, one.DisturbancePhase);
        Assert.False(one.DisturbanceElsewhere);
        Assert.Equal((byte)2, two.Step);
        Assert.True(two.Working);
        Assert.Equal((byte)DisturbanceKind.LockCountdown, two.Disturbance);
        Assert.Equal((byte)DisturbancePhase.Counting, two.DisturbancePhase);
        Assert.True(two.DisturbanceElsewhere);

        var press = cell.TryUseAbility(2, Tool, 1);
        Step(cell, 601, One(), Two(), log);

        Assert.Equal(new AbilityPress(ThingRefusal.None, ThingKind.Tool, ToolAbility.FreezeTheCounter, DisturbanceKind.LockCountdown, true), press);
        Assert.Equal((byte)DisturbancePhase.Answered, cell.JobOf(1)!.DisturbancePhase);
        Assert.False(cell.JobOf(1)!.DisturbanceElsewhere);
        Assert.Equal((byte)DisturbancePhase.Answered, cell.JobOf(2)!.DisturbancePhase);
        Assert.True(cell.JobOf(2)!.DisturbanceElsewhere);
        Assert.True(cell.JobOf(2)!.Working);

        // The vessel's own watch saw nothing: no change is the vessel's, and it ends with the lock.
        Steps(cell, 602, 700, One(), Two(), log);

        Assert.Single(log.Disturbed);
        Assert.DoesNotContain(log.Sent, s => s.Message.Alarm);
        Assert.Contains((700u, (2, 3, WorkWay.Fast, 100)), log.Finished);
        Assert.Contains((700u, (1, 2, WorkWay.Fast, 0)), log.Finished);
        Assert.Equal((byte)DisturbanceKind.None, cell.JobOf(2)!.Disturbance);
        Assert.False(cell.JobOf(2)!.DisturbanceElsewhere);
    }

    [Fact]
    public void TheLocksAlarmIsItsWorkers()
    {
        var cell = Pair(disturbs: true, numbers: new SiloNumbers(30, 1));
        var log = Steps(cell, 1, 700, One(), Two());

        Assert.Equal(
            [
                (550u, (1, 2, WorkWay.Fast, DisturbanceKind.LockCountdown, DisturbanceChange.Came)),
                (650u, (1, 2, WorkWay.Fast, DisturbanceKind.LockCountdown, DisturbanceChange.WentOff)),
            ],
            log.Disturbed);
        Assert.True(cell.JobOf(1)!.Alarm);
        Assert.False(cell.JobOf(2)!.Alarm);
        Assert.Equal(Disturbances.AlarmSound, YouOf(log.LastTick, 1).Signature!.Value.Sound);
        Assert.NotEqual(Disturbances.AlarmSound, YouOf(log.LastTick, 2).Signature!.Value.Sound);
        Assert.Equal(
            [(400u, (1, 1, WorkWay.Fast, 0)), (700u, (1, 2, WorkWay.Fast, 0)), (700u, (2, 3, WorkWay.Fast, 100))],
            log.Finished);
    }

    [Fact]
    public void ASafeRunWorksItsStepAndTheSecondHandStopsIt()
    {
        // Member 1 runs it all safely alone, 2 standing 200 m off: the casing is 1 200 turns, then the lock.
        var cell = Pair(twoX: Far, twoZ: -300);
        Assert.True(cell.AskSafely(1, true));
        var log = Steps(cell, 1, 1300, One(false, WorkWay.Safe), Two(false, x: Far, z: -300));

        Assert.Equal([(1u, new SafelyChange(1, SafelyChangeKind.Started, 1, SafelyReason.None))], log.Safely);
        Assert.Equal([(1200u, (1, 1, WorkWay.Safe, 0))], log.Finished);
        var one = cell.JobOf(1)!;
        Assert.True(one.Safely);
        Assert.Equal((byte)1, one.Step);
        Assert.Equal(100, one.TurnsIntoStep);
        Assert.Equal((byte)2, cell.JobOf(2)!.Step);
        Assert.Equal(0, cell.JobOf(2)!.TurnsIntoStep);

        // Member 2 comes to the silo and holds F: the run, on the lock, is heard.
        Step(cell, 1301, One(false, WorkWay.Safe), Two(), log);

        Assert.Equal((1301u, new SafelyChange(1, SafelyChangeKind.Stopped, 2, SafelyReason.Heard)), log.Safely[^1]);
        Assert.Equal(0, cell.SafelyHand);
    }

    [Fact]
    public void ARunNamesItsOwnStepNotTheCount()
    {
        // Member 1 works the lock quiet while member 2 releases the vessel fast; with the vessel done at 700, two steps
        // are done, and 2 walks 200 m off. Member 1 lets go of F and asks to run it: the run is on the lock, step 2.
        var cell = Pair();
        var log = Steps(cell, 1, 400, One(), Two());
        Steps(cell, 401, 700, One(way: WorkWay.Quiet), Two(), log);
        Steps(cell, 701, 710, One(way: WorkWay.Quiet), Two(false, x: Far, z: -300), log);
        Assert.Equal(2, cell.JobOf(1)!.StepsDone);

        Assert.True(cell.AskSafely(1, true));
        Step(cell, 711, One(false, WorkWay.Safe), Two(false, x: Far, z: -300), log);

        Assert.Equal([(711u, new SafelyChange(1, SafelyChangeKind.Started, 2, SafelyReason.None))], log.Safely);
        Assert.True(cell.JobOf(1)!.Safely);
        Assert.Equal((byte)1, cell.JobOf(1)!.Step);
        Assert.Equal((byte)WorkWay.Safe, cell.JobOf(1)!.Way);

        // Pressed to stop, the stop names the lock too.
        Assert.True(cell.AskSafely(1, false));
        Step(cell, 712, One(false, WorkWay.Safe), Two(false, x: Far, z: -300), log);

        Assert.Equal((712u, new SafelyChange(1, SafelyChangeKind.Stopped, 2, SafelyReason.Pressed)), log.Safely[^1]);
    }

    [Fact]
    public void WithoutSideBySideTheCellIsBatch34s()
    {
        var cell = Pair(sideBySide: false);
        var log = Steps(cell, 1, 400, One(), Two());
        for (var turn = 401u; turn <= 700; turn++)
        {
            Step(cell, turn, One(), Two(), log);
            Assert.Equal((byte)JobPause.OtherHand, cell.JobOf(2)!.Pause);
            Assert.False(cell.JobOf(2)!.Working);
        }

        Assert.Equal([(400u, (1, 1, WorkWay.Fast, 0)), (700u, (1, 2, WorkWay.Fast, 0))], log.Finished);
        Assert.Empty(log.Hands);
        Assert.NotEmpty(log.Sent);
        Assert.All(log.Sent, s =>
        {
            Assert.Null(s.Message.Step);
            Assert.Null(s.Message.DoneSteps);
            Assert.Equal((byte)0, s.Message.OthersOn);
            Assert.False(s.Message.DisturbanceElsewhere);
        });
        Assert.Null(cell.JobOf(1)!.Step);
    }

    [Fact]
    public void TwoCellsWorkSideBySideAlike()
    {
        var cells = new[]
        {
            Pair(disturbs: true, numbers: new SiloNumbers(30, 1)),
            Pair(disturbs: true, numbers: new SiloNumbers(30, 1), reversed: true),
        };
        var logs = new[] { new Log(), new Log() };
        var siloHands = new[] { new List<int>(), new List<int>() };
        for (var i = 0; i < 2; i++)
        {
            Steps(cells[i], 1, 450, One(), Two(), logs[i]);
            siloHands[i].Add(cells[i].SiloHand);
            Steps(cells[i], 451, 600, One(), Two(way: WorkWay.Quiet), logs[i]);
            Steps(cells[i], 601, 800, One(way: WorkWay.Safe), Two(false), logs[i]);
            siloHands[i].Add(cells[i].SiloHand);
            Steps(cells[i], 801, 2500, One(), Two(), logs[i]);
            siloHands[i].Add(cells[i].SiloHand);
        }

        Assert.NotEmpty(logs[0].Hands);
        Assert.NotEmpty(logs[0].Finished);
        Assert.NotEmpty(logs[0].Disturbed);
        Assert.Equal(logs[0].Sent, logs[1].Sent);
        Assert.Equal(logs[0].Finished, logs[1].Finished);
        Assert.Equal(logs[0].Hands, logs[1].Hands);
        Assert.Equal(logs[0].Disturbed, logs[1].Disturbed);
        Assert.Equal(siloHands[0], siloHands[1]);
        Assert.Equal(4, cells[0].JobOf(1)!.StepsDone);
    }
}
