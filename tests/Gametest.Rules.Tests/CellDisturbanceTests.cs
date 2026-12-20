using Gametest.Logic;
using Gametest.Logic.Ledger;
using Gametest.Logic.Things;
using Gametest.Logic.Work;
using Gametest.Rules.Protocol;

namespace Gametest.Rules.Tests;

// A cell that watches disturbances: the lock of the second step counts toward an alarm half way through the step,
// Freeze the Counter answers it within reach, and unanswered the alarm sounds in the worker's signature for 60 s.
// Member 1 works fast from turn 1, so step 2 runs turns 401 to 700. The lock's tests take a 1 mm casing wall, which
// does not bind; the casing's tests take the silo's own 12 mm, whose casing binds a quarter into step 1.
public class CellDisturbanceTests
{
    private const int AtX = Silo.XCm;
    private const int Tool = 5;
    private const int Torch = 7;

    private static readonly (int PlayerId, int Step, WorkWay Way, DisturbanceKind Kind, DisturbanceChange Change) LockCame =
        (1, 2, WorkWay.Fast, DisturbanceKind.LockCountdown, DisturbanceChange.Came);

    private static readonly (int PlayerId, int Step, WorkWay Way, DisturbanceKind Kind, DisturbanceChange Change) LockWentOff =
        (1, 2, WorkWay.Fast, DisturbanceKind.LockCountdown, DisturbanceChange.WentOff);

    private static readonly (int PlayerId, int Step, WorkWay Way, DisturbanceKind Kind, DisturbanceChange Change) CasingCame =
        (1, 1, WorkWay.Fast, DisturbanceKind.CasingBinds, DisturbanceChange.Came);

    private static readonly (int PlayerId, int Step, WorkWay Way, DisturbanceKind Kind, DisturbanceChange Change) CasingWentOff =
        (1, 1, WorkWay.Fast, DisturbanceKind.CasingBinds, DisturbanceChange.WentOff);

    private static Cell Disturbing(bool disturbs = true, SiloNumbers? numbers = null, bool things = false)
    {
        var cell = new Cell
        {
            Silo = true,
            Disturbs = disturbs,
            SiloNumbers = numbers ?? new SiloNumbers(30, 1),
            GroundThings = things
                ? [(Tool, AtX + 100, 0, GearThings.TestTool), (Torch, AtX + 100, 0, GearThings.CuttingTorch)]
                : [],
        };
        cell.Join(1, new State(AtX, 0, 0), "abc");
        if (things)
        {
            cell.TakeThings(new ThingsReply([]), 0);
        }

        return cell;
    }

    // What one or more turns did: the messages to member 1 and the cell's disturbance changes, each with its turn.
    private sealed class Log
    {
        public List<(uint Turn, JobNow Message)> Sent { get; } = [];

        public List<(uint Turn, (int PlayerId, int Step, WorkWay Way, DisturbanceKind Kind, DisturbanceChange Change) Change)> Disturbed { get; } = [];

        public IReadOnlyList<(int PlayerId, WorldState Message)> LastTick { get; set; } = [];

        public JobNow SentAt(uint turn) => Sent.Single(s => s.Turn == turn).Message;
    }

    // One server turn: member 1's state with the work as asked, the work, the tick and the moves that end.
    private static void Step(
        Cell cell, uint turn, Log log, bool working = true, int x = AtX, int z = 0, byte way = (byte)WorkWay.Fast)
    {
        cell.Update(1, PlayerState.Of(turn, new State(x, z, 0), false, working, way));
        log.Sent.AddRange(cell.Work(turn).Where(s => s.PlayerId == 1).Select(s => (turn, s.Message)));
        log.Disturbed.AddRange(cell.Disturbed.Select(d => (turn, d)));
        log.LastTick = cell.Tick(turn);
        cell.FinishMoves(turn);
    }

    // Steps from one turn to another, both included.
    private static Log Steps(
        Cell cell, uint from, uint to, Log? log = null, bool working = true, int x = AtX, int z = 0, byte way = (byte)WorkWay.Fast)
    {
        log ??= new Log();
        for (var turn = from; turn <= to; turn++)
        {
            Step(cell, turn, log, working, x, z, way);
        }

        return log;
    }

