using Gametest.Logic;
using Gametest.Rules.Protocol;

namespace Gametest.Rules.Tests;

public class CellLockTests
{
    private static readonly State Origin = new(0, 0, 0);

    private static byte LockSeenBy(IReadOnlyList<(int PlayerId, WorldState Message)> tick, int receiver, int other) =>
        tick.Single(t => t.PlayerId == receiver).Message.Others.Single(o => o.PlayerId == other).YourLock;

    private static bool MarkedSeenBy(IReadOnlyList<(int PlayerId, WorldState Message)> tick, int receiver, int other) =>
        tick.Single(t => t.PlayerId == receiver).Message.Others.Single(o => o.PlayerId == other).Marked;

    // Ticks turns from..to and returns the last tick.
    private static IReadOnlyList<(int PlayerId, WorldState Message)> TickThrough(Cell cell, uint from, uint to)
    {
        IReadOnlyList<(int PlayerId, WorldState Message)> last = [];
        for (var turn = from; turn <= to; turn++)
        {
            last = cell.Tick(turn);
        }

        return last;
    }

    private static Cell TwoPlayers(int distanceCm)
    {
        var cell = new Cell();
        cell.Join(1, Origin, "abc");
        cell.Join(2, new State(distanceCm, 0, 0), "abc");
        return cell;
    }

    // Moves player 2 by 80 cm between client turns 1 and 2: 1200 cm/s, running.
    private static void RunTwo(Cell cell, int fromXCm)
    {
        cell.Update(2, new PlayerState(1, new State(fromXCm, 0, 0)));
        cell.Update(2, new PlayerState(2, new State(fromXCm + 80, 0, 0)));
    }

    [Fact]
    public void TwentyTurnsAgainstAStillTargetAtSixtyMetresGiveTenPercent()
    {
        var cell = TwoPlayers(6000);

        Assert.Equal(2, cell.Mark(1, cell.Turn));

        Assert.Equal(10, LockSeenBy(TickThrough(cell, 1, 20), 1, 2));
    }

    [Fact]
    public void AStillTargetAtSixtyMetresStopsAtFortyPercent()
    {
        var cell = TwoPlayers(6000);
        cell.Mark(1, cell.Turn);

        Assert.Equal(40, LockSeenBy(TickThrough(cell, 1, 80), 1, 2));
        Assert.Equal(40, LockSeenBy(TickThrough(cell, 81, 200), 1, 2));
    }

    [Fact]
    public void ARunningTargetReachesFullAfterFortyTurns()
    {
        var cell = TwoPlayers(6000);
        RunTwo(cell, 6000);
        cell.Mark(1, cell.Turn);

        Assert.Equal(97, LockSeenBy(TickThrough(cell, 1, 39), 1, 2));
        Assert.Equal(100, LockSeenBy(cell.Tick(40), 1, 2));
    }

    [Fact]
    public void AStillTargetAtTwentyMetresReachesFull()
    {
        var cell = TwoPlayers(2000);
        cell.Mark(1, cell.Turn);

        Assert.Equal(100, LockSeenBy(TickThrough(cell, 1, 200), 1, 2));
    }

    [Fact]
    public void ATargetThatStopsRunningSinksToFortyPercentOverTwelveSeconds()
    {
        var cell = TwoPlayers(6000);
        RunTwo(cell, 6000);
        cell.Mark(1, cell.Turn);
        TickThrough(cell, 1, 40);

        // Still again: the same place at a later client turn.
        cell.Update(2, new PlayerState(3, new State(6080, 0, 0)));

        Assert.Equal(99, LockSeenBy(cell.Tick(41), 1, 2));
        Assert.Equal(40, LockSeenBy(TickThrough(cell, 42, 160), 1, 2));
    }

    [Fact]
    public void OnlyTheMarkerSeesTheLock()
    {
        var cell = TwoPlayers(6000);
        cell.Mark(1, cell.Turn);

        Assert.Equal(0, LockSeenBy(TickThrough(cell, 1, 20), 2, 1));
    }

