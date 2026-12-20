using Gametest.Logic;
using Gametest.Logic.Work;
using Gametest.Rules.Protocol;

namespace Gametest.Rules.Tests;

// A member holding work within reach of the silo, standing still, counts one turn of the current step each server
// turn; the cell tells it its job when the step, the working or the pause changes, and the buoy hears the step.
public class CellWorkTests
{
    private const int AtX = Silo.XCm;

    private static readonly JobNow Fresh = new(0, 0, false, (byte)JobPause.None);

    private static Cell Working(bool silo = true) => Working(out _, silo);

    private static Cell Working(out Welcome welcome, bool silo = true)
    {
        var cell = new Cell { Silo = silo };
        welcome = cell.Join(1, new State(AtX, 0, 0), "abc");
        return cell;
    }

    // One server turn: member 1's state with the work as asked, the work, and the tick.
    private static (IReadOnlyList<(int PlayerId, JobNow Message)> Sent, IReadOnlyList<(int PlayerId, WorldState Message)> Tick) Step(
        Cell cell, uint turn, bool working = true, int x = AtX, int z = 0, bool update = true, byte way = (byte)WorkWay.Fast)
    {
        if (update)
        {
            cell.Update(1, PlayerState.Of(turn, new State(x, z, 0), false, working, way));
        }

        var sent = cell.Work(turn);
        return (sent, cell.Tick(turn));
    }

    // Steps from one turn to another, both included; returns every message sent to member 1, in order.
    private static List<JobNow> Steps(
        Cell cell, uint from, uint to, bool working = true, int x = AtX, int z = 0, byte way = (byte)WorkWay.Fast)
    {
        List<JobNow> sent = [];
        for (var turn = from; turn <= to; turn++)
        {
            sent.AddRange(Step(cell, turn, working, x, z, way: way).Sent.Where(s => s.PlayerId == 1).Select(s => s.Message));
        }

        return sent;
    }

    private static JobNow Job(
        int stepsDone, int turnsIntoStep, bool working, JobPause pause = JobPause.None, WorkWay way = WorkWay.Fast) =>
        new((byte)stepsDone, turnsIntoStep, working, (byte)pause, (byte)way);

    private static You YouOf(IReadOnlyList<(int PlayerId, WorldState Message)> tick) =>
        tick.Single(t => t.PlayerId == 1).Message.You!;

    private static byte BuoyHears(IReadOnlyList<(int PlayerId, WorldState Message)> tick) =>
        YouOf(tick).Sensors!.Single(n => n.SensorId == Buoy.Test.Id).Channels;

    [Fact]
    public void TheWorkIsHeardForTenTurns()
    {
        Assert.Equal(10u, Cell.WorkHeardTurns);
    }

    [Fact]
    public void HoldingWorkInReachCountsTheCasing()
    {
        var cell = Working();

        var first = Step(cell, 1).Sent;
        Steps(cell, 2, 10);

        Assert.Equal([(1, Job(0, 1, true))], first);
        Assert.Equal(Job(0, 10, true), cell.JobOf(1));
    }

    [Fact]
    public void LettingGoKeepsTheStepWhereItWas()
    {
        var cell = Working();
        Steps(cell, 1, 100);

        var letGo = Steps(cell, 101, 150, working: false);
        Steps(cell, 151, 160);

        Assert.Equal([Job(0, 100, false)], letGo);
        Assert.Equal(110, cell.JobOf(1)!.TurnsIntoStep);
    }

    [Fact]
    public void TheFourStepsFollowInOrder()
    {
        var cell = Working();
        List<(uint Turn, JobNow Message)> sent = [];
        List<(uint Turn, int Step)> finished = [];
        for (var turn = 1u; turn <= 1200; turn++)
        {
            sent.AddRange(Step(cell, turn).Sent.Select(s => (turn, s.Message)));
            finished.AddRange(cell.Finished.Select(f => { Assert.Equal(1, f.PlayerId); return (turn, f.Step); }));
        }

        Assert.Equal([(400u, 1), (700u, 2), (1000u, 3), (1200u, 4)], finished);
        Assert.Equal(
            [(1u, Job(0, 1, true)), (400u, Job(1, 0, true)), (700u, Job(2, 0, true)), (1000u, Job(3, 0, true)), (1200u, Job(4, 0, false))],
            sent);
        Assert.Equal(Job(4, 0, false), cell.JobOf(1));
    }

    [Fact]
    public void FinishedNamesOnlyTheLastCountingCall()
    {
        var cell = Working();
        Steps(cell, 1, 400);
        Assert.Equal([(1, 1, WorkWay.Fast)], cell.Finished);

        Steps(cell, 401, 401);

        Assert.Empty(cell.Finished);
    }

