using Gametest.Logic;
using Gametest.Rules.Protocol;

namespace Gametest.Rules.Tests;

public class CellHelmetTests
{
    private static readonly State Origin = new(0, 0, 0);

    private static Other Entry(IReadOnlyList<(int PlayerId, WorldState Message)> tick, int receiver, int other) =>
        tick.Single(t => t.PlayerId == receiver).Message.Others.Single(o => o.PlayerId == other);

    private static byte WarnSeenBy(IReadOnlyList<(int PlayerId, WorldState Message)> tick, int receiver, int other) =>
        Entry(tick, receiver, other).WarnPercent;

    // Player 1 at the origin marks player 2, 60 m east, in the given helmet, running (80 cm between client turns 1
    // and 2 is 1200 cm/s).
    private static Cell LockOnRunning(HelmetKind helmet)
    {
        var cell = new Cell();
        cell.Join(1, Origin, "abc");
        cell.Join(2, new State(6000, 0, 0), "abc", 2, helmet);
        cell.Update(2, new PlayerState(1, new State(6000, 0, 0)));
        cell.Update(2, new PlayerState(2, new State(6080, 0, 0)));
        Assert.Equal(2, cell.Mark(1, cell.Turn));
        return cell;
    }

    // Ticks turns from..to; returns each turn's tick, the first at index 0.
    private static List<IReadOnlyList<(int PlayerId, WorldState Message)>> Ticks(Cell cell, uint from, uint to)
    {
        var ticks = new List<IReadOnlyList<(int PlayerId, WorldState Message)>>();
        for (var turn = from; turn <= to; turn++)
        {
            ticks.Add(cell.Tick(turn));
        }

        return ticks;
    }

    [Fact]
    public void ASimpleHelmetIsWarnedFromFiftyPercentAndNotBefore()
    {
        var ticks = Ticks(LockOnRunning(HelmetKind.Simple), 1, 40);

        // 25 tenths a turn: 475 after 19 turns, 500 after 20.
        Assert.All(ticks.Take(19), t => Assert.Equal(0, WarnSeenBy(t, 2, 1)));
        Assert.Equal(50, WarnSeenBy(ticks[19], 2, 1));
        Assert.Equal(52, WarnSeenBy(ticks[20], 2, 1));
        Assert.Equal(100, WarnSeenBy(ticks[39], 2, 1));

        // The warning is the lock the locker sees, in the same tick.
        Assert.Equal(Entry(ticks[25], 1, 2).YourLock, WarnSeenBy(ticks[25], 2, 1));
    }

    [Fact]
    public void ASensorHelmetIsWarnedFromThirtyPercent()
    {
        var ticks = Ticks(LockOnRunning(HelmetKind.Sensor), 1, 9);

        // 37 tenths a turn: 296 after 8 turns, 333 after 9.
        Assert.All(ticks.Take(8), t => Assert.Equal(0, WarnSeenBy(t, 2, 1)));
        Assert.Equal(33, WarnSeenBy(ticks[8], 2, 1));
    }

    [Fact]
    public void ARunningSensorTargetIsFullyLockedAfterTwentyEightTurnsAgainstFortyForASimpleOne()
    {
        var sensor = Ticks(LockOnRunning(HelmetKind.Sensor), 1, 28);
        var simple = Ticks(LockOnRunning(HelmetKind.Simple), 1, 40);

        // 37 x 27 = 999 tenths, 99 %; the 28th turn reaches the ceiling, 1000.
        Assert.Equal(99, Entry(sensor[26], 1, 2).YourLock);
        Assert.Equal(99, WarnSeenBy(sensor[26], 2, 1));
        Assert.Equal(100, Entry(sensor[27], 1, 2).YourLock);
        Assert.Equal(100, WarnSeenBy(sensor[27], 2, 1));

        Assert.Equal(97, Entry(simple[38], 1, 2).YourLock);
        Assert.Equal(100, Entry(simple[39], 1, 2).YourLock);
        Assert.Equal(100, WarnSeenBy(simple[39], 2, 1));
    }

    [Fact]
    public void ClearingTheLockEndsTheWarningAtOnce()
    {
        var cell = LockOnRunning(HelmetKind.Sensor);
        Assert.Equal(33, WarnSeenBy(Ticks(cell, 1, 9)[^1], 2, 1));

        Assert.True(cell.ClearMark(1));

        Assert.Equal(0, WarnSeenBy(cell.Tick(10), 2, 1));
    }

    [Fact]
    public void ALockThatSinksBelowTheThresholdEndsTheWarning()
    {
        var cell = LockOnRunning(HelmetKind.Simple);
        Assert.Equal(52, WarnSeenBy(Ticks(cell, 1, 21)[^1], 2, 1));

        // Still again: the lock sinks 5 tenths a turn toward 400, past 500 after 5 more turns.
        cell.Update(2, new PlayerState(3, new State(6080, 0, 0)));
        var ticks = Ticks(cell, 22, 27);

        Assert.Equal(50, WarnSeenBy(ticks[4], 2, 1));
        Assert.Equal(0, WarnSeenBy(ticks[5], 2, 1));
    }

