using Gametest.Logic;
using Gametest.Logic.Work;
using Gametest.Rules.Protocol;

namespace Gametest.Rules.Tests;

// The lift that needs two (Cell.TwoHands), side by side: it counts only in a turn when two keepers both could work, and
// a lone keeper waits for the second. Member 1 stands at (AtX, 0), member 2 at (AtX, -500), members 3 and 4 two metres
// either side of the silo's centre, all within reach; fast, both holding, member 1 breaks the casing (turns 1 to 400)
// and bypasses the lock while member 2 releases the vessel (401 to 700); the lift is 200 turns.
public class CellTwoHandsTests
{
    private const int AtX = Silo.XCm;
    private const int Far = AtX + 20_000;

    // What a member sends in one turn: whether it holds F, where it stands, and the way it wants.
    private readonly record struct Input(bool Working, int X, int Z, WorkWay Way);

    private static readonly (int X, int Z)[] Places = [(AtX, 0), (AtX, -500), (AtX + 200, Silo.ZCm), (AtX - 200, Silo.ZCm)];

    private static Input Holds(int playerId, WorkWay way = WorkWay.Fast) => new(true, Places[playerId - 1].X, Places[playerId - 1].Z, way);

    private static Input LetGo(int playerId) => new(false, Places[playerId - 1].X, Places[playerId - 1].Z, WorkWay.Fast);

    private static Input Away(int playerId) => new(false, Far, Places[playerId - 1].Z, WorkWay.Safe);

    // What turns did: every message, the steps finished, the changes of hands and of a safe run.
    private sealed class Log
    {
        public List<(uint Turn, int PlayerId, JobNow Message)> Sent { get; } = [];

        public List<(uint Turn, (int PlayerId, int Step, WorkWay Way, int OreLost) Finished)> Finished { get; } = [];

        public List<(uint Turn, HandChange Change)> Hands { get; } = [];

        public List<(uint Turn, SafelyChange Change)> Safely { get; } = [];
    }

    // A silo cell side by side, with two hands unless said, and members 1 to count at their places (in reverse when
    // said).
    private static Cell Cell(int count = 2, bool twoHands = true, bool reversed = false)
    {
        var cell = new Cell { Silo = true, SideBySide = true, TwoHands = twoHands };
        var ids = Enumerable.Range(1, count);
        foreach (var id in reversed ? ids.Reverse() : ids)
        {
            cell.Join(id, new State(Places[id - 1].X, Places[id - 1].Z, 0), "abc");
        }

        return cell;
    }

    // Turns from one to another, both included: each member's state (a member with none sends none), the work, the tick
    // and the moves that end.
    private static Log Steps(Cell cell, uint from, uint to, Log log, params Input[] inputs)
    {
        for (var turn = from; turn <= to; turn++)
        {
            for (var i = 0; i < inputs.Length; i++)
            {
                var input = inputs[i];
                cell.Update(i + 1, PlayerState.Of(turn, new State(input.X, input.Z, 0), false, input.Working, (byte)input.Way));
            }

            log.Sent.AddRange(cell.Work(turn).Select(s => (turn, s.PlayerId, s.Message)));
            log.Finished.AddRange(cell.Finished.Select(f => (turn, f)));
            log.Hands.AddRange(cell.HandsChanged.Select(h => (turn, h)));
            log.Safely.AddRange(cell.SafelyChanged.Select(c => (turn, c)));
            cell.Tick(turn);
            cell.FinishMoves(turn);
        }

        return log;
    }

    // Both hold to turn 700: the casing, the lock and the vessel are done.
    private static (Cell Cell, Log Log) LiftNext(int count = 2, bool twoHands = true, bool reversed = false)
    {
        var cell = Cell(count, twoHands, reversed);
        var log = new Log();
        var others = Enumerable.Range(3, count - 2).Select(LetGo);
        Steps(cell, 1, 700, log, [Holds(1), Holds(2), .. others]);
        Assert.Equal((byte)0b0111, cell.JobOf(1)!.DoneSteps);
        return (cell, log);
    }

    [Fact]
    public void OneHandAtTheLiftWaits()
    {
        var (cell, log) = LiftNext();
        for (var turn = 701u; turn <= 800; turn++)
        {
            Steps(cell, turn, turn, log, Holds(1), LetGo(2));
            var one = cell.JobOf(1)!;
            Assert.Equal((byte)JobPause.SecondHand, one.Pause);
            Assert.False(one.Working);
            Assert.Equal(0, one.TurnsIntoStep);
            Assert.Equal((byte)3, one.Step);
        }

        Assert.Equal(3, log.Finished.Count);
        Assert.Equal((byte)JobPause.None, cell.JobOf(2)!.Pause);
    }