    [Fact]
    public void ASecondWorkOfTheSameTurnFinishesNothing()
    {
        var cell = Working();
        Steps(cell, 1, 400);
        Assert.Equal([(1, 1, WorkWay.Fast)], cell.Finished);

        Assert.Empty(cell.Work(400));

        Assert.Empty(cell.Finished);
    }

    [Fact]
    public void OutOfReachPausesAndSaysSo()
    {
        var cell = new Cell { Silo = true };
        cell.Join(1, new State(AtX, 500, 0), "abc");

        var sent = Steps(cell, 1, 20, z: 500);

        Assert.Equal([Job(0, 0, false, JobPause.OutOfReach)], sent);
        Assert.Equal(Job(0, 0, false, JobPause.OutOfReach), cell.JobOf(1));
    }

    [Fact]
    public void WalkingPausesAndSaysSo()
    {
        var cell = Working();
        Steps(cell, 1, 10);

        // 30 cm a client turn at 15 a second is 450 cm/s: a walk.
        Assert.Equal(Pace.Walk, Paces.FromSpeed(Cell.SpeedCmPerSecond(new State(0, 0, 0), new State(30, 0, 0), 1)));
        List<JobNow> walking = [];
        for (var turn = 11u; turn <= 15; turn++)
        {
            walking.AddRange(Step(cell, turn, x: AtX + ((int)(turn - 10) * 30)).Sent.Select(s => s.Message));
        }

        var still = Steps(cell, 16, 16, x: AtX + 150);

        Assert.Equal([Job(0, 10, false, JobPause.NotStill)], walking);
        Assert.Equal([Job(0, 11, true)], still);
    }

    [Fact]
    public void AStateNotHeardForTenTurnsStopsTheWork()
    {
        var cell = Working();
        Steps(cell, 1, 20);

        List<(uint Turn, JobNow Message)> sent = [];
        for (var turn = 21u; turn <= 40; turn++)
        {
            sent.AddRange(Step(cell, turn, update: false).Sent.Select(s => (turn, s.Message)));
        }

        // Turns 21 to 30 are the ten turns a held wish is heard for; from the eleventh nothing counts.
        Assert.Equal([(31u, Job(0, 30, false))], sent);
        Assert.Equal(Job(0, 30, false), cell.JobOf(1));
    }

    [Fact]
    public void ADownedPlayerDoesNotWork()
    {
        var cell = new Cell { Silo = true };
        cell.Join(1, new State(AtX, 0, 0), "abc");
        cell.Join(2, new State(AtX + 2000, 0, 0), "abc");
        Assert.Equal(1, cell.Mark(2));
        uint turn = 1;
        var x = AtX;
        for (; turn <= 200; turn++)
        {
            x += turn == 2 ? 53 : 0;
            Step(cell, turn, x: x);
        }

        // Shots until one downs it; the hit lands at the shot, so nothing is stepped between the downing and the check.
        for (var shot = 0; ; shot++)
        {
            Assert.True(shot < 5);
            var fired = cell.Fire(2);
            Assert.NotNull(fired);
            if (fired.Condition!.Value.Body == BodyState.Downed)
            {
                break;
            }

            for (var end = turn + 30; turn < end; turn++)
            {
                Step(cell, turn, x: x);
            }
        }

        // It worked up to the turn it fell, and its held wish is still heard for ten turns: the body alone stops it.
        var before = cell.JobOf(1)!;
        Assert.True(before.Working);
        var sent = Steps(cell, turn, turn + 4, x: x);

        Assert.Equal([Job(before.StepsDone, before.TurnsIntoStep, false)], sent);
        Assert.Equal(before.TurnsIntoStep, cell.JobOf(1)!.TurnsIntoStep);
    }

    [Fact]
    public void TheWorkIsCountedOncePerTurn()
    {
        var cell = Working();
        cell.Update(1, PlayerState.Of(5, new State(AtX, 0, 0), false, true, (byte)WorkWay.Fast));

        var first = cell.Work(5);
        var second = cell.Work(5);

        Assert.Equal(1, cell.JobOf(1)!.TurnsIntoStep);
        Assert.Equal([(1, Job(0, 1, true))], first);
        Assert.Empty(second);
    }

    [Fact]
    public void ACellWithoutTheSiloNeverWorks()
    {
        var cell = Working(out var welcome, silo: false);

        var sent = Steps(cell, 1, 50);

        Assert.False(welcome.Silo);
        Assert.Empty(sent);
        Assert.Equal(Fresh, cell.JobOf(1));
        Assert.Empty(cell.Finished);
    }

    [Fact]
    public void TheWelcomeSaysTheSiloStands()
    {
        Working(out var welcome);

        Assert.True(welcome.Silo);
    }