    private static JobNow Job(
        int stepsDone, int turnsIntoStep, bool working, DisturbancePhase phase = DisturbancePhase.Ahead,
        DisturbanceKind kind = DisturbanceKind.None, bool alarm = false, WorkWay way = WorkWay.Fast, int ore = Silo.Ore) =>
        new((byte)stepsDone, turnsIntoStep, working, (byte)JobPause.None, (byte)way, ore, (byte)kind, (byte)phase, alarm);

    private static You YouOf(IReadOnlyList<(int PlayerId, WorldState Message)> tick) =>
        tick.Single(t => t.PlayerId == 1).Message.You!;

    private static byte Hears(IReadOnlyList<(int PlayerId, WorldState Message)> tick, Sensor buoy) =>
        YouOf(tick).Sensors!.Single(n => n.SensorId == buoy.Id).Channels;

    // A disturbing cell whose member 1 has picked up the thing at turn 1 and put it in its tool hand from turn 2,
    // working fast all the while; returns the cell after turn until.
    private static Cell InHand(int thing, Log log, uint until = 400, SiloNumbers? numbers = null)
    {
        var cell = Disturbing(numbers: numbers, things: true);
        Step(cell, 1, log);
        var action = cell.TryPickUp(1, thing, 1);
        Assert.Equal(ThingRefusal.None, action.Refusal);
        cell.Settle(action.Booking!.Key, BookOutcome.Booked, 1);
        Step(cell, 2, log);
        Assert.Equal(ThingRefusal.None, cell.TryPlace(1, thing, (byte)GearPlace.Tool, 2));
        Steps(cell, 3, until, log);
        Assert.Equal(GearPlace.Tool, cell.PlaceOf(1, thing));
        return cell;
    }

    [Fact]
    public void TheLockCountsAtHalfTheStep()
    {
        var cell = Disturbing();
        var log = Steps(cell, 1, 549);
        Assert.Empty(log.Disturbed);
        Assert.Empty(cell.Disturbed);

        Steps(cell, 550, 550, log);

        Assert.Equal([LockCame], cell.Disturbed);
        Assert.Equal(Job(1, 150, true, DisturbancePhase.Counting, DisturbanceKind.LockCountdown), log.SentAt(550));
        Assert.DoesNotContain(log.Sent, s => s.Turn == 549);
    }

    [Fact]
    public void UnansweredTheAlarmGoesOff()
    {
        var cell = Disturbing();
        var log = Steps(cell, 1, 699);
        Assert.Equal([(550u, LockCame), (650u, LockWentOff)], log.Disturbed);
        Assert.Equal(Job(1, 250, true, DisturbancePhase.WentOff, DisturbanceKind.LockCountdown, alarm: true), log.SentAt(650));

        Steps(cell, 700, 700, log);
        Assert.Equal(1000, YouOf(log.LastTick).Signature!.Value.Sound);
        Assert.Equal((byte)Channels.Sound, Hears(log.LastTick, Buoy.Test));
        Assert.Equal((byte)Channels.None, Hears(log.LastTick, Buoy.Ridge));

        Steps(cell, 701, 1249, log);
        Assert.Equal(1000, YouOf(log.LastTick).Signature!.Value.Sound);
        Assert.True(cell.JobOf(1)!.Alarm);

        Steps(cell, 1250, 1250, log);
        Assert.False(log.SentAt(1250).Alarm);
        Assert.Equal(Job(4, 0, false, ore: 900), log.SentAt(1250));
        Assert.Equal(0, YouOf(log.LastTick).Signature!.Value.Sound);
    }

    [Fact]
    public void TheStepGoesOnUnderTheAlarm()
    {
        var cell = Disturbing();
        List<(uint Turn, int Step, int OreLost)> finished = [];
        var log = new Log();
        for (var turn = 1u; turn <= 1000; turn++)
        {
            Step(cell, turn, log);
            finished.AddRange(cell.Finished.Select(f => (turn, f.Step, f.OreLost)));
        }

        Assert.Equal([(400u, 1, 0), (700u, 2, 0), (1000u, 3, 100)], finished);
    }

