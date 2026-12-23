using Gametest.Logic;
using Gametest.Logic.Ledger;
using Gametest.Logic.Things;
using Gametest.Logic.Work;
using Gametest.Rules.Ledger;
using Gametest.Rules.Protocol;

namespace Gametest.Rules.Tests;

// Doing the silo all safely: the hand asks, and while no one can hear and no clock is running the silo is worked in
// the safe way without F, until something stops it. Member 1 stands at (AtX, 0), within reach of the silo; member 2 at
// (Far, -300), 200 m east of the silo's centre, beyond every hearing, unless said. Safe, the casing is 1 200 turns, and
// with the casing binding (Disturbs) it comes at turn 300 of the step.
public class CellSafelyTests
{
    private const int AtX = Silo.XCm;
    private const int Far = AtX + 20_000;
    private const int TwoZ = -300;
    private const int Torch = 7;

    // What a member sends in one turn: whether it holds F, where it stands and faces, and the way it wants.
    private readonly record struct Input(bool Working, int X, int Z, WorkWay Way, int Heading);

    private static Input One(bool working = false, WorkWay way = WorkWay.Safe, int x = AtX, int z = 0, int heading = 0) =>
        new(working, x, z, way, heading);

    private static Input Two(bool working = false, WorkWay way = WorkWay.Safe, int x = Far, int z = TwoZ) => new(working, x, z, way, 0);

    // What turns did: every message, the steps finished, the changes of hands, the disturbance changes, the changes of
    // a safe run and the ore lost.
    private sealed class Log
    {
        public List<(uint Turn, int PlayerId, JobNow Message)> Sent { get; } = [];

        public List<(uint Turn, (int PlayerId, int Step, WorkWay Way, int OreLost) Finished)> Finished { get; } = [];

        public List<(uint Turn, HandChange Change)> Hands { get; } = [];

        public List<(uint Turn, (int PlayerId, int Step, WorkWay Way, DisturbanceKind Kind, DisturbanceChange Change) Change)> Disturbed { get; } = [];

        public List<(uint Turn, SafelyChange Change)> Safely { get; } = [];

        public List<BookRequest> Losses { get; } = [];

        public List<JobNow> To(int playerId) => [.. Sent.Where(s => s.PlayerId == playerId).Select(s => s.Message)];
    }

