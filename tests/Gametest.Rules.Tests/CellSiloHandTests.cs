using Gametest.Logic;
using Gametest.Logic.Ledger;
using Gametest.Logic.Things;
using Gametest.Logic.Work;
using Gametest.Rules.Ledger;
using Gametest.Rules.Protocol;

namespace Gametest.Rules.Tests;

// The silo's job lies in the cell: one hand works it at a time, the hand keeps it while it holds F within reach, and
// another hand that takes it in the middle of a step does the step over. Member 1 stands at (AtX, 0) and member 2 at
// (AtX, -500), both within reach of the silo; fast, the casing is turns 1 to 400 and the lock 401 to 700.
public class CellSiloHandTests
{
    private const int AtX = Silo.XCm;
    private const int TwoZ = -500;
    private const int Tool = 5;
    private const int Torch = 7;

    // What a member sends in one turn: whether it holds F, where it stands, the way it wants, and which press of F it is.
    private readonly record struct Input(bool Working, int X, int Z, WorkWay Way, byte Press = 0);

    private static Input One(bool working = true, WorkWay way = WorkWay.Fast, int x = AtX, int z = 0) => new(working, x, z, way);

    private static Input Two(bool working = true, WorkWay way = WorkWay.Fast, int x = AtX, int z = TwoZ, byte press = 0) => new(working, x, z, way, press);

    // What turns did: every message, the steps finished, the changes of hands, the disturbance changes and the ore lost.
    private sealed class Log
    {
        public List<(uint Turn, int PlayerId, JobNow Message)> Sent { get; } = [];

        public List<(uint Turn, (int PlayerId, int Step, WorkWay Way, int OreLost) Finished)> Finished { get; } = [];

        public List<(uint Turn, HandChange Change)> Hands { get; } = [];

        public List<(uint Turn, (int PlayerId, int Step, WorkWay Way, DisturbanceKind Kind, DisturbanceChange Change) Change)> Disturbed { get; } = [];

        public List<BookRequest> Losses { get; } = [];

        public IReadOnlyList<(int PlayerId, WorldState Message)> LastTick { get; set; } = [];

        public List<JobNow> To(int playerId) => [.. Sent.Where(s => s.PlayerId == playerId).Select(s => s.Message)];
    }