    [Fact]
    public void FreezeTheCounterAnswers()
    {
        var log = new Log();
        var cell = InHand(Tool, log);
        Steps(cell, 401, 600, log);

        var press = cell.TryUseAbility(1, Tool, 1);
        Steps(cell, 601, 1300, log);

        Assert.Equal(new AbilityPress(ThingRefusal.None, ThingKind.Tool, ToolAbility.FreezeTheCounter, DisturbanceKind.LockCountdown, true), press);
        Assert.Equal(Job(1, 201, true, DisturbancePhase.Answered, DisturbanceKind.LockCountdown), log.SentAt(601));
        Assert.Equal([(550u, LockCame)], log.Disturbed);
        Assert.DoesNotContain(log.Sent, s => s.Turn == 650);
        Assert.DoesNotContain(log.Sent, s => s.Message.Alarm);
    }

    [Fact]
    public void AnAnsweredLockSoundsAsTheLock()
    {
        var log = new Log();
        var cell = InHand(Tool, log);
        Steps(cell, 401, 600, log);
        Assert.True(cell.TryUseAbility(1, Tool, 1)!.Value.Answered);

        Steps(cell, 601, 650, log);
        Assert.Equal(20, YouOf(log.LastTick).Signature!.Value.Sound);
        Steps(cell, 651, 695, log);
        Assert.Equal(20, YouOf(log.LastTick).Signature!.Value.Sound);
    }

    [Theory]
    [InlineData(Tool, 2, ToolAbility.ReadTheLock, ThingKind.Tool)]
    [InlineData(Torch, 1, ToolAbility.CoolTheCut, ThingKind.Torch)]
    public void OnlyFreezeTheCounterAnswersTheLock(int thing, byte slot, ToolAbility ability, ThingKind tool)
    {
        var log = new Log();
        var cell = InHand(thing, log);
        Steps(cell, 401, 600, log);

        var press = cell.TryUseAbility(1, thing, slot);
        Steps(cell, 601, 700, log);

        Assert.Equal(new AbilityPress(ThingRefusal.None, tool, ability, DisturbanceKind.LockCountdown, false), press);
        Assert.Equal([(550u, LockCame), (650u, LockWentOff)], log.Disturbed);
        Assert.True(log.SentAt(650).Alarm);
    }

    [Fact]
    public void APressBeforeItStartsIsNoAnswer()
    {
        var log = new Log();
        var cell = InHand(Tool, log);
        Steps(cell, 401, 500, log);

        var press = cell.TryUseAbility(1, Tool, 1);
        Steps(cell, 501, 700, log);

        Assert.Equal(new AbilityPress(ThingRefusal.None, ThingKind.Tool, ToolAbility.FreezeTheCounter), press);
        Assert.Equal([(550u, LockCame), (650u, LockWentOff)], log.Disturbed);
    }

    [Fact]
    public void ARefusedPressNeverAnswers()
    {
        var log = new Log();
        var cell = InHand(Tool, log);
        Steps(cell, 401, 600, log);

        var press = cell.TryUseAbility(1, Tool, 3);
        Steps(cell, 601, 700, log);

        Assert.Equal(new AbilityPress(ThingRefusal.NoSuchAbility, ThingKind.Crate, ToolAbility.None), press);
        Assert.Equal([(550u, LockCame), (650u, LockWentOff)], log.Disturbed);
    }

    [Fact]
    public void OutOfReachIsNoAnswer()
    {
        var log = new Log();
        var cell = InHand(Tool, log);
        Steps(cell, 401, 600, log);

        // Walks 30 cm a turn north to z 1020, out of reach, and stands there: the work and the countdown pause.
        var turn = 601u;
        for (var z = 30; z <= 1020; z += 30, turn++)
        {
            Step(cell, turn, log, z: z);
        }

        Steps(cell, turn, turn + 4, log, z: 1020);
        turn += 5;
        Assert.False(Silo.InReach(AtX, 1020));
        Assert.Equal(200, cell.JobOf(1)!.TurnsIntoStep);
        var away = cell.TryUseAbility(1, Tool, 1);

        for (var z = 990; z >= 0; z -= 30, turn++)
        {
            Step(cell, turn, log, z: z);
        }

        Steps(cell, turn, turn + 4, log);
        turn += 5;
        var near = cell.TryUseAbility(1, Tool, 1);
        Steps(cell, turn, turn + 200, log);

        Assert.Equal(new AbilityPress(ThingRefusal.None, ThingKind.Tool, ToolAbility.FreezeTheCounter, DisturbanceKind.LockCountdown, false), away);
        Assert.Equal(new AbilityPress(ThingRefusal.None, ThingKind.Tool, ToolAbility.FreezeTheCounter, DisturbanceKind.LockCountdown, true), near);
        Assert.Equal([(550u, LockCame)], log.Disturbed);
    }