    [Fact]
    public void TheSecondHandStartsTheLift()
    {
        var (cell, log) = LiftNext();
        Steps(cell, 701, 800, log, Holds(1), LetGo(2));
        Steps(cell, 801, 801, log, Holds(1), Holds(2));

        var one = cell.JobOf(1)!;
        var two = cell.JobOf(2)!;
        Assert.True(one.Working);
        Assert.True(two.Working);
        Assert.Equal((byte)JobPause.None, one.Pause);
        Assert.Equal((byte)JobPause.None, two.Pause);
        Assert.Equal(1, one.TurnsIntoStep);
        Assert.Equal((byte)0b1000, one.OthersOn);
        Assert.Equal((byte)0b1000, two.OthersOn);
        Assert.False(one.OtherHand);
        Assert.False(two.OtherHand);

        Steps(cell, 802, 1000, log, Holds(1), Holds(2));

        Assert.Equal((1000u, (1, 4, WorkWay.Fast, 0)), log.Finished[^1]);
        Assert.Single(log.Finished, f => f.Finished.Step == 4);
        Assert.Equal(
            [(401u, new HandChange(1, 2, 3, 0)), (701u, new HandChange(2, 1, 4, 0)), (801u, new HandChange(1, 2, 4, 0, true))],
            log.Hands);
        Assert.Equal((byte)4, cell.JobOf(2)!.Step);
    }

    // Member 1 holds the lift alone from turn 701, member 2 joins it from 801: at 900 the lift is 100 turns in.
    private static (Cell Cell, Log Log) Lifting(int count = 2)
    {
        var (cell, log) = LiftNext(count);
        var others = Enumerable.Range(3, count - 2).Select(LetGo).ToArray();
        Steps(cell, 701, 800, log, [Holds(1), LetGo(2), .. others]);
        Steps(cell, 801, 900, log, [Holds(1), Holds(2), .. others]);
        Assert.Equal(100, cell.JobOf(1)!.TurnsIntoStep);
        Assert.Equal(3, log.Finished.Count);
        return (cell, log);
    }

    [Fact]
    public void LettingGoStopsTheLiftForBoth()
    {
        var (cell, log) = Lifting();
        Steps(cell, 901, 950, log, Holds(1), LetGo(2));

        var one = cell.JobOf(1)!;
        Assert.Equal(100, one.TurnsIntoStep);
        Assert.Equal(100, cell.JobOf(2)!.TurnsIntoStep);
        Assert.False(one.Working);
        Assert.False(cell.JobOf(2)!.Working);
        Assert.Equal((byte)JobPause.SecondHand, one.Pause);
        Assert.Equal(3, log.Finished.Count);

        Steps(cell, 951, 951, log, Holds(1), Holds(2));
        Assert.Equal(101, cell.JobOf(1)!.TurnsIntoStep);
        Assert.True(cell.JobOf(2)!.Working);
        Steps(cell, 952, 1050, log, Holds(1), Holds(2));

        Assert.Equal((1050u, (1, 4, WorkWay.Fast, 0)), log.Finished[^1]);
        Assert.Equal(
            [(401u, new HandChange(1, 2, 3, 0)), (701u, new HandChange(2, 1, 4, 0)), (801u, new HandChange(1, 2, 4, 0, true))],
            log.Hands);
    }

    [Fact]
    public void OneReplacedHandKeepsTheLift()
    {
        var (cell, log) = Lifting(count: 3);
        Steps(cell, 901, 901, log, Holds(1), LetGo(2), Holds(3));

        Assert.Equal(101, cell.JobOf(1)!.TurnsIntoStep);
        Assert.True(cell.JobOf(1)!.Working);
        Assert.True(cell.JobOf(3)!.Working);
        Assert.False(cell.JobOf(3)!.OtherHand);
        Assert.Equal((901u, new HandChange(2, 3, 4, 0)), log.Hands[^1]);

        Steps(cell, 902, 1000, log, Holds(1), LetGo(2), Holds(3));
        Assert.Equal((1000u, (1, 4, WorkWay.Fast, 0)), log.Finished[^1]);
    }

    [Fact]
    public void BothReplacedDoTheLiftOver()
    {
        var (cell, log) = Lifting(count: 4);
        Steps(cell, 901, 901, log, Away(1), Away(2), Holds(3), Holds(4));

        Assert.Equal(1, cell.JobOf(3)!.TurnsIntoStep);
        Assert.True(cell.JobOf(3)!.Working);
        Assert.True(cell.JobOf(4)!.Working);
        Assert.Equal([(901u, new HandChange(1, 3, 4, 100)), (901u, new HandChange(2, 4, 4, 0))], log.Hands.TakeLast(2));

        Steps(cell, 902, 1100, log, Away(1), Away(2), Holds(3), Holds(4));
        Assert.Equal((1100u, (3, 4, WorkWay.Fast, 0)), log.Finished[^1]);
        Assert.Equal(4, log.Finished.Count);
    }