    // A silo cell with members 1 and 2 at their places; with things, the torch lies a metre east of member 1 and the
    // breaching tool a metre east of member 2, as it stands at twoZ.
    private static Cell Pair(bool disturbs = false, SiloNumbers? numbers = null, bool things = false, int twoZ = TwoZ)
    {
        var cell = new Cell
        {
            Silo = true,
            Disturbs = disturbs,
            SiloNumbers = numbers ?? Silo.Numbers,
            GroundThings = things
                ? [(Torch, AtX + 100, 0, GearThings.CuttingTorch), (Tool, AtX + 100, twoZ, GearThings.TestTool)]
                : [],
        };
        cell.Join(1, new State(AtX, 0, 0), "abc");
        cell.Join(2, new State(AtX, twoZ, 0), "abc");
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
                cell.Update(id, PlayerState.Of(turn, new State(i.X, i.Z, 0), false, i.Working, (byte)i.Way, press: i.Press));
            }
        }

        log.Sent.AddRange(cell.Work(turn).Select(s => (turn, s.PlayerId, s.Message)));
        log.Finished.AddRange(cell.Finished.Select(f => (turn, f)));
        log.Hands.AddRange(cell.HandsChanged.Select(h => (turn, h)));
        log.Disturbed.AddRange(cell.Disturbed.Select(d => (turn, d)));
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
    public void TheSecondPlayerWaitsForTheHand()
    {
        var cell = Pair();
        Step(cell, 1, One(), Two());

        for (var turn = 2u; turn <= 100; turn++)
        {
            Step(cell, turn, One(), Two());
            var two = cell.JobOf(2)!;
            Assert.False(two.Working);
            Assert.Equal((byte)JobPause.OtherHand, two.Pause);
            Assert.True(two.OtherHand);
        }

        Assert.Equal(1, cell.SiloHand);
        Assert.Equal(100, cell.JobOf(1)!.TurnsIntoStep);
        Assert.True(cell.JobOf(1)!.Working);
        Assert.False(cell.JobOf(1)!.OtherHand);
    }

    [Fact]
    public void TwoHoldingCountOneTurn()
    {
        var cell = Pair();

        var log = Steps(cell, 1, 400, One(), Two());

        Assert.Equal([(400u, (1, 1, WorkWay.Fast, 0))], log.Finished);
        Assert.Equal(1, cell.JobOf(1)!.StepsDone);
        Assert.Equal(1, cell.JobOf(2)!.StepsDone);
    }

    [Fact]
    public void TheHandKeepsTheSiloWhileItHolds()
    {
        var cell = Pair();
        var log = Steps(cell, 1, 50, One(), Two(false));
        Assert.Equal(50, cell.JobOf(1)!.TurnsIntoStep);

        // Member 1 walks to and fro within reach, 30 cm a turn, with F held, while 2 holds F: nothing counts.
        for (var turn = 51u; turn <= 70; turn++)
        {
            Step(cell, turn, One(x: AtX + (turn % 2 == 1 ? 30 : 0)), Two(), log);
            Assert.Equal((byte)JobPause.NotStill, cell.JobOf(1)!.Pause);
            Assert.Equal((byte)JobPause.OtherHand, cell.JobOf(2)!.Pause);
            Assert.Equal(1, cell.SiloHand);
            Assert.Equal(50, cell.JobOf(1)!.TurnsIntoStep);
        }

        Assert.Empty(log.Hands);

        // Member 1 lets go: member 2 has waited with F held, and takes nothing over by that.
        Step(cell, 71, One(false), Two(), log);
        Assert.Empty(log.Hands);
        Assert.Equal((byte)JobPause.PressAgain, cell.JobOf(2)!.Pause);

        // By a new press it takes the hand in that turn, and the half step is done over.
        Step(cell, 72, One(false), Two(press: 1), log);

        Assert.Equal([(72u, new HandChange(1, 2, 1, 50))], log.Hands);
        Assert.Equal(2, cell.SiloHand);
        Assert.Equal(1, cell.JobOf(2)!.TurnsIntoStep);
        Assert.True(cell.JobOf(2)!.Working);
    }

    [Fact]
    public void TheHandOutOfReachLosesTheSiloWhileHoldingF()
    {
        var cell = Pair();
        Steps(cell, 1, 50, One(), Two(false));

        // Member 1 still holds F and is heard, but stands 10 m from the silo: the silo passes to member 2 at once.
        var log = Step(cell, 51, One(x: AtX + 1000), Two(press: 1));

        Assert.Equal([(51u, new HandChange(1, 2, 1, 50))], log.Hands);
        Assert.Equal(2, cell.SiloHand);
        Assert.True(cell.JobOf(2)!.Working);
    }

    [Fact]
    public void ADownedHandLosesTheSiloWhileItsHeldFIsStillHeard()
    {
        var cell = Pair();
        cell.Join(3, new State(AtX, 2000, 0), "abc");
        Assert.Equal(1, cell.Mark(3, cell.Turn));
        var log = Steps(cell, 1, 200, One(), Two(false));
        Assert.Equal(1, cell.SiloHand);

        // Member 3 fires until member 1 is downed; the hit lands at the shot. Member 1's F is still heard for ten turns.
        var turn = 201u;
        for (var shot = 0; ; shot++)
        {
            Assert.True(shot < 5);
            var fired = cell.Fire(3);
            Assert.NotNull(fired);
            if (fired.Condition!.Value.Body == BodyState.Downed)
            {
                break;
            }

            for (var end = turn + 30; turn < end; turn++)
            {
                Step(cell, turn, One(), Two(false), log);
            }
        }

        Assert.Empty(log.Hands);
        var done = cell.JobOf(1)!.TurnsIntoStep;
        Step(cell, turn, One(), Two(press: 1), log);

        Assert.Equal([(turn, new HandChange(1, 2, 1, done))], log.Hands);
        Assert.Equal(2, cell.SiloHand);
    }

    [Fact]
    public void AnUnheardHandLosesTheSiloAfterTheHeardTurns()
    {
        var cell = Pair();
        Steps(cell, 1, 50, One(), Two(false));

        // Member 1 sends nothing more though its F stays held: it is heard for ten turns, member 2 holds meanwhile.
        for (var turn = 51u; turn <= 50 + Cell.WorkHeardTurns; turn++)
        {
            var kept = Step(cell, turn, null, Two());
            Assert.Empty(kept.Hands);
            Assert.Equal(1, cell.SiloHand);
        }

        var waited = Step(cell, 51 + Cell.WorkHeardTurns, null, Two());
        Assert.Empty(waited.Hands);
        Assert.False(cell.JobOf(2)!.Working);

        var log = Step(cell, 52 + Cell.WorkHeardTurns, null, Two(press: 1));

        Assert.Equal([(52u + Cell.WorkHeardTurns, new HandChange(1, 2, 1, 60))], log.Hands);
        Assert.Equal(2, cell.SiloHand);
    }

    [Fact]
    public void TheLowestIdTakesTheHandWhenSeveralCould()
    {
        var cell = Pair();
        cell.Join(3, new State(AtX, 500, 0), "abc");
        Steps(cell, 1, 50, One(), Two(false));

        // Members 2 and 3 both hold F when member 1 lets go: the lowest id, 2, takes the hand.
        cell.Update(3, PlayerState.Of(51, new State(AtX, 500, 0), false, true, (byte)WorkWay.Fast, 1));
        var log = Step(cell, 51, One(false), Two(press: 1));

        Assert.Equal([(51u, new HandChange(1, 2, 1, 50))], log.Hands);
        Assert.Equal(2, cell.SiloHand);
    }

    [Fact]
    public void ASwapDoesNotGiveTheSiloAway()
    {
        var cell = new Cell
        {
            Silo = true,
            GroundThings = [(Tool, AtX + 100, 0, GearThings.TestTool), (Torch, AtX + 100, 0, GearThings.CuttingTorch)],
        };
        cell.Join(1, new State(AtX, 0, 0), "abc");
        cell.Join(2, new State(AtX, TwoZ, 0), "abc");
        cell.TakeThings(new ThingsReply([]), 0);
        var log = Step(cell, 1, One(), Two());
        PickUp(cell, 1, Tool, 1);
        PickUp(cell, 1, Torch, 1);
        Step(cell, 2, One(), Two(), log);
        Assert.Equal(ThingRefusal.None, cell.TryPlace(1, Tool, (byte)GearPlace.Tool, 2));
        Steps(cell, 3, 149, One(), Two(), log);
        Assert.Equal(GearPlace.Tool, cell.PlaceOf(1, Tool));
        Assert.Equal(149, cell.JobOf(1)!.TurnsIntoStep);

        // The torch swaps with the breaching tool in the hand: 40 turns with F held, while member 2 holds F.
        Assert.Equal(ThingRefusal.None, cell.TryPlace(1, Torch, (byte)GearPlace.Tool, 150));
        for (var turn = 150u; turn <= 189; turn++)
        {
            Step(cell, turn, One(), Two(), log);
            Assert.Equal((byte)JobPause.HandsBusy, cell.JobOf(1)!.Pause);
            Assert.Equal((byte)JobPause.OtherHand, cell.JobOf(2)!.Pause);
            Assert.Equal(1, cell.SiloHand);
            Assert.Equal(149, cell.JobOf(1)!.TurnsIntoStep);
        }

        Step(cell, 190, One(), Two(), log);

        Assert.Equal(GearPlace.Tool, cell.PlaceOf(1, Torch));
        Assert.Equal(1, cell.SiloHand);
        Assert.Equal(150, cell.JobOf(1)!.TurnsIntoStep);
        Assert.True(cell.JobOf(1)!.Working);
        Assert.Empty(log.Hands);
    }

    [Fact]
    public void ATakeOverMidStepDoesItOver()
    {
        var cell = Pair();
        var log = Steps(cell, 1, 500, One(), Two(false));
        Assert.Equal(1, cell.JobOf(1)!.StepsDone);
        Assert.Equal(100, cell.JobOf(1)!.TurnsIntoStep);

        Step(cell, 501, One(false), Two(press: 1), log);
        Assert.Equal([(501u, new HandChange(1, 2, 2, 100))], log.Hands);
        Assert.Equal(1, cell.JobOf(2)!.TurnsIntoStep);

        Steps(cell, 502, 1300, One(false), Two(press: 1), log);

        Assert.Equal(
            [(400u, (1, 1, WorkWay.Fast, 0)), (800u, (2, 2, WorkWay.Fast, 0)), (1100u, (2, 3, WorkWay.Fast, 100)), (1300u, (2, 4, WorkWay.Fast, 0))],
            log.Finished);
        Assert.Single(log.Hands);
    }

    [Fact]
    public void ATakeOverAtACheckpointLosesNothing()
    {
        var cell = Pair();
        var log = Steps(cell, 1, 400, One(), Two(false));
        Assert.Equal(1, cell.JobOf(1)!.StepsDone);
        Assert.Equal(0, cell.JobOf(1)!.TurnsIntoStep);

        Step(cell, 401, One(false), Two(), log);

        Assert.Equal([(401u, new HandChange(1, 2, 2, 0))], log.Hands);
        Assert.Equal(1, cell.JobOf(2)!.StepsDone);
        Assert.Equal(1, cell.JobOf(2)!.TurnsIntoStep);
    }

    [Fact]
    public void TheHandThatFinishedAStepGoesOnWithTheNext()
    {
        // Member 2 works the casing alone, member 1 holds F from turn 300: when the casing ends, 2 goes on with the
        // lock and 1 waits, although its id is lower.
        var cell = Pair();
        var log = Steps(cell, 1, 299, One(false), Two());
        Steps(cell, 300, 450, One(), Two(), log);

        Assert.Equal([(400u, (2, 1, WorkWay.Fast, 0))], log.Finished);
        Assert.Empty(log.Hands);
        Assert.Equal(2, cell.SiloHand);
        Assert.True(cell.JobOf(2)!.Working);
        Assert.Equal(50, cell.JobOf(2)!.TurnsIntoStep);
        Assert.False(cell.JobOf(1)!.Working);
        Assert.Equal((byte)JobPause.OtherHand, cell.JobOf(1)!.Pause);
        Assert.True(cell.JobOf(1)!.OtherHand);
    }

    [Fact]
    public void AHandThatFinishedAStepKeepsTheNextWhileItCannotWork()
    {
        // Member 1 finishes the casing at 400; from 401 it walks to and fro within reach with F held while member 2
        // holds F: the lock waits for 1, and 2 does not take it.
        var cell = Pair();
        var log = Steps(cell, 1, 400, One(), Two(false));
        for (var turn = 401u; turn <= 420; turn++)
        {
            Step(cell, turn, One(x: AtX + (turn % 2 == 1 ? 30 : 0)), Two(), log);
            Assert.Equal((byte)JobPause.NotStill, cell.JobOf(1)!.Pause);
            Assert.Equal((byte)JobPause.OtherHand, cell.JobOf(2)!.Pause);
            Assert.False(cell.JobOf(2)!.Working);
        }

        Assert.Equal([(400u, (1, 1, WorkWay.Fast, 0))], log.Finished);
        Assert.Empty(log.Hands);
        Assert.Equal(1, cell.SiloHand);
        Assert.Equal(0, cell.JobOf(1)!.TurnsIntoStep);

        // Member 1 stands still again and goes on with the lock.
        Step(cell, 421, One(), Two(), log);
        Assert.Empty(log.Hands);
        Assert.Equal(1, cell.JobOf(1)!.TurnsIntoStep);
    }

    [Fact]
    public void TheSameHandGoesOnAfterAnyPause()
    {
        var cell = Pair();
        var log = Steps(cell, 1, 100, One(), Two(false));

        // It walks 20 m north, 30 cm a turn, with F held, waits there, and walks back.
        var turn = 101u;
        var z = 0;
        for (; z < 2000; z += 30, turn++)
        {
            Step(cell, turn, One(z: z + 30), Two(false), log);
        }

        z = 2010;
        Assert.False(Silo.InReach(AtX, z));
        for (var end = turn + 3000; turn < end; turn++)
        {
            Step(cell, turn, One(z: z), Two(false), log);
        }

        for (; z > 0; z -= 30, turn++)
        {
            Step(cell, turn, One(z: z - 30), Two(false), log);
        }

        Assert.Equal(100, cell.JobOf(1)!.TurnsIntoStep);
        Steps(cell, turn, turn + 9, One(), Two(false), log);

        Assert.Equal(110, cell.JobOf(1)!.TurnsIntoStep);
        Assert.Equal(1, cell.SiloHand);
        Assert.Empty(log.Hands);
    }

    [Fact]
    public void AHandOverAwayAndBackKeepsTheHalfStep()
    {
        var cell = Pair();
        Steps(cell, 1, 100, One(), Two(false));

        var away = new Cell { Silo = true };
        away.Adopt(cell.Release(1)!);
        Steps(cell, 101, 101, null, Two(false));
        var fresh = cell.JobOf(2)!;
        cell.Adopt(away.Release(1)!);
        var log = Steps(cell, 102, 111, One(), Two(false));

        Assert.True(fresh.OtherHand);
        Assert.Equal(1, cell.SiloHand);
        Assert.Equal(110, cell.JobOf(1)!.TurnsIntoStep);
        Assert.False(cell.JobOf(1)!.OtherHand);
        Assert.Empty(log.Hands);
    }

    [Fact]
    public void LeavingAndJoiningKeepsTheHalfStep()
    {
        var cell = Pair();
        Steps(cell, 1, 100, One(), Two(false));

        cell.Leave(1);
        cell.Join(1, new State(AtX, 0, 0), "abc");
        var log = Steps(cell, 101, 110, One(), Two(false));

        Assert.Equal(110, cell.JobOf(1)!.TurnsIntoStep);
        Assert.Equal(1, cell.SiloHand);
        Assert.Empty(log.Hands);
    }

    [Fact]
    public void ALeftHandsHalfStepIsDoneOverByAnother()
    {
        var cell = Pair();
        Steps(cell, 1, 100, One(), Two(false));

        cell.Leave(1);
        var log = Step(cell, 101, null, Two(press: 1));

        Assert.Equal([(101u, new HandChange(1, 2, 1, 100))], log.Hands);
        Assert.Equal(2, cell.SiloHand);
        Assert.Equal(1, cell.JobOf(2)!.TurnsIntoStep);
    }

    [Fact]
    public void AnArrivingMemberIsToldTheStepsDone()
    {
        var cell = Pair();
        Steps(cell, 1, 710, One(), Two(false));

        cell.Join(3, new State(AtX, 0, 0), "abc");
        var first = cell.JobOf(3);
        cell.Update(3, PlayerState.Of(711, new State(AtX, 0, 0), false, false, (byte)WorkWay.Fast));
        var log = Step(cell, 711, One(), Two(false));

        Assert.Equal(new JobNow(2, 10, false, (byte)JobPause.None, (byte)WorkWay.Safe, Silo.Ore, OtherHand: true), first);
        Assert.Equal((byte)WorkWay.Fast, log.To(3).Single().Way);
        Assert.Equal((byte)WorkWay.Fast, cell.JobOf(3)!.Way);
    }

    [Fact]
    public void TheWayIsTheHands()
    {
        var cell = Pair();
        var log = Steps(cell, 1, 200, One(), Two(way: WorkWay.Quiet));

        Assert.Equal(200, cell.JobOf(1)!.TurnsIntoStep);
        Assert.Equal((byte)WorkWay.Fast, cell.JobOf(1)!.Way);
        Assert.Equal((byte)WorkWay.Quiet, cell.JobOf(2)!.Way);

        Steps(cell, 201, 400, One(), Two(way: WorkWay.Quiet), log);
        Assert.Equal([(400u, (1, 1, WorkWay.Fast, 0))], log.Finished);
        Step(cell, 401, One(false), Two(way: WorkWay.Quiet), log);

        Assert.Equal([(401u, new HandChange(1, 2, 2, 0))], log.Hands);
        Assert.Equal((byte)WorkWay.Quiet, cell.JobOf(2)!.Way);
        Assert.Equal((byte)WorkWay.Fast, cell.JobOf(1)!.Way);

        // The lock done quiet takes 1650 turns: the silo is quiet.
        Steps(cell, 402, 2050, One(false), Two(way: WorkWay.Quiet), log);
        Assert.Equal([(400u, (1, 1, WorkWay.Fast, 0)), (2050u, (2, 2, WorkWay.Quiet, 0))], log.Finished);
    }

    [Fact]
    public void TheVesselIsPaidOnce()
    {
        var cell = Pair();
        var log = Steps(cell, 1, 700, One(), Two(false));
        Steps(cell, 701, 1200, One(false), Two(), log);

        Assert.Equal(
            [(400u, (1, 1, WorkWay.Fast, 0)), (700u, (1, 2, WorkWay.Fast, 0)), (1000u, (2, 3, WorkWay.Fast, 100)), (1200u, (2, 4, WorkWay.Fast, 0))],
            log.Finished);
        Assert.Equal(900, cell.SiloOre);
        Assert.Equal([ThingBookings.LoseOre(3, 100)], log.Losses);
        Assert.Equal(900, cell.JobOf(1)!.Ore);
        Assert.Equal(900, cell.JobOf(2)!.Ore);
    }

    // Member 1 works the lock fast with the torch in its tool hand; member 2, at twoZ, has put the breaching tool in its
    // own, and does not hold F. The lock of a 1 mm casing counts from turn 550 to 650.
    private static (Cell Cell, Log Log) Watching(int twoZ)
    {
        var cell = Pair(disturbs: true, numbers: new SiloNumbers(30, 1), things: true, twoZ: twoZ);
        var log = Step(cell, 1, One(), Two(false, z: twoZ));
        PickUp(cell, 1, Torch, 1);
        PickUp(cell, 2, Tool, 1);
        Step(cell, 2, One(), Two(false, z: twoZ), log);
        Assert.Equal(ThingRefusal.None, cell.TryPlace(1, Torch, (byte)GearPlace.Tool, 2));
        Assert.Equal(ThingRefusal.None, cell.TryPlace(2, Tool, (byte)GearPlace.Tool, 2));
        Steps(cell, 3, 600, One(), Two(false, z: twoZ), log);
        Assert.Equal(GearPlace.Tool, cell.PlaceOf(1, Torch));
        Assert.Equal(GearPlace.Tool, cell.PlaceOf(2, Tool));
        Assert.Equal([(550u, (1, 2, WorkWay.Fast, DisturbanceKind.LockCountdown, DisturbanceChange.Came))], log.Disturbed);
        return (cell, log);
    }

    [Fact]
    public void AnotherMemberMayAnswer()
    {
        var (cell, log) = Watching(TwoZ);

        var press = cell.TryUseAbility(2, Tool, 1);
        Step(cell, 601, One(), Two(false), log);
        var one = log.Sent.Single(s => s.Turn == 601 && s.PlayerId == 1).Message;
        var two = log.Sent.Single(s => s.Turn == 601 && s.PlayerId == 2).Message;
        Steps(cell, 602, 700, One(), Two(false), log);

        Assert.Equal(new AbilityPress(ThingRefusal.None, ThingKind.Tool, ToolAbility.FreezeTheCounter, DisturbanceKind.LockCountdown, true), press);
        Assert.Equal((byte)DisturbancePhase.Answered, one.DisturbancePhase);
        Assert.Equal((byte)DisturbancePhase.Answered, two.DisturbancePhase);
        Assert.Equal((byte)DisturbanceKind.LockCountdown, two.Disturbance);
        Assert.Single(log.Disturbed);
        Assert.DoesNotContain(log.Sent, s => s.Message.Alarm);

        // Member 2 out of reach: its press is heard, but answers nothing, and the lock goes off.
        const int far = -1000;
        Assert.False(Silo.InReach(AtX, far));
        var (farCell, farLog) = Watching(far);

        var farPress = farCell.TryUseAbility(2, Tool, 1);
        Steps(farCell, 601, 700, One(), Two(false, z: far), farLog);

        Assert.Equal(new AbilityPress(ThingRefusal.None, ThingKind.Tool, ToolAbility.FreezeTheCounter, DisturbanceKind.LockCountdown, false), farPress);
        Assert.Equal((650u, (1, 2, WorkWay.Fast, DisturbanceKind.LockCountdown, DisturbanceChange.WentOff)), farLog.Disturbed[^1]);
    }

    [Fact]
    public void TheAlarmIsTheWorkers()
    {
        var cell = Pair(disturbs: true, numbers: new SiloNumbers(30, 1));
        var log = Steps(cell, 1, 400, One(), Two(false));
        Steps(cell, 401, 700, One(false), Two(), log);

        Assert.Equal(
            [
                (550u, (2, 2, WorkWay.Fast, DisturbanceKind.LockCountdown, DisturbanceChange.Came)),
                (650u, (2, 2, WorkWay.Fast, DisturbanceKind.LockCountdown, DisturbanceChange.WentOff)),
            ],
            log.Disturbed);
        Assert.True(cell.JobOf(2)!.Alarm);
        Assert.False(cell.JobOf(1)!.Alarm);
        Assert.Equal(Disturbances.AlarmSound, YouOf(log.LastTick, 2).Signature!.Value.Sound);
        Assert.NotEqual(Disturbances.AlarmSound, YouOf(log.LastTick, 1).Signature!.Value.Sound);
    }

    [Fact]
    public void AStepDoneOverMeetsItsDisturbanceAgain()
    {
        var cell = Pair(disturbs: true);
        var log = Steps(cell, 1, 120, One(), Two(false));
        Assert.Equal([(100u, (1, 1, WorkWay.Fast, DisturbanceKind.CasingBinds, DisturbanceChange.Came))], log.Disturbed);

        Steps(cell, 121, 220, One(false), Two(press: 1), log);

        Assert.Equal([(121u, new HandChange(1, 2, 1, 120))], log.Hands);
        Assert.Equal(
            [
                (100u, (1, 1, WorkWay.Fast, DisturbanceKind.CasingBinds, DisturbanceChange.Came)),
                (220u, (2, 1, WorkWay.Fast, DisturbanceKind.CasingBinds, DisturbanceChange.Came)),
            ],
            log.Disturbed);
    }

    [Fact]
    public void TwoCellsShareTheSiloAlike()
    {
        var cells = new[] { Pair(disturbs: true), Pair(disturbs: true) };
        var logs = new[] { new Log(), new Log() };
        for (var i = 0; i < 2; i++)
        {
            Steps(cells[i], 1, 250, One(), Two(way: WorkWay.Quiet), logs[i]);
            Steps(cells[i], 251, 300, One(false), Two(way: WorkWay.Quiet, press: 1), logs[i]);
            Steps(cells[i], 301, 400, One(), Two(false), logs[i]);
            Steps(cells[i], 401, 2000, One(), Two(), logs[i]);
        }

        Assert.NotEmpty(logs[0].Hands);
        Assert.NotEmpty(logs[0].Finished);
        Assert.Equal(logs[0].Sent, logs[1].Sent);
        Assert.Equal(logs[0].Finished, logs[1].Finished);
        Assert.Equal(logs[0].Hands, logs[1].Hands);
    }
}