    [Fact]
    public void LettingGoPausesTheCountdown()
    {
        var cell = Disturbing();
        var log = Steps(cell, 1, 600);
        Steps(cell, 601, 900, log, working: false);
        Assert.Equal([(550u, LockCame)], log.Disturbed);

        Steps(cell, 901, 1000, log);

        Assert.Equal([(550u, LockCame), (950u, LockWentOff)], log.Disturbed);
        Assert.True(log.SentAt(950).Alarm);
        Assert.DoesNotContain(log.Sent, s => s.Turn == 650);
    }

    [Fact]
    public void QuietEndsTheCountdown()
    {
        var cell = Disturbing();
        var log = Steps(cell, 1, 600);

        Steps(cell, 601, 610, log, way: (byte)WorkWay.Quiet);
        Assert.Equal([(550u, LockCame), (601u, (1, 2, WorkWay.Quiet, DisturbanceKind.LockCountdown, DisturbanceChange.Gone))], log.Disturbed);
        var quiet = log.SentAt(601);
        Assert.Equal((byte)DisturbancePhase.Ahead, quiet.DisturbancePhase);
        Assert.Equal((byte)DisturbanceKind.None, quiet.Disturbance);

        Steps(cell, 611, 611, log);
        var back = log.SentAt(611);
        Assert.Equal((byte)DisturbancePhase.Counting, back.DisturbancePhase);
        Assert.Equal((byte)DisturbanceKind.LockCountdown, back.Disturbance);
        Assert.InRange(back.TurnsIntoStep, 150, 249);
        Assert.Equal((611u, LockCame), log.Disturbed[^1]);
    }

    [Fact]
    public void ADoubleTapThroughQuietStillGoesOff()
    {
        var cell = Disturbing();
        var log = Steps(cell, 1, 649);
        Assert.Equal(249, cell.JobOf(1)!.TurnsIntoStep);

        // Q twice in one turn: the server sees quiet for one turn, then fast again, the share now at the lock's end.
        Steps(cell, 650, 650, log, way: (byte)WorkWay.Quiet);
        Steps(cell, 651, 700, log);

        Assert.Equal(
            [
                (550u, LockCame),
                (650u, (1, 2, WorkWay.Quiet, DisturbanceKind.LockCountdown, DisturbanceChange.Gone)),
                (651u, LockWentOff),
            ],
            log.Disturbed);
        Assert.Equal(Job(1, 250, true, DisturbancePhase.WentOff, DisturbanceKind.LockCountdown, alarm: true), log.SentAt(651));
        Assert.Equal(1000, YouOf(log.LastTick).Signature!.Value.Sound);
    }

    [Fact]
    public void FromQuietIntoSafePastTheEndGoesOff()
    {
        var cell = Disturbing();
        var log = Steps(cell, 1, 600);

        Steps(cell, 601, 601, log, way: (byte)WorkWay.Quiet);
        Steps(cell, 602, 602, log, way: (byte)WorkWay.Safe);

        Assert.Equal(
            [
                (550u, LockCame),
                (601u, (1, 2, WorkWay.Quiet, DisturbanceKind.LockCountdown, DisturbanceChange.Gone)),
                (602u, (1, 2, WorkWay.Safe, DisturbanceKind.LockCountdown, DisturbanceChange.WentOff)),
            ],
            log.Disturbed);
        Assert.Equal(601, log.SentAt(602).TurnsIntoStep);
        Assert.True(log.SentAt(602).Alarm);
    }

    [Fact]
    public void ChangingWayPastTheEndGoesOff()
    {
        var cell = Disturbing();
        var log = Steps(cell, 1, 600);

        Steps(cell, 601, 601, log, way: (byte)WorkWay.Safe);

        Assert.Equal(
            [(550u, LockCame), (601u, (1, 2, WorkWay.Safe, DisturbanceKind.LockCountdown, DisturbanceChange.WentOff))],
            log.Disturbed);
        Assert.Equal(
            Job(1, 601, true, DisturbancePhase.WentOff, DisturbanceKind.LockCountdown, alarm: true, way: WorkWay.Safe),
            log.SentAt(601));
    }