    // A silo cell with members 1 and 2 at their places; with the torch, it lies a metre east of member 1.
    private static Cell Pair(bool disturbs = false, SiloNumbers? numbers = null, bool torch = false, int twoX = Far, int twoZ = TwoZ)
    {
        var cell = new Cell
        {
            Silo = true,
            Disturbs = disturbs,
            SiloNumbers = numbers ?? Silo.Numbers,
            GroundThings = torch ? [(Torch, AtX + 100, 0, GearThings.CuttingTorch)] : [],
        };
        cell.Join(1, new State(AtX, 0, 0), "abc");
        cell.Join(2, new State(twoX, twoZ, 0), "abc");
        if (torch)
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
                cell.Update(id, PlayerState.Of(turn, new State(i.X, i.Z, (short)i.Heading), false, i.Working, (byte)i.Way));
            }
        }

        log.Sent.AddRange(cell.Work(turn).Select(s => (turn, s.PlayerId, s.Message)));
        log.Finished.AddRange(cell.Finished.Select(f => (turn, f)));
        log.Hands.AddRange(cell.HandsChanged.Select(h => (turn, h)));
        log.Disturbed.AddRange(cell.Disturbed.Select(d => (turn, d)));
        log.Safely.AddRange(cell.SafelyChanged.Select(c => (turn, c)));
        log.Losses.AddRange(cell.OreLosses(turn, 0, 7));
        cell.Tick(turn);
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

    private static SafelyChange Started(int playerId, int step) => new(playerId, SafelyChangeKind.Started, step, SafelyReason.None);

    private static SafelyChange Stopped(int playerId, int step, SafelyReason reason) => new(playerId, SafelyChangeKind.Stopped, step, reason);

    private static SafelyChange Refused(int playerId, int step, SafelyReason reason) => new(playerId, SafelyChangeKind.Refused, step, reason);

    // Member 1 runs it from turn 1 to the given turn.
    private static (Cell Cell, Log Log) Running(uint to, int twoX = Far)
    {
        var cell = Pair(twoX: twoX);
        Assert.True(cell.AskSafely(1, true));
        var log = Steps(cell, 1, to, One(), Two(x: twoX));
        Assert.Equal([(1u, Started(1, 1))], log.Safely);
        return (cell, log);
    }

    [Fact]
    public void NoOneNearStartsItAndItWorksWithoutF()
    {
        var cell = Pair();
        Assert.True(cell.AskSafely(1, true));

        var log = Step(cell, 1, One(), Two());

        Assert.Equal([(1u, Started(1, 1))], log.Safely);
        var one = cell.JobOf(1)!;
        Assert.True(one.Safely);
        Assert.True(one.Working);
        Assert.Equal((byte)WorkWay.Safe, one.Way);
        Assert.Equal((byte)SafelyReason.None, one.SafelyWhy);
        Assert.True(log.To(1).Single().Safely);
        Assert.False(cell.JobOf(2)!.Safely);
        Assert.Equal(1, cell.SafelyHand);

        Steps(cell, 2, 100, One(), Two(), log);

        Assert.Equal(100, cell.JobOf(1)!.TurnsIntoStep);
        Assert.Single(log.Safely);
        Assert.Equal(1, cell.SiloHand);
    }

    [Fact]
    public void ItSwitchesToSafeKeepingTheShare()
    {
        var cell = Pair();
        var log = Steps(cell, 1, 200, One(true, WorkWay.Fast), Two());
        Assert.Equal(200, cell.JobOf(1)!.TurnsIntoStep);

        // Half of the fast casing (400 turns) is half of the safe one (1 200): 600, and the turn it starts in counts.
        Assert.True(cell.AskSafely(1, true));
        Step(cell, 201, One(way: WorkWay.Fast), Two(), log);

        Assert.Equal([(201u, Started(1, 1))], log.Safely);
        Assert.Equal(601, cell.JobOf(1)!.TurnsIntoStep);
        Assert.Equal((byte)WorkWay.Safe, cell.JobOf(1)!.Way);
    }

    [Fact]
    public void TheHandMayLookAndWalkWithinReach()
    {
        var (cell, log) = Running(10);

        // It turns its heading and walks 2 m towards the silo, 10 cm a turn, without F.
        for (var turn = 11u; turn <= 30; turn++)
        {
            var z = -10 * (int)(turn - 10);
            Assert.True(Silo.InReach(AtX, z));
            Step(cell, turn, One(z: z, heading: (int)(turn * 450 % 18_000)), Two(), log);
            Assert.True(cell.JobOf(1)!.Safely);
        }

        Assert.Equal(30, cell.JobOf(1)!.TurnsIntoStep);
        Assert.Single(log.Safely);
    }

    [Fact]
    public void SomeoneNearRefusesIt()
    {
        var cell = Pair(twoX: AtX + 15_000);
        Assert.True(cell.AskSafely(1, true));

        var log = Steps(cell, 1, 50, One(), Two(x: AtX + 15_000));

        Assert.Equal([(1u, Refused(1, 1, SafelyReason.Heard))], log.Safely);
        Assert.Equal((byte)SafelyReason.Heard, cell.JobOf(1)!.SafelyWhy);
        Assert.False(cell.JobOf(1)!.Safely);
        Assert.Equal(0, cell.JobOf(1)!.TurnsIntoStep);
        Assert.Equal(0, cell.SafelyHand);
    }

    [Fact]
    public void TheHearingIsTheSafeStepsOwn()
    {
        // Member 2 stands 100 m off: within the casing's hearing (180 m), beyond the lock's (30 m).
        var cell = Pair(twoX: AtX + 10_000);
        Assert.True(cell.AskSafely(1, true));
        var log = Step(cell, 1, One(), Two(x: AtX + 10_000));
        Assert.Equal([(1u, Refused(1, 1, SafelyReason.Heard))], log.Safely);

        Steps(cell, 2, 401, One(true, WorkWay.Fast), Two(x: AtX + 10_000), log);
        Assert.Equal(1, cell.JobOf(1)!.StepsDone);

        Assert.True(cell.AskSafely(1, true));
        Step(cell, 402, One(), Two(x: AtX + 10_000), log);

        Assert.Equal([(1u, Refused(1, 1, SafelyReason.Heard)), (402u, Started(1, 2))], log.Safely);
        Assert.True(cell.JobOf(1)!.Safely);
    }

    [Fact]
    public void SomeoneComingNearStopsIt()
    {
        var (cell, log) = Running(50);
        Assert.Equal(50, cell.JobOf(1)!.TurnsIntoStep);

        // Member 2 is 170 m off from turn 51: within the casing's hearing.
        Steps(cell, 51, 100, One(), Two(x: AtX + 17_000), log);

        Assert.Equal([(1u, Started(1, 1)), (51u, Stopped(1, 1, SafelyReason.Heard))], log.Safely);
        Assert.Equal(50, cell.JobOf(1)!.TurnsIntoStep);
        Assert.False(cell.JobOf(1)!.Safely);
        Assert.False(cell.JobOf(1)!.Working);
        Assert.Equal((byte)SafelyReason.Heard, cell.JobOf(1)!.SafelyWhy);
    }

    [Fact]
    public void ItStaysStoppedWhenTheOtherWalksAway()
    {
        var (cell, log) = Running(50);
        Steps(cell, 51, 60, One(), Two(x: AtX + 17_000), log);

        Steps(cell, 61, 260, One(), Two(), log);

        Assert.Equal([(1u, Started(1, 1)), (51u, Stopped(1, 1, SafelyReason.Heard))], log.Safely);
        Assert.Equal(50, cell.JobOf(1)!.TurnsIntoStep);
        Assert.Equal(0, cell.SafelyHand);

        Assert.True(cell.AskSafely(1, true));
        Step(cell, 261, One(), Two(), log);

        Assert.Equal((261u, Started(1, 1)), log.Safely[^1]);
        Assert.Equal(51, cell.JobOf(1)!.TurnsIntoStep);
    }

    // The casing binds (Disturbs, the silo's own figures) with the torch in member 1's tool hand; member 1 runs it from
    // turn 1, the casing comes at turn 300 and stops the run in turn 301; to turn 800 nothing more counts.
    private static (Cell Cell, Log Log) Disturbed()
    {
        var cell = Pair(disturbs: true, torch: true);
        PickUp(cell, 1, Torch, 0);
        Assert.Equal(ThingRefusal.None, cell.TryPlace(1, Torch, (byte)GearPlace.Tool, 0));
        Assert.True(cell.AskSafely(1, true));
        var log = Steps(cell, 1, 800, One(), Two());
        Assert.Equal(GearPlace.Tool, cell.PlaceOf(1, Torch));
        return (cell, log);
    }

    [Fact]
    public void ADisturbanceStopsItAndTheCountdownWaits()
    {
        var (cell, log) = Disturbed();

        Assert.Equal([(300u, (1, 1, WorkWay.Safe, DisturbanceKind.CasingBinds, DisturbanceChange.Came))], log.Disturbed);
        Assert.Equal([(1u, Started(1, 1)), (301u, Stopped(1, 1, SafelyReason.Disturbance))], log.Safely);
        var one = cell.JobOf(1)!;
        Assert.Equal(300, one.TurnsIntoStep);
        Assert.Equal((byte)DisturbancePhase.Counting, one.DisturbancePhase);
        Assert.Equal((byte)SafelyReason.Disturbance, one.SafelyWhy);
    }

    [Fact]
    public void AClockRefusesItUntilAnswered()
    {
        var (cell, log) = Disturbed();

        Assert.True(cell.AskSafely(1, true));
        Step(cell, 801, One(), Two(), log);
        Assert.Equal((801u, Refused(1, 1, SafelyReason.Clock)), log.Safely[^1]);
        Assert.Equal((byte)SafelyReason.Clock, cell.JobOf(1)!.SafelyWhy);

        var press = cell.TryUseAbility(1, Torch, 1);
        Assert.NotNull(press);
        Assert.True(press.Value.Answered);
        Assert.True(cell.AskSafely(1, true));
        Steps(cell, 802, 811, One(), Two(), log);

        Assert.Equal((802u, Started(1, 1)), log.Safely[^1]);
        Assert.Equal(310, cell.JobOf(1)!.TurnsIntoStep);
        Assert.True(cell.JobOf(1)!.Safely);
    }

    [Fact]
    public void AnAlarmRefusesIt()
    {
        // No casing binding; fast, the lock counts from turn 550 and goes off at 650, under member 1's hand work, and its
        // alarm sounds 600 turns, to turn 1 249.
        var cell = Pair(disturbs: true, numbers: new SiloNumbers(30, 1));
        var log = Steps(cell, 1, 650, One(true, WorkWay.Fast), Two());
        Assert.Equal((650u, (1, 2, WorkWay.Fast, DisturbanceKind.LockCountdown, DisturbanceChange.WentOff)), log.Disturbed[^1]);

        Assert.True(cell.AskSafely(1, true));
        Step(cell, 651, One(way: WorkWay.Fast), Two(), log);
        Steps(cell, 652, 1248, One(way: WorkWay.Fast), Two(), log);
        Assert.True(cell.AskSafely(1, true));
        Step(cell, 1249, One(way: WorkWay.Fast), Two(), log);
        Assert.True(cell.JobOf(1)!.Alarm);
        Assert.True(cell.AskSafely(1, true));
        Step(cell, 1250, One(way: WorkWay.Fast), Two(), log);

        Assert.Equal(
            [(651u, Refused(1, 2, SafelyReason.Clock)), (1249u, Refused(1, 2, SafelyReason.Clock)), (1250u, Started(1, 2))],
            log.Safely);
        Assert.True(cell.JobOf(1)!.Safely);
        Assert.False(cell.JobOf(1)!.Alarm);
    }

    [Fact]
    public void HoldingFTakesItByHandLosingNothing()
    {
        var (cell, log) = Running(100);
        Assert.Equal(100, cell.JobOf(1)!.TurnsIntoStep);

        Step(cell, 101, One(true), Two(), log);

        Assert.Equal((101u, Stopped(1, 1, SafelyReason.ByHand)), log.Safely[^1]);
        var one = cell.JobOf(1)!;
        Assert.Equal(101, one.TurnsIntoStep);
        Assert.False(one.Safely);
        Assert.True(one.Working);
        Assert.Equal(0, cell.SafelyHand);
        Assert.Empty(log.Hands);
    }

    [Fact]
    public void PressingAgainStopsIt()
    {
        var (cell, log) = Running(100);

        Assert.True(cell.AskSafely(1, false));
        Steps(cell, 101, 200, One(), Two(), log);

        Assert.Equal([(1u, Started(1, 1)), (101u, Stopped(1, 1, SafelyReason.Pressed))], log.Safely);
        Assert.Equal(100, cell.JobOf(1)!.TurnsIntoStep);
        Assert.Equal((byte)SafelyReason.Pressed, cell.JobOf(1)!.SafelyWhy);
        Assert.Equal(0, cell.SafelyHand);
    }

    [Fact]
    public void LeavingReachStopsIt()
    {
        // It walks 5 m north, out of reach.
        var (walked, walkedLog) = Running(100);
        Assert.False(Silo.InReach(AtX, 500));
        Steps(walked, 101, 110, One(z: 500), Two(), walkedLog);
        Assert.Equal((101u, Stopped(1, 1, SafelyReason.NotAtSilo)), walkedLog.Safely[^1]);
        Assert.Equal(100, walked.JobOf(1)!.TurnsIntoStep);

        // It is downed by a shadow's three shots; its last state is still heard.
        var (downed, downedLog) = Running(100);
        for (var shot = 0u; shot < 3; shot++)
        {
            downed.SetShadows(9, [new Other(99, new State(Far, 0, 0), ShotTurn: 98 + shot, ShotTarget: 1, ShotDamage: 100)], 100);
        }

        Steps(downed, 101, 110, One(), Two(), downedLog);
        Assert.Equal((101u, Stopped(1, 1, SafelyReason.NotAtSilo)), downedLog.Safely[^1]);
        Assert.Equal(100, downed.JobOf(1)!.TurnsIntoStep);

        // It sends nothing more: heard for ten turns, it works on, and the eleventh stops it.
        var (unheard, unheardLog) = Running(100);
        Steps(unheard, 101, 120, null, Two(), unheardLog);
        Assert.Equal([(1u, Started(1, 1)), (111u, Stopped(1, 1, SafelyReason.NotAtSilo))], unheardLog.Safely);
        Assert.Equal(110, unheard.JobOf(1)!.TurnsIntoStep);
    }

    [Fact]
    public void LeavingStopsItAndKeepsTheHalfStep()
    {
        var (cell, log) = Running(100);

        cell.Leave(1);
        Step(cell, 101, null, Two(), log);
        Assert.Equal((101u, Stopped(1, 1, SafelyReason.NotAtSilo)), log.Safely[^1]);
        Assert.Equal(0, cell.SafelyHand);

        cell.Join(1, new State(AtX, 0, 0), "abc");
        Step(cell, 102, One(true), Two(), log);

        Assert.Equal(101, cell.JobOf(1)!.TurnsIntoStep);
        Assert.Equal(1, cell.SiloHand);
        Assert.Empty(log.Hands);
    }

    [Fact]
    public void AnotherHandRefusesIt()
    {
        var cell = Pair(twoX: AtX, twoZ: -500);
        var log = Steps(cell, 1, 10, One(), Two(true, x: AtX, z: -500));
        Assert.Equal(2, cell.SiloHand);

        Assert.True(cell.AskSafely(1, true));
        Step(cell, 11, One(), Two(true, x: AtX, z: -500), log);

        Assert.Equal([(11u, Refused(1, 1, SafelyReason.OtherHand))], log.Safely);
        Assert.Equal(11, cell.JobOf(2)!.TurnsIntoStep);
        Assert.Equal(2, cell.SiloHand);
    }

    [Fact]
    public void TakingOverMidStepToDoItSafelyDoesTheStepOver()
    {
        var cell = Pair(twoX: AtX, twoZ: -500);
        var log = Steps(cell, 1, 100, One(true, WorkWay.Fast), Two(x: AtX, z: -500));
        Assert.Equal(1, cell.SiloHand);

        Assert.True(cell.AskSafely(2, true));
        Step(cell, 101, One(x: Far), Two(x: AtX, z: -500), log);

        Assert.Equal([(101u, Started(2, 1))], log.Safely);
        Assert.Equal([(101u, new HandChange(1, 2, 1, 100))], log.Hands);
        Assert.Equal(2, cell.SiloHand);
        Assert.Equal(1, cell.JobOf(2)!.TurnsIntoStep);
        Assert.True(cell.JobOf(2)!.Safely);
    }

    [Fact]
    public void TheWantedWayIsIgnoredWhileItRuns()
    {
        var cell = Pair();
        Assert.True(cell.AskSafely(1, true));
        var log = new Log();
        for (var turn = 1u; turn <= 100; turn++)
        {
            Step(cell, turn, One(way: WorkWay.Fast), Two(), log);
            Assert.Equal((byte)WorkWay.Safe, cell.JobOf(1)!.Way);
        }

        Assert.Equal(100, cell.JobOf(1)!.TurnsIntoStep);

        Assert.True(cell.AskSafely(1, false));
        Step(cell, 101, One(way: WorkWay.Fast), Two(), log);

        Assert.Equal((101u, Stopped(1, 1, SafelyReason.Pressed)), log.Safely[^1]);
        Assert.Equal((byte)WorkWay.Fast, cell.JobOf(1)!.Way);
        Assert.Equal(33, cell.JobOf(1)!.TurnsIntoStep);
    }

    [Fact]
    public void ADoneJobStopsIt()
    {
        var (cell, log) = Running(3599);
        Assert.Equal(3, cell.JobOf(1)!.StepsDone);
        Assert.Equal(599, cell.JobOf(1)!.TurnsIntoStep);

        Step(cell, 3600, One(), Two(), log);
        Assert.Equal(4, cell.JobOf(1)!.StepsDone);
        Assert.Single(log.Safely);
        Step(cell, 3601, One(), Two(), log);

        Assert.Equal((3601u, Stopped(1, 5, SafelyReason.Done)), log.Safely[^1]);
        Assert.Equal(
            [(1200u, (1, 1, WorkWay.Safe, 0)), (2100u, (1, 2, WorkWay.Safe, 0)), (3000u, (1, 3, WorkWay.Safe, 0)), (3600u, (1, 4, WorkWay.Safe, 0))],
            log.Finished);
        Assert.Empty(log.Losses);
        Assert.Equal(Silo.Ore, cell.SiloOre);
        Assert.Equal((byte)SafelyReason.Done, cell.JobOf(1)!.SafelyWhy);
        Assert.False(cell.JobOf(1)!.Safely);
    }

    [Fact]
    public void AWorkedTurnByHandClearsTheWhy()
    {
        var cell = Pair(twoX: AtX + 15_000);
        Assert.True(cell.AskSafely(1, true));
        Step(cell, 1, One(), Two(x: AtX + 15_000));
        Assert.Equal((byte)SafelyReason.Heard, cell.JobOf(1)!.SafelyWhy);

        Step(cell, 2, One(), Two());
        Assert.Equal((byte)SafelyReason.Heard, cell.JobOf(1)!.SafelyWhy);
        Step(cell, 3, One(true), Two());

        Assert.Equal((byte)SafelyReason.None, cell.JobOf(1)!.SafelyWhy);
        Assert.Equal(1, cell.JobOf(1)!.TurnsIntoStep);
    }

    [Fact]
    public void AStrayAskChangesNothing()
    {
        var (cell, log) = Running(10);

        Assert.True(cell.AskSafely(2, false));
        Step(cell, 11, One(), Two(), log);
        Assert.Equal(1, cell.SafelyHand);
        Assert.True(cell.AskSafely(1, true));
        Step(cell, 12, One(), Two(), log);
        Assert.Equal(1, cell.SafelyHand);
        Assert.Equal(12, cell.JobOf(1)!.TurnsIntoStep);

        Assert.True(cell.AskSafely(1, false));
        Step(cell, 13, One(), Two(), log);
        Assert.True(cell.AskSafely(1, false));
        Step(cell, 14, One(), Two(), log);
        Assert.True(cell.AskSafely(1, true));
        Assert.True(cell.AskSafely(1, false));
        Step(cell, 15, One(), Two(), log);

        Assert.Equal([(1u, Started(1, 1)), (13u, Stopped(1, 1, SafelyReason.Pressed))], log.Safely);
        Assert.Equal(0, cell.SafelyHand);
        Assert.Equal(12, cell.JobOf(1)!.TurnsIntoStep);
    }

    [Fact]
    public void AnAskFromANonMemberIsFalse()
    {
        var cell = Pair();

        Assert.False(cell.AskSafely(9, true));
        Assert.True(cell.AskSafely(1, true));
    }

    [Fact]
    public void TwoCellsDoItSafelyAlike()
    {
        var cells = new[] { Pair(disturbs: true), Pair(disturbs: true) };
        var logs = new[] { new Log(), new Log() };
        for (var i = 0; i < 2; i++)
        {
            cells[i].AskSafely(1, true);
            Steps(cells[i], 1, 50, One(), Two(), logs[i]);
            Steps(cells[i], 51, 60, One(), Two(x: AtX + 15_000), logs[i]);
            Steps(cells[i], 61, 100, One(), Two(), logs[i]);
            cells[i].AskSafely(2, true);
            cells[i].AskSafely(1, true);
            Steps(cells[i], 101, 400, One(), Two(), logs[i]);
        }

        Assert.Equal(
            [
                (1u, Started(1, 1)),
                (51u, Stopped(1, 1, SafelyReason.Heard)),
                (101u, Started(1, 1)),
                (101u, Refused(2, 1, SafelyReason.NotAtSilo)),
                (351u, Stopped(1, 1, SafelyReason.Disturbance)),
            ],
            logs[0].Safely);
        Assert.Equal(logs[0].Sent, logs[1].Sent);
        Assert.Equal(logs[0].Finished, logs[1].Finished);
        Assert.Equal(logs[0].Hands, logs[1].Hands);
        Assert.Equal(logs[0].Safely, logs[1].Safely);
        Assert.Equal(cells[0].JobOf(1), cells[1].JobOf(1));
        Assert.Equal(cells[0].JobOf(2), cells[1].JobOf(2));
    }
}