    [Fact]
    public void TheBuoyHearsTheCasingAndNotTheLock()
    {
        var cell = Working();
        Steps(cell, 1, 9);

        var casing = Step(cell, 10).Tick;
        Steps(cell, 11, 429);
        var lockStep = Step(cell, 430).Tick;

        Assert.Equal((byte)Channels.Sound, BuoyHears(casing));
        Assert.Equal(150, YouOf(casing).Signature!.Value.Sound);
        Assert.Equal((byte)Channels.None, BuoyHears(lockStep));
        Assert.Equal(20, YouOf(lockStep).Signature!.Value.Sound);
    }

    [Fact]
    public void TheLiftIsFeltNotHeard()
    {
        var cell = Working();
        Steps(cell, 1, 1099);

        var lift = Step(cell, 1100).Tick;

        Assert.Equal((byte)Channels.Vibration, BuoyHears(lift));
        Assert.Equal(60, YouOf(lift).Signature!.Value.Sound);
        Assert.Equal(120, YouOf(lift).Signature!.Value.Vibration);
    }

    [Fact]
    public void NotWorkingTheBuoyHearsOnlyTheFeet()
    {
        var cell = Working();
        Steps(cell, 1, 10);
        Steps(cell, 11, 39, working: false);

        var tick = Step(cell, 40, working: false).Tick;

        Assert.Equal((byte)Channels.None, BuoyHears(tick));
        Assert.Equal(0, YouOf(tick).Signature!.Value.Sound);
    }

    [Fact]
    public void AfterTheLastStepTheBuoyHearsOnlyTheFeet()
    {
        var cell = Working();
        Steps(cell, 1, 1200);

        var after = Steps(cell, 1201, 1229);
        var tick = Step(cell, 1230).Tick;

        Assert.Empty(after);
        Assert.Equal((byte)Channels.None, BuoyHears(tick));
        Assert.Equal(0, YouOf(tick).Signature!.Value.Sound);
        Assert.Equal(Job(4, 0, false), cell.JobOf(1));
    }

    [Fact]
    public void TheSecondPlayerHasItsOwnJob()
    {
        var cell = Working();
        cell.Join(2, new State(AtX, -100, 0), "abc");
        Steps(cell, 1, 100);

        Assert.Equal(Job(0, 100, true), cell.JobOf(1));
        Assert.Equal(Fresh, cell.JobOf(2));

        for (var turn = 101u; turn <= 110; turn++)
        {
            cell.Update(2, PlayerState.Of(turn, new State(AtX, -100, 0), false, true, (byte)WorkWay.Fast));
            Step(cell, turn);
        }

        Assert.Equal(Job(0, 110, true), cell.JobOf(1));
        Assert.Equal(Job(0, 10, true), cell.JobOf(2));
    }

    [Fact]
    public void AnAdoptedPlayerStartsAFreshJob()
    {
        var cell = Working();
        Steps(cell, 1, 100);

        var handOver = cell.Release(1)!;
        var other = new Cell { Silo = true };
        other.Adopt(handOver);

        Assert.Null(cell.JobOf(1));
        Assert.Equal(Fresh, other.JobOf(1));
    }

    [Fact]
    public void TheWayIsChosenBeforeWorking()
    {
        var cell = Working();

        var first = Step(cell, 1, working: false, way: (byte)WorkWay.Quiet).Sent;
        Steps(cell, 2, 11, way: (byte)WorkWay.Quiet);

        Assert.Equal([(1, Job(0, 0, false, way: WorkWay.Quiet))], first);
        Assert.Equal(Job(0, 10, true, way: WorkWay.Quiet), cell.JobOf(1));
    }

    [Fact]
    public void AJobWorkedWithoutChoosingIsSafe()
    {
        var cell = Working();
        List<(uint Turn, int PlayerId, int Step, WorkWay Way)> finished = [];
        for (var turn = 1u; turn <= 1200; turn++)
        {
            Step(cell, turn, way: (byte)WorkWay.Safe);
            finished.AddRange(cell.Finished.Select(f => (turn, f.PlayerId, f.Step, f.Way)));
        }

        Assert.Equal(1, cell.JobOf(1)!.StepsDone);
        Assert.Equal([(1200u, 1, 1, WorkWay.Safe)], finished);
    }

    [Fact]
    public void QuietTakesElevenMinutes()
    {
        var cell = Working();
        List<(uint Turn, int StepsDone)> done = [];
        List<(int Step, WorkWay Way)> finished = [];
        var last = 0;
        for (var turn = 1u; turn <= 6600; turn++)
        {
            var sent = Step(cell, turn, way: (byte)WorkWay.Quiet).Sent;
            foreach (var (_, message) in sent.Where(s => s.Message.StepsDone != last))
            {
                last = message.StepsDone;
                done.Add((turn, last));
            }

            finished.AddRange(cell.Finished.Select(f => (f.Step, f.Way)));
        }

        Assert.Equal([(2200u, 1), (3850u, 2), (5500u, 3), (6600u, 4)], done);
        Assert.Equal([(1, WorkWay.Quiet), (2, WorkWay.Quiet), (3, WorkWay.Quiet), (4, WorkWay.Quiet)], finished);
    }