    [Fact]
    public void APressBeforeTheLastTurnsWorkAnswers()
    {
        var log = new Log();
        var cell = InHand(Tool, log);
        Steps(cell, 401, 649, log);

        var press = cell.TryUseAbility(1, Tool, 1);
        Steps(cell, 650, 700, log);

        Assert.Equal(new AbilityPress(ThingRefusal.None, ThingKind.Tool, ToolAbility.FreezeTheCounter, DisturbanceKind.LockCountdown, true), press);
        Assert.Equal([(550u, LockCame)], log.Disturbed);
        Assert.DoesNotContain(log.Sent, s => s.Message.Alarm);
    }

    [Fact]
    public void APressAfterTheLastTurnsWorkIsTooLate()
    {
        var log = new Log();
        var cell = InHand(Tool, log);
        Steps(cell, 401, 649, log);

        cell.Update(1, PlayerState.Of(650, new State(AtX, 0, 0), false, true, (byte)WorkWay.Fast));
        log.Sent.AddRange(cell.Work(650).Where(s => s.PlayerId == 1).Select(s => (650u, s.Message)));
        log.Disturbed.AddRange(cell.Disturbed.Select(d => (650u, d)));
        var press = cell.TryUseAbility(1, Tool, 1);
        cell.Tick(650);
        cell.FinishMoves(650);

        Assert.Equal(new AbilityPress(ThingRefusal.None, ThingKind.Tool, ToolAbility.FreezeTheCounter), press);
        Assert.Equal([(550u, LockCame), (650u, LockWentOff)], log.Disturbed);
        Assert.True(log.SentAt(650).Alarm);
        Assert.True(cell.JobOf(1)!.Alarm);
    }

    [Fact]
    public void SafeCountsAtFortyFiveSeconds()
    {
        var cell = Disturbing();
        var log = Steps(cell, 1, 2100, way: (byte)WorkWay.Safe);

        Assert.Equal(
            [
                (1650u, (1, 2, WorkWay.Safe, DisturbanceKind.LockCountdown, DisturbanceChange.Came)),
                (1750u, (1, 2, WorkWay.Safe, DisturbanceKind.LockCountdown, DisturbanceChange.WentOff)),
            ],
            log.Disturbed);
    }

    [Fact]
    public void WithoutDisturbsNothingChanges()
    {
        var cell = Disturbing(disturbs: false);
        var log = new Log();
        for (var turn = 1u; turn <= 1300; turn++)
        {
            Step(cell, turn, log);
            Assert.Empty(cell.Disturbed);
            Assert.NotEqual(1000, YouOf(log.LastTick).Signature!.Value.Sound);
        }

        Assert.Equal(
            [(1u, Job(0, 1, true)), (400u, Job(1, 0, true)), (700u, Job(2, 0, true)), (1000u, Job(3, 0, true, ore: 900)), (1200u, Job(4, 0, false, ore: 900))],
            log.Sent);
        Assert.Empty(log.Disturbed);
    }

    [Fact]
    public void TwoCellsDisturbAlike()
    {
        var one = Disturbing();
        var two = Disturbing();
        var logs = new[] { new Log(), new Log() };
        var cells = new[] { one, two };
        for (var i = 0; i < 2; i++)
        {
            Steps(cells[i], 1, 600, logs[i]);
            Steps(cells[i], 601, 620, logs[i], way: (byte)WorkWay.Quiet);
            Steps(cells[i], 621, 700, logs[i], working: false);
            Steps(cells[i], 701, 1400, logs[i]);
        }

        Assert.NotEmpty(logs[0].Disturbed);
        Assert.Equal(logs[0].Sent, logs[1].Sent);
        Assert.Equal(logs[0].Disturbed, logs[1].Disturbed);
    }

    [Fact]
    public void AnAdoptedMemberStartsWithoutTheAlarm()
    {
        // The adopting cell's silo is fresh: the job lies in the silo, not in the player.
        var cell = Disturbing();
        Steps(cell, 1, 700);
        Assert.True(cell.JobOf(1)!.Alarm);

        var handOver = cell.Release(1)!;
        var other = new Cell { Silo = true, Disturbs = true };
        other.Adopt(handOver);

        var job = other.JobOf(1)!;
        Assert.Equal((byte)DisturbancePhase.Ahead, job.DisturbancePhase);
        Assert.False(job.Alarm);
        Assert.Equal(0, YouOf(other.Tick(701)).Signature!.Value.Sound);
    }