    [Fact]
    public void OnlyTheTargetIsWarnedAndOnlyOnItsLockersEntry()
    {
        var cell = LockOnRunning(HelmetKind.Simple);
        cell.Join(3, new State(0, 3000, 0), "abc");

        var tick = Ticks(cell, 1, 20)[^1];

        Assert.Equal(50, WarnSeenBy(tick, 2, 1));
        Assert.Equal(0, WarnSeenBy(tick, 2, 3));
        Assert.Equal(0, WarnSeenBy(tick, 1, 2));
        Assert.Equal(0, WarnSeenBy(tick, 3, 1));
    }

    [Fact]
    public void TwoLockersEachCarryTheirOwnWarning()
    {
        // Player 2 in a sensor helmet stands still between 1 and 3, 20 m from each: 7 tenths a turn from either.
        var cell = new Cell();
        cell.Join(1, Origin, "abc");
        cell.Join(2, new State(2000, 0, 0), "abc", 2, HelmetKind.Sensor);
        cell.Join(3, new State(4000, 0, 0), "abc");
        Assert.Equal(2, cell.Mark(1, cell.Turn));
        Ticks(cell, 1, 20);
        Assert.Equal(2, cell.Mark(3, cell.Turn));

        // 1 has had 60 turns, 3 has had 40: 420 and 280 tenths.
        var tick = Ticks(cell, 21, 60)[^1];
        Assert.Equal(42, WarnSeenBy(tick, 2, 1));
        Assert.Equal(28, Entry(tick, 3, 2).YourLock);
        Assert.Equal(0, WarnSeenBy(tick, 2, 3));

        // 5 turns more: 455 and 315.
        tick = Ticks(cell, 61, 65)[^1];
        Assert.Equal(45, WarnSeenBy(tick, 2, 1));
        Assert.Equal(31, WarnSeenBy(tick, 2, 3));
    }

    [Fact]
    public void ALockerThatIsAShadowWarnsTheTargetByItsHelmet()
    {
        var cell = new Cell();
        cell.Join(2, Origin, "abc", 2, HelmetKind.Sensor);

        cell.SetShadows(5, [new Other(7, new State(-1000, 0, 0), LockTarget: 2, LockQuality: 299)], 1);
        Assert.Equal(0, WarnSeenBy(cell.Tick(1), 2, 7));

        cell.SetShadows(5, [new Other(7, new State(-1000, 0, 0), LockTarget: 2, LockQuality: 300)], 2);
        Assert.Equal(30, WarnSeenBy(cell.Tick(2), 2, 7));

        cell.SetShadows(5, [new Other(7, new State(-1000, 0, 0), LockTarget: 9, LockQuality: 800)], 3);
        Assert.Equal(0, WarnSeenBy(cell.Tick(3), 2, 7));

        cell.SetShadows(5, [new Other(7, new State(-1000, 0, 0), LockTarget: 2, LockQuality: 499)], 4);
        cell.Join(3, new State(0, 100, 0), "abc");
        var tick = cell.Tick(4);
        Assert.Equal(49, WarnSeenBy(tick, 2, 7));
        Assert.Equal(0, WarnSeenBy(tick, 3, 7));
    }

    [Fact]
    public void TheServersOnlyFieldsNeverReachAClient()
    {
        var cell = new Cell();
        cell.Join(1, Origin, "abc", 1, HelmetKind.Sensor);
        cell.Join(2, new State(2000, 0, 0), "abc", 2, HelmetKind.Sensor);
        cell.SetShadows(5, [new Other(7, new State(-6000, 0, 0), Helmet: 1, LockTarget: 2, LockQuality: 900)], 1);
        cell.Mark(1, cell.Turn);

        var others = Ticks(cell, 1, 5).SelectMany(t => t).SelectMany(t => t.Message.Others).ToList();

        Assert.NotEmpty(others);
        Assert.All(others, o => Assert.Equal((0, 0, 0), (o.Helmet, o.LockTarget, o.LockQuality)));
    }

    [Fact]
    public void ACopyCarriesTheHelmetAndTheLockAfterTheLastTick()
    {
        var cell = LockOnRunning(HelmetKind.Sensor);
        Ticks(cell, 1, 3);

        var copies = cell.Copies;

        Assert.Equal(new Other(1, Origin, Helmet: 0, LockTarget: 2, LockQuality: 111, Hands: 2), copies.Single(c => c.PlayerId == 1));
        Assert.Equal(new Other(2, new State(6080, 0, 0), Place: 2, Helmet: 1, Hands: 2), copies.Single(c => c.PlayerId == 2));
    }