    [Fact]
    public void ClearingGivesNoLock()
    {
        var cell = TwoPlayers(6000);
        cell.Mark(1, cell.Turn);
        TickThrough(cell, 1, 20);

        Assert.True(cell.ClearMark(1));

        Assert.Equal(0, LockSeenBy(cell.Tick(21), 1, 2));
    }

    [Fact]
    public void ClearingWithoutAMarkChangesNothing()
    {
        var cell = TwoPlayers(6000);

        Assert.False(cell.ClearMark(1));
        Assert.False(cell.ClearMark(9));
        Assert.Equal(0, LockSeenBy(cell.Tick(1), 1, 2));
    }

    [Fact]
    public void MarkingTwiceKeepsTheLock()
    {
        var cell = TwoPlayers(6000);
        cell.Mark(1, cell.Turn);
        TickThrough(cell, 1, 20);

        Assert.Null(cell.Mark(1, cell.Turn));

        Assert.Equal(10, LockSeenBy(cell.Tick(21), 1, 2));
    }

    [Fact]
    public void ATargetBeyondRangeDropsTheLockForGood()
    {
        var cell = TwoPlayers(6000);
        cell.Mark(1, cell.Turn);
        TickThrough(cell, 1, 20);

        cell.Update(2, new PlayerState(1, new State(10001, 0, 0)));
        Assert.Equal(0, LockSeenBy(cell.Tick(21), 1, 2));

        cell.Update(2, new PlayerState(2, new State(6000, 0, 0)));
        Assert.Equal(0, LockSeenBy(TickThrough(cell, 22, 30), 1, 2));
    }

    [Fact]
    public void ATargetAtExactlyAHundredMetresCanBeMarked()
    {
        // Player 2 runs the last 80 cm to exactly 100 m, so player 1 perceives it at the decision of turn 10.
        var cell = TwoPlayers(9920);
        RunTwo(cell, 9920);
        TickThrough(cell, 1, 10);

        Assert.Equal(2, cell.Mark(1, cell.Turn));
    }

    [Fact]
    public void MarkingWithNobodyInRangeDoesNothing()
    {
        // Player 2 runs, so player 1 perceives it beyond the mark range and its (absent) lock can be read.
        var cell = TwoPlayers(10001);
        RunTwo(cell, 10001);

        Assert.Null(cell.Mark(1, cell.Turn));
        Assert.Equal(0, LockSeenBy(TickThrough(cell, 1, 20), 1, 2));

        var alone = new Cell();
        alone.Join(1, Origin, "abc");
        Assert.Null(alone.Mark(1, alone.Turn));
        Assert.Null(alone.Mark(9, alone.Turn));
        Assert.Empty(alone.Tick(1).Single().Message.Others);
    }

    [Fact]
    public void TheNearestOtherIsMarked()
    {
        var cell = new Cell();
        cell.Join(1, Origin, "abc");
        cell.Join(2, new State(5000, 0, 0), "abc");
        cell.Join(3, new State(0, 4000, 0), "abc");

        Assert.Equal(3, cell.Mark(1, cell.Turn));
    }

    [Fact]
    public void ATargetThatLeavesDropsTheLock()
    {
        var cell = new Cell();
        cell.Join(1, Origin, "abc");
        cell.Join(2, new State(6000, 0, 0), "abc");
        cell.Join(3, new State(9000, 0, 0), "abc");
        cell.Mark(1, cell.Turn);
        TickThrough(cell, 1, 20);

        cell.Leave(2);
        cell.Tick(21);
        cell.Join(2, new State(6000, 0, 0), "abc");

        Assert.Equal(0, LockSeenBy(cell.Tick(22), 1, 2));
    }