    [Fact]
    public void ASafeRunAloneAtTheLiftStops()
    {
        // Member 1 runs it all safely alone, 2 standing 200 m off: the casing is 1 200 turns, the lock and the vessel 900
        // each, so the vessel is done at turn 3 000.
        var cell = Cell();
        var log = new Log();
        Assert.True(cell.AskSafely(1, true));
        Steps(cell, 1, 3001, log, LetGo(1) with { Way = WorkWay.Safe }, Away(2));

        Assert.Equal((3000u, (1, 3, WorkWay.Safe, 0)), log.Finished[^1]);
        Assert.Equal((3001u, new SafelyChange(1, SafelyChangeKind.Stopped, 4, SafelyReason.NeedsTwo)), log.Safely[^1]);
        Assert.Equal(0, cell.SafelyHand);
        Assert.Equal((byte)SafelyReason.NeedsTwo, cell.JobOf(1)!.SafelyWhy);

        Assert.True(cell.AskSafely(1, true));
        Steps(cell, 3002, 3002, log, LetGo(1) with { Way = WorkWay.Safe }, Away(2));

        Assert.Equal((3002u, new SafelyChange(1, SafelyChangeKind.Refused, 4, SafelyReason.NeedsTwo)), log.Safely[^1]);
        Assert.Equal(0, cell.SafelyHand);
        Assert.Equal(0, cell.JobOf(1)!.TurnsIntoStep);
    }

    [Fact]
    public void WithoutTwoHandsOneLifts()
    {
        var (cell, log) = LiftNext(twoHands: false);
        Steps(cell, 701, 900, log, Holds(1), LetGo(2));

        Assert.Equal((900u, (1, 4, WorkWay.Fast, 0)), log.Finished[^1]);
        Assert.Equal([(401u, new HandChange(1, 2, 3, 0)), (701u, new HandChange(2, 1, 4, 0))], log.Hands);
        Assert.DoesNotContain(log.Sent, s => s.Message.Pause == (byte)JobPause.SecondHand);
    }

    [Fact]
    public void TheSecondHandIsShownTheLiftsWay()
    {
        var (cell, log) = LiftNext(count: 3);
        Steps(cell, 701, 800, log, Holds(1), LetGo(2), LetGo(3));
        Steps(cell, 801, 830, log, Holds(1, WorkWay.Quiet), Holds(2), Holds(3));

        Assert.Equal((byte)WorkWay.Quiet, cell.JobOf(1)!.Way);
        Assert.Equal((byte)WorkWay.Quiet, cell.JobOf(2)!.Way);
        Assert.Equal((byte)JobPause.OtherHand, cell.JobOf(3)!.Pause);
    }

    [Fact]
    public void AThirdArrivingWhileBothLiftSlotsAreTakenIsToldOfAnotherHand()
    {
        var (cell, log) = LiftNext(count: 3);
        Steps(cell, 701, 800, log, Holds(1), LetGo(2), LetGo(3));
        Steps(cell, 801, 830, log, Holds(1), Holds(2), Holds(3));

        Assert.Equal((byte)JobPause.None, cell.JobOf(1)!.Pause);
        Assert.Equal((byte)JobPause.None, cell.JobOf(2)!.Pause);
        Assert.Equal((byte)JobPause.OtherHand, cell.JobOf(3)!.Pause);
    }

    [Fact]
    public void AThirdIsToldOfAnotherHandWhenOneKeeperIsNotStandingStill()
    {
        var (cell, log) = LiftNext(count: 3);
        Steps(cell, 701, 800, log, Holds(1), LetGo(2), LetGo(3));
        for (var turn = 801u; turn <= 830; turn++)
        {
            // Member 1 walks to and fro within reach, 30 cm a turn, with F held.
            var walking = Holds(1) with { X = AtX + (turn % 2 == 1 ? 30 : 0) };
            Steps(cell, turn, turn, log, walking, Holds(2), Holds(3));
            Assert.Equal((byte)JobPause.NotStill, cell.JobOf(1)!.Pause);
            Assert.Equal((byte)JobPause.OtherHand, cell.JobOf(3)!.Pause);
        }
    }

    [Fact]
    public void TwoCellsLiftAlike()
    {
        var runs = new[] { LiftNext(count: 3), LiftNext(count: 3, reversed: true) };
        foreach (var (cell, log) in runs)
        {
            Steps(cell, 701, 750, log, Holds(1), LetGo(2), LetGo(3));
            Steps(cell, 751, 800, log, Holds(1, WorkWay.Quiet), Holds(2), LetGo(3));
            Steps(cell, 801, 850, log, Holds(1), LetGo(2), Holds(3));
            Steps(cell, 851, 1100, log, Holds(1), Holds(2), Holds(3));
        }

        var (first, firstLog) = runs[0];
        var (second, secondLog) = runs[1];
        Assert.NotEmpty(firstLog.Hands);
        Assert.Equal(4, first.JobOf(1)!.StepsDone);
        Assert.Equal(firstLog.Sent, secondLog.Sent);
        Assert.Equal(firstLog.Finished, secondLog.Finished);
        Assert.Equal(firstLog.Hands, secondLog.Hands);
        Assert.Equal(first.SiloHand, second.SiloHand);
    }
}