    [Fact]
    public void AWornLockHasNoAlarm()
    {
        var cell = Disturbing(numbers: new SiloNumbers(60, 1));
        var log = Steps(cell, 1, 1000);

        Assert.Empty(log.Disturbed);
        Assert.All(log.Sent, s => Assert.Equal((byte)DisturbancePhase.Ahead, s.Message.DisturbancePhase));
        Assert.DoesNotContain(log.Sent, s => s.Message.Alarm);
    }

    [Fact]
    public void TheSilosOwnNumbersAreTheDefault()
    {
        Assert.Same(Silo.Numbers, new Cell().SiloNumbers);
        Assert.False(new Cell().Disturbs);
    }

    [Fact]
    public void ANonMemberPressesNothing()
    {
        var cell = Disturbing();
        cell.Join(2, new State(AtX, 100, 0), "abc");
        List<int> named = [];
        for (var turn = 1u; turn <= 700; turn++)
        {
            cell.Update(1, PlayerState.Of(turn, new State(AtX, 0, 0), false, true, (byte)WorkWay.Fast));
            cell.Work(turn);
            named.AddRange(cell.Disturbed.Select(d => d.PlayerId));
            cell.Tick(turn);
        }

        Assert.Null(cell.TryUseAbility(9, Tool, 1));
        Assert.Equal([1, 1], named);
    }

    [Fact]
    public void TheCasingBindsAtAQuarter()
    {
        var cell = Disturbing(numbers: Silo.Numbers);
        var log = Steps(cell, 1, 99);
        Assert.Empty(log.Disturbed);

        Steps(cell, 100, 100, log);

        Assert.Equal([CasingCame], cell.Disturbed);
        Assert.Equal(Job(0, 100, true, DisturbancePhase.Counting, DisturbanceKind.CasingBinds), log.SentAt(100));
    }

    [Fact]
    public void UnansweredTheCutIsLost()
    {
        var cell = Disturbing(numbers: Silo.Numbers);
        List<(uint Turn, int Step, int OreLost)> finished = [];
        List<BookRequest> losses = [];
        var log = new Log();
        for (var turn = 1u; turn <= 600; turn++)
        {
            Step(cell, turn, log);
            finished.AddRange(cell.Finished.Select(f => (turn, f.Step, f.OreLost)));
            losses.AddRange(cell.OreLosses(turn, 0, 7));
            Assert.NotEqual(1000, YouOf(log.LastTick).Signature!.Value.Sound);
        }

        Assert.Equal([(100u, CasingCame), (200u, CasingWentOff)], log.Disturbed);
        Assert.Equal(Job(0, 0, true, DisturbancePhase.WentOff, DisturbanceKind.CasingBinds), log.SentAt(200));
        Assert.Equal([(600u, 1, 0)], finished);
        Assert.Equal(Job(1, 0, true), log.SentAt(600));
        Assert.Equal(Silo.Ore, cell.SiloOre);
        Assert.Empty(losses);
        Assert.DoesNotContain(log.Sent, s => s.Message.Alarm);
    }

    [Fact]
    public void TheJobOfABoundCasingStartsAtNought()
    {
        var cell = Disturbing(numbers: Silo.Numbers);
        Steps(cell, 1, 200);

        var job = cell.JobOf(1)!;
        Assert.Equal(0, job.TurnsIntoStep);
        Assert.Equal(0, job.StepsDone);
        Assert.Equal((byte)DisturbancePhase.WentOff, job.DisturbancePhase);
        Assert.Equal((byte)DisturbanceKind.CasingBinds, job.Disturbance);
        Assert.False(job.Alarm);
    }