    [Fact]
    public void AMarkerThatIsHandedOverOrLeavesLosesItsLock()
    {
        var cell = TwoPlayers(6000);
        cell.Mark(1, cell.Turn);
        TickThrough(cell, 1, 20);

        var handOver = cell.Release(1)!;
        cell.Adopt(handOver);

        Assert.Equal(0, LockSeenBy(cell.Tick(21), 1, 2));

        cell.Mark(1, cell.Turn);
        cell.Leave(1);
        cell.Join(1, Origin, "abc");

        Assert.Equal(0, LockSeenBy(cell.Tick(22), 1, 2));
    }

    [Fact]
    public void AStillShadowIsLockedLikeAMember()
    {
        var cell = new Cell();
        cell.Join(1, Origin, "abc");
        cell.SetShadows(2, [new Other(7, new State(6000, 0, 0))], 0);
        cell.Tick(0);

        Assert.Equal(7, cell.Mark(1, cell.Turn));

        IReadOnlyList<(int PlayerId, WorldState Message)> last = [];
        for (uint turn = 1; turn <= 20; turn++)
        {
            cell.SetShadows(2, [new Other(7, new State(6000, 0, 0))], turn);
            last = cell.Tick(turn);
        }

        Assert.Equal(10, LockSeenBy(last, 1, 7));
    }

    [Fact]
    public void ARunningShadowIsLockedAtTheRunningRateOnceASecondOfItHasCome()
    {
        var cell = new Cell();
        cell.Join(1, Origin, "abc");
        cell.SetShadows(2, [new Other(7, new State(6000, 0, 0))], 0);
        cell.Tick(0);
        cell.Mark(1, cell.Turn);

        // 80 cm a server turn is 800 cm/s, running. The first 10 turns it is still: less than a second has come.
        IReadOnlyList<(int PlayerId, WorldState Message)> last = [];
        for (uint turn = 1; turn <= 14; turn++)
        {
            cell.SetShadows(2, [new Other(7, new State(6000 + (80 * (int)turn), 0, 0))], turn);
            last = cell.Tick(turn);
        }

        // 9 turns at 5, then 5 turns at 25.
        Assert.Equal(17, LockSeenBy(last, 1, 7));
    }

    [Fact]
    public void AShadowThatComesTwiceInATurnIsTimedFromTheFirst()
    {
        var cell = new Cell();
        cell.Join(1, Origin, "abc");
        cell.Mark(1, cell.Turn);
        for (uint turn = 0; turn <= 10; turn++)
        {
            cell.SetShadows(2, [new Other(7, new State(6000 + (80 * (int)turn), 0, 0))], turn);
            cell.SetShadows(2, [new Other(7, new State(9999, 0, 0), Pace: (byte)Pace.Run)], turn);
        }
        cell.Tick(10);

        Assert.Equal(7, cell.Mark(1, cell.Turn));
        cell.SetShadows(2, [new Other(7, new State(6880, 0, 0))], 11);

        // Running: 800 cm in the last 10 turns is 800 cm/s. Timed from the second copy of each turn, it would have
        // jumped 3119 cm in a second, too fast to be true, and been still.
        Assert.Equal(2, LockSeenBy(cell.Tick(11), 1, 7));
    }

    [Fact]
    public void AShadowThatGoesAwayAndComesBackStartsStill()
    {
        var cell = new Cell();
        cell.Join(1, Origin, "abc");
        for (uint turn = 0; turn <= 10; turn++)
        {
            cell.SetShadows(2, [new Other(7, new State(6000 + (80 * (int)turn), 0, 0))], turn);
            cell.Tick(turn);
        }

        cell.SetShadows(2, [], 11);
        cell.Tick(11);
        cell.SetShadows(2, [new Other(7, new State(6000, 0, 0))], 12);
        cell.Mark(1, cell.Turn);

        Assert.Equal(0, LockSeenBy(cell.Tick(12), 1, 7));
        cell.SetShadows(2, [new Other(7, new State(6000, 0, 0))], 13);
        Assert.Equal(1, LockSeenBy(cell.Tick(13), 1, 7));
    }