    [Fact]
    public void FastFinishesTheCasingInFortySeconds()
    {
        var cell = Working();
        Steps(cell, 1, 400);

        Assert.Equal([(1, 1, WorkWay.Fast)], cell.Finished);
    }

    [Fact]
    public void ChangingTheWayMidStepKeepsTheShare()
    {
        var cell = Working();
        Steps(cell, 1, 220, way: (byte)WorkWay.Quiet);
        Assert.Equal(220, cell.JobOf(1)!.TurnsIntoStep);

        var change = Step(cell, 221, way: (byte)WorkWay.Fast).Sent;
        Step(cell, 222, way: (byte)WorkWay.Quiet);

        // 220 of 2200 is 40 of 400, and the change's turn counts one more; 41 of 400 is 225.5 of 2200, kept as 225.
        Assert.Equal([(1, Job(0, 41, true, way: WorkWay.Fast))], change);
        Assert.Equal(Job(0, 226, true, way: WorkWay.Quiet), cell.JobOf(1));
    }

    [Fact]
    public void AWayThatIsNotAWayIsIgnored()
    {
        var cell = Working();
        Steps(cell, 1, 10);

        var three = Steps(cell, 11, 15, way: 3);
        var most = Steps(cell, 16, 20, way: 127);

        Assert.Empty(three);
        Assert.Empty(most);
        Assert.Equal(Job(0, 20, true), cell.JobOf(1));
    }

    [Fact]
    public void TheWayHoldsForTheNextSteps()
    {
        var cell = Working();
        Steps(cell, 1, 400);

        Steps(cell, 401, 700);

        Assert.Equal(2, cell.JobOf(1)!.StepsDone);
        Assert.Equal(WorkWay.Fast, (WorkWay)cell.JobOf(1)!.Way);
    }

    [Theory]
    [InlineData(WorkWay.Fast, Channels.Sound, 150)]
    [InlineData(WorkWay.Quiet, Channels.None, 20)]
    [InlineData(WorkWay.Safe, Channels.None, 60)]
    public void FastIsHeardAtTheBuoyAndQuietIsNot(WorkWay way, Channels heard, int sound)
    {
        var cell = Working();
        Steps(cell, 1, 9, way: (byte)way);

        var casing = Step(cell, 10, way: (byte)way).Tick;

        Assert.Equal((byte)heard, BuoyHears(casing));
        Assert.Equal(sound, YouOf(casing).Signature!.Value.Sound);
    }

    [Fact]
    public void ChangingToQuietSilencesTheBuoy()
    {
        var cell = Working();
        Steps(cell, 1, 29);
        var fast = Step(cell, 30).Tick;

        Steps(cell, 31, 59, way: (byte)WorkWay.Quiet);
        var quiet = Step(cell, 60, way: (byte)WorkWay.Quiet).Tick;

        Assert.True(30 > SenseMemory.MemoryTurns);
        Assert.Equal((byte)Channels.Sound, BuoyHears(fast));
        Assert.Equal((byte)Channels.None, BuoyHears(quiet));
        Assert.Equal(20, YouOf(quiet).Signature!.Value.Sound);
    }

    [Fact]
    public void AnAdoptedPlayerStartsSafe()
    {
        var cell = Working();
        Steps(cell, 1, 100);
        Assert.Equal(WorkWay.Fast, (WorkWay)cell.JobOf(1)!.Way);

        var handOver = cell.Release(1)!;
        var other = new Cell { Silo = true };
        other.Adopt(handOver);
        other.Work(1);
        var before = other.JobOf(1)!.Way;
        other.Update(1, PlayerState.Of(101, new State(AtX, 0, 0), false, false, (byte)WorkWay.Fast));
        other.Work(2);

        Assert.Equal(WorkWay.Safe, (WorkWay)before);
        Assert.Equal(WorkWay.Fast, (WorkWay)other.JobOf(1)!.Way);
    }

    [Fact]
    public void ANonMemberIsIgnored()
    {
        var cell = Working();
        cell.Update(9, PlayerState.Of(1, new State(AtX, 0, 0), false, true, 0));

        var sent = Step(cell, 1).Sent;

        Assert.Null(cell.JobOf(9));
        Assert.Equal([1], sent.Select(s => s.PlayerId));
    }
}