    [Fact]
    public void CoolTheCutAnswers()
    {
        var log = new Log();
        var cell = InHand(Torch, log, 150, Silo.Numbers);

        var press = cell.TryUseAbility(1, Torch, 1);
        Steps(cell, 151, 400, log);

        Assert.Equal(new AbilityPress(ThingRefusal.None, ThingKind.Torch, ToolAbility.CoolTheCut, DisturbanceKind.CasingBinds, true), press);
        Assert.Equal(Job(0, 151, true, DisturbancePhase.Answered, DisturbanceKind.CasingBinds), log.SentAt(151));
        Assert.Equal([(100u, CasingCame)], log.Disturbed);
        Assert.Equal(Job(1, 0, true), log.SentAt(400));
    }

    [Fact]
    public void TheBreachingToolCannotAnswerTheCasing()
    {
        var log = new Log();
        var cell = InHand(Tool, log, 150, Silo.Numbers);

        var freeze = cell.TryUseAbility(1, Tool, 1);
        var read = cell.TryUseAbility(1, Tool, 2);
        Steps(cell, 151, 200, log);

        Assert.Equal(new AbilityPress(ThingRefusal.None, ThingKind.Tool, ToolAbility.FreezeTheCounter, DisturbanceKind.CasingBinds, false), freeze);
        Assert.Equal(new AbilityPress(ThingRefusal.None, ThingKind.Tool, ToolAbility.ReadTheLock, DisturbanceKind.CasingBinds, false), read);
        Assert.Equal([(100u, CasingCame), (200u, CasingWentOff)], log.Disturbed);
    }

    [Fact]
    public void TheTorchCannotAnswerTheLock()
    {
        var log = new Log();
        var cell = InHand(Torch, log);
        Steps(cell, 401, 600, log);

        var cool = cell.TryUseAbility(1, Torch, 1);
        var brace = cell.TryUseAbility(1, Torch, 2);
        Steps(cell, 601, 700, log);

        Assert.Equal(new AbilityPress(ThingRefusal.None, ThingKind.Torch, ToolAbility.CoolTheCut, DisturbanceKind.LockCountdown, false), cool);
        Assert.Equal(new AbilityPress(ThingRefusal.None, ThingKind.Torch, ToolAbility.Brace, DisturbanceKind.LockCountdown, false), brace);
        Assert.Equal([(550u, LockCame), (650u, LockWentOff)], log.Disturbed);
    }

    [Fact]
    public void ChangingWayPastTheCasingsEndDoesTheStepOver()
    {
        var cell = Disturbing(numbers: Silo.Numbers);
        var log = Steps(cell, 1, 150);
        Assert.Equal(150, cell.JobOf(1)!.TurnsIntoStep);

        // Fast to safe: 150 of 400 turns becomes 450 of 1200, past the safe countdown's end at 400.
        Steps(cell, 151, 151, log, way: (byte)WorkWay.Safe);

        Assert.Equal(
            [(100u, CasingCame), (151u, (1, 1, WorkWay.Safe, DisturbanceKind.CasingBinds, DisturbanceChange.WentOff))],
            log.Disturbed);
        Assert.Equal(
            Job(0, 0, true, DisturbancePhase.WentOff, DisturbanceKind.CasingBinds, way: WorkWay.Safe),
            log.SentAt(151));
        Assert.DoesNotContain(log.Sent, s => s.Message.Alarm);

        // The redone step does not bind again, and is done after the safe way's whole 1200 turns.
        List<uint> finished = [];
        for (var turn = 152u; turn <= 1351; turn++)
        {
            Step(cell, turn, log, way: (byte)WorkWay.Safe);
            finished.AddRange(cell.Finished.Select(_ => turn));
        }

        Assert.Equal(2, log.Disturbed.Count);
        Assert.Equal([1351u], finished);
        Assert.Equal(Silo.Ore, cell.SiloOre);
    }

    [Fact]
    public void TheCasingThenTheLock()
    {
        var cell = Disturbing(numbers: Silo.Numbers);
        List<(uint Turn, int Step)> finished = [];
        var log = new Log();
        for (var turn = 1u; turn <= 900; turn++)
        {
            Step(cell, turn, log);
            finished.AddRange(cell.Finished.Select(f => (turn, f.Step)));
        }

        Assert.Equal(
            [
                (100u, CasingCame),
                (200u, CasingWentOff),
                (750u, LockCame),
                (850u, LockWentOff),
            ],
            log.Disturbed);
        Assert.Equal([(600u, 1), (900u, 2)], finished);
        Assert.True(log.SentAt(850).Alarm);
    }
}