    [Fact]
    public void ABridgeKeepsTheMovementItWasReleasedWith()
    {
        var cell = TwoPlayers(6000);
        RunTwo(cell, 6000);
        cell.Release(2);

        Assert.Equal(2, cell.Mark(1, cell.Turn));

        Assert.Equal(5, LockSeenBy(TickThrough(cell, 1, 2), 1, 2));
    }

    [Fact]
    public void AFullLockOnARunningTargetStaysFullAcrossItsHandOver()
    {
        var cell = TwoPlayers(6000);
        RunTwo(cell, 6000);
        cell.Mark(1, cell.Turn);
        Assert.Equal(100, LockSeenBy(TickThrough(cell, 1, 40), 1, 2));

        cell.Release(2);
        Assert.Equal(100, LockSeenBy(cell.Tick(41), 1, 2));

        // The neighbour's shadows of player 2 keep running, 80 cm a server turn.
        for (uint turn = 42; turn <= 70; turn++)
        {
            cell.SetShadows(2, [new Other(2, new State(6080 + (80 * (int)(turn - 41)), 0, 0))], turn);
            Assert.Equal(100, LockSeenBy(cell.Tick(turn), 1, 2));
        }
    }

    [Fact]
    public void AShadowDroppedForAReplacedServerKeepsItsMovementAsABridge()
    {
        var cell = new Cell();
        cell.Join(1, Origin, "abc");
        for (uint turn = 0; turn <= 10; turn++)
        {
            cell.SetShadows(2, [new Other(7, new State(6000 + (80 * (int)turn), 0, 0))], turn);
            cell.Tick(turn);
        }

        cell.DropShadowsOf(2);
        Assert.Equal(7, cell.Mark(1, cell.Turn));

        Assert.Equal(5, LockSeenBy(TickThrough(cell, 11, 12), 1, 7));
    }

    [Fact]
    public void AMarkIsShownAtOnceAndOnlyToTheMarkerOnItsTarget()
    {
        var cell = new Cell();
        cell.Join(1, Origin, "abc");
        cell.Join(2, new State(6000, 0, 0), "abc");
        cell.Join(3, new State(7000, 0, 0), "abc");
        cell.Mark(1, cell.Turn);

        var tick = cell.Tick(1);

        Assert.True(MarkedSeenBy(tick, 1, 2));
        Assert.Equal(0, LockSeenBy(tick, 1, 2));
        Assert.False(MarkedSeenBy(tick, 1, 3));
        Assert.False(MarkedSeenBy(tick, 2, 1));
    }

    [Fact]
    public void ClearingShowsNoMark()
    {
        var cell = TwoPlayers(6000);
        cell.Mark(1, cell.Turn);
        cell.Tick(1);

        cell.ClearMark(1);

        Assert.False(MarkedSeenBy(cell.Tick(2), 1, 2));
    }

    [Fact]
    public void AMarkTheServerDropsIsNoLongerShown()
    {
        var cell = TwoPlayers(6000);
        cell.Mark(1, cell.Turn);
        Assert.True(MarkedSeenBy(cell.Tick(1), 1, 2));

        cell.Update(2, new PlayerState(1, new State(10001, 0, 0)));
        Assert.False(MarkedSeenBy(cell.Tick(2), 1, 2));

        cell.Update(2, new PlayerState(2, new State(6000, 0, 0)));
        Assert.Equal(2, cell.Mark(1, cell.Turn));
        Assert.True(MarkedSeenBy(cell.Tick(3), 1, 2));

        cell.Leave(2);
        cell.Tick(4);
        cell.Join(2, new State(6000, 0, 0), "abc");
        Assert.False(MarkedSeenBy(cell.Tick(5), 1, 2));
    }

    [Fact]
    public void AClickMarksTheOneThatIsNamedAndNotTheNearest()
    {
        var cell = TwoPlayers(500);
        cell.Join(3, new State(0, 2000, 0), "abc");

        Assert.Equal(3, cell.Mark(1, cell.Turn, 3));

        var tick = cell.Tick(1);
        Assert.True(MarkedSeenBy(tick, 1, 3));
        Assert.Equal(0, LockSeenBy(tick, 1, 3));
        Assert.False(MarkedSeenBy(tick, 1, 2));
    }