    [Fact]
    public void ALockerOnTheNeighbouringServerWarnsTheTarget()
    {
        // Locker 1 on server 1, target 2 in a sensor helmet on server 2, 10 m apart (near, so each perceives the other
        // from the first turn) and still: each server sends the other its copies every turn, as the cell servers do
        // with the shadows.
        var west = new Cell();
        var east = new Cell();
        west.Join(1, Origin, "abc", 1);
        east.Join(2, new State(1000, 0, 0), "abc", 2, HelmetKind.Sensor);
        east.SetShadows(1, [.. west.Copies], 0);
        west.SetShadows(2, [.. east.Copies], 0);
        Assert.Equal(2, west.Mark(1, west.Turn));

        IReadOnlyList<(int PlayerId, WorldState Message)> westTick = [], eastTick = [];
        var westLocks = new List<byte>();
        var eastWarnings = new List<byte>();
        for (uint turn = 1; turn <= 60; turn++)
        {
            east.SetShadows(1, [.. west.Copies], turn);
            west.SetShadows(2, [.. east.Copies], turn);
            westTick = west.Tick(turn);
            eastTick = east.Tick(turn);
            westLocks.Add(Entry(westTick, 1, 2).YourLock);
            eastWarnings.Add(WarnSeenBy(eastTick, 2, 1));
        }

        // The sensor rate through the shadow: 7 tenths a turn, 42 % after 60 turns.
        Assert.Equal(42, westLocks[^1]);

        // The target is warned from 30 %, one turn behind its locker's cell: 301 tenths after turn 43, seen at 44.
        Assert.Equal(29, westLocks[41]);
        Assert.Equal(30, westLocks[42]);
        Assert.Equal(0, eastWarnings[42]);
        Assert.Equal(30, eastWarnings[43]);
        Assert.Equal(westLocks[58], eastWarnings[59]);

        // Cleared on the locker's cell: the target's warning goes with the next shadow.
        west.ClearMark(1);
        west.Tick(61);
        east.SetShadows(1, [.. west.Copies], 62);
        Assert.Equal(0, WarnSeenBy(east.Tick(62), 2, 1));
    }

    [Fact]
    public void TheWelcomeCarriesTheHelmet()
    {
        var cell = new Cell();

        Assert.Equal(0, cell.Join(1, Origin, "abc").Helmet);
        Assert.Equal(1, cell.Join(2, Origin, "abc", 2, HelmetKind.Sensor).Helmet);
    }

    [Fact]
    public void TheHelmetGoesWithAHandOverAndStaysOnTheBridge()
    {
        var cell = new Cell();
        cell.Join(1, Origin, "abc");
        cell.Join(2, new State(2000, 0, 0), "abc", 2, HelmetKind.Sensor);

        var handOver = cell.Release(2)!;
        Assert.Equal(1, handOver.Helmet);

        // The bridge is locked at the sensor rate: still, within close range, 7 tenths a turn; 35 after its 5 turns,
        // where a simple helmet would be at 25.
        Assert.Equal(2, cell.Mark(1, cell.Turn));
        Assert.Equal(3, Entry(Ticks(cell, 1, 5)[^1], 1, 2).YourLock);

        var other = new Cell();
        other.Adopt(handOver);
        Assert.Equal(1, other.Copies.Single().Helmet);
    }

    [Fact]
    public void AnExpectedPlayerKeepsItsBridgesHelmet()
    {
        var cell = new Cell();
        cell.Join(2, new State(2000, 0, 0), "abc", 2, HelmetKind.Sensor);
        cell.Release(2);
        cell.Expect(2);

        Assert.Equal(UpdateResult.TakenUp, cell.Update(2, new PlayerState(5, new State(2000, 0, 0))));
        Assert.Equal(1, cell.Copies.Single().Helmet);

        var fresh = new Cell();
        fresh.Expect(3);
        fresh.Update(3, new PlayerState(5, Origin));
        Assert.Equal(0, fresh.Copies.Single().Helmet);
    }

    [Fact]
    public void AShadowDroppedForAReplacedServerKeepsItsHelmetAsABridge()
    {
        var cell = new Cell();
        cell.Join(1, Origin, "abc");
        cell.SetShadows(5, [new Other(7, new State(2000, 0, 0), Helmet: 1)], 0);
        cell.DropShadowsOf(5);
        cell.Tick(0);

        Assert.Equal(7, cell.Mark(1, cell.Turn));

        // 7 tenths a turn: 35 after the bridge's 5 turns, where a simple helmet would be at 25.
        Assert.Equal(3, Entry(Ticks(cell, 1, 5)[^1], 1, 7).YourLock);
    }
}