    [Fact]
    public void AnotherNamedTakesTheMarkOver()
    {
        var cell = TwoPlayers(6000);
        cell.Join(3, new State(0, 7000, 0), "abc");
        Assert.Equal(2, cell.Mark(1, cell.Turn, 2));
        Assert.Equal(40, LockSeenBy(TickThrough(cell, 1, 80), 1, 2));

        Assert.Equal(3, cell.Mark(1, cell.Turn, 3));

        var tick = cell.Tick(81);
        Assert.True(MarkedSeenBy(tick, 1, 3));
        Assert.Equal(0, LockSeenBy(tick, 1, 3));
        Assert.False(MarkedSeenBy(tick, 1, 2));
        Assert.Equal(0, LockSeenBy(tick, 1, 2));
    }

    [Fact]
    public void TheSameOneNamedKeepsItsLock()
    {
        var cell = TwoPlayers(6000);
        cell.Mark(1, cell.Turn);
        TickThrough(cell, 1, 80);

        Assert.Null(cell.Mark(1, cell.Turn, 2));

        Assert.Equal(40, LockSeenBy(cell.Tick(81), 1, 2));
    }

    // Player 1 has marked player 2. The others are each out of it for one reason alone: player 3 is perceived but 1 cm too far
    // away, player 4 is in range but too still to be perceived, and player 5 is near but down where one gets up again.
    [Theory]
    [InlineData(1, 3)]
    [InlineData(1, 4)]
    [InlineData(1, 5)]
    [InlineData(1, 1)]
    [InlineData(1, 99)]
    [InlineData(1, -2)]
    [InlineData(5, 2)]
    public void OneWhoMayNotBeMarkedIsRefusedAndTheOldMarkStays(int marker, int whom)
    {
        var cell = new Cell { Distress = true, Outpost = true };
        cell.Join(1, Origin, "abc");
        cell.Join(2, new State(2000, 0, 0), "abc");
        cell.Join(3, new State(0, 9921, 0), "abc");
        cell.Join(4, new State(-9000, 0, 0), "abc");
        cell.Join(5, new State(500, 0, 0), "abc", condition: new Condition(0, BodyState.Downed));
        cell.Update(3, new PlayerState(1, new State(0, 9921, 0)));
        cell.Update(3, new PlayerState(2, new State(0, 10001, 0)));
        Assert.Equal(2, cell.Mark(1, cell.Turn, 2));
        var others = TickThrough(cell, 1, 20).Single(t => t.PlayerId == 1).Message.Others.Select(o => o.PlayerId).ToList();
        Assert.Contains(3, others);
        Assert.DoesNotContain(4, others);
        Assert.Contains(5, others);
        var held = cell.Copies.Select(c => (c.PlayerId, c.LockTarget, c.LockQuality)).ToList();
        Assert.Contains(held, h => h is { PlayerId: 1, LockTarget: 2, LockQuality: > 0 });

        Assert.Null(cell.Mark(marker, cell.Turn, whom));

        Assert.Equal(held, cell.Copies.Select(c => (c.PlayerId, c.LockTarget, c.LockQuality)));
        Assert.True(MarkedSeenBy(cell.Tick(21), 1, 2));
    }

    [Fact]
    public void TheNearestIsStillRefusedWithAMarkHeld()
    {
        var cell = TwoPlayers(6000);
        cell.Mark(1, cell.Turn);
        TickThrough(cell, 1, 20);
        cell.Join(3, new State(0, 500, 0), "abc");

        Assert.Null(cell.Mark(1, cell.Turn, 0));

        var tick = cell.Tick(21);
        Assert.Equal(10, LockSeenBy(tick, 1, 2));
        Assert.False(MarkedSeenBy(tick, 1, 3));
    }
}
