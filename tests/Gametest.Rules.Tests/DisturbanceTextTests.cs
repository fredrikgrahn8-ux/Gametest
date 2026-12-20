using Gametest.Logic.Things;
using Gametest.Logic.Work;

namespace Gametest.Rules.Tests;

// The words for the disturbances.
public class DisturbanceTextTests
{
    private const int LongestLine = 84;

    [Fact]
    public void TheLocksWords()
    {
        Assert.Equal("the lock's countdown", DisturbanceText.Name(DisturbanceKind.LockCountdown));
        Assert.Equal("the lock counts toward an alarm", DisturbanceText.Comes(DisturbanceKind.LockCountdown));
        Assert.Equal("the lock is worn 30 %", DisturbanceText.Cause(DisturbanceKind.LockCountdown));
        Assert.Equal("the alarm goes off", DisturbanceText.Price(DisturbanceKind.LockCountdown, 1));
        Assert.Equal(
            "the alarm goes off, heard to 1000 m for 60 s",
            DisturbanceText.Consequence(DisturbanceKind.LockCountdown, 1));
    }

    [Fact]
    public void TheComesLineTellsTheRowsSeconds()
    {
        Assert.Equal(
            "the lock counts toward an alarm, 10 s to answer",
            DisturbanceText.Came(Disturbances.ForSilo(1, WorkWay.Fast)!));
        Assert.Equal(
            "the lock counts toward an alarm, 7 s to answer",
            DisturbanceText.Came(new Disturbance(DisturbanceKind.LockCountdown, 1, [WorkWay.Fast], 50, 7, ToolAbility.FreezeTheCounter)));
    }

    [Fact]
    public void NoneHasNoWords()
    {
        foreach (var kind in new[] { DisturbanceKind.None, (DisturbanceKind)200 })
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => DisturbanceText.Name(kind));
            Assert.Throws<ArgumentOutOfRangeException>(() => DisturbanceText.Comes(kind));
            Assert.Throws<ArgumentOutOfRangeException>(() => DisturbanceText.Cause(kind));
            Assert.Throws<ArgumentOutOfRangeException>(() => DisturbanceText.Price(kind, 1));
            Assert.Throws<ArgumentOutOfRangeException>(() => DisturbanceText.Consequence(kind, 1));
        }
    }

    [Fact]
    public void TheLockIsShownAheadInFastAndSafe()
    {
        Assert.Equal(
            [
                "step 2, fast: the lock counts toward an alarm at 15 s (the lock is worn 30 %)",
                "10 s to answer: Freeze the Counter (breaching tool), or the alarm goes off",
            ],
            DisturbanceText.Ahead(1, WorkWay.Fast));
        Assert.Equal(
            [
                "step 2, safe: the lock counts toward an alarm at 45 s (the lock is worn 30 %)",
                "10 s to answer: Freeze the Counter (breaching tool), or the alarm goes off",
            ],
            DisturbanceText.Ahead(1, WorkWay.Safe));
    }

    [Fact]
    public void QuietIsQuiet() =>
        Assert.Equal(["step 2, quiet: nothing disturbs it"], DisturbanceText.Ahead(1, WorkWay.Quiet));

    [Fact]
    public void TheCasingIsNotDisturbedYet() =>
        Assert.Equal(["step 1, fast: nothing disturbs it"], DisturbanceText.Ahead(0, WorkWay.Fast));

    [Fact]
    public void AnOpenSiloHasNothingAhead()
    {
        Assert.Empty(DisturbanceText.Ahead(4, WorkWay.Fast));
        Assert.Empty(DisturbanceText.Ahead(7, WorkWay.Safe));
    }

    [Theory]
    [InlineData(250, 150, false, 0L, 10)]
    [InlineData(250, 241, false, 0L, 1)]
    [InlineData(250, 249, true, 50L, 1)]
    [InlineData(250, 250, false, 0L, 0)]
    [InlineData(250, 240, false, 5000L, 1)]
    [InlineData(250, 100, false, 0L, 10)]
    [InlineData(250, 260, false, 0L, 0)]
    [InlineData(250, 150, true, 2000L, 8)]
    public void SecondsLeftCountDown(int endTurn, int turnsIntoStep, bool working, long msSince, int expected) =>
        Assert.Equal(expected, DisturbanceText.SecondsLeft(endTurn, turnsIntoStep, working, msSince));

    [Fact]
    public void TheMillisecondsSinceCountOnlyWhileWorking()
    {
        Assert.Equal(1, DisturbanceText.SecondsLeft(250, 240, false, 5000));
        Assert.Equal(0, DisturbanceText.SecondsLeft(250, 240, true, 5000));
    }

    [Fact]
    public void TheLineFollowsThePhase()
    {
        const DisturbanceKind kind = DisturbanceKind.LockCountdown;
        Assert.Equal(
            "the lock counts toward an alarm: 7 s · answer: Freeze the Counter",
            DisturbanceText.Line(kind, DisturbancePhase.Counting, 7, false));
        Assert.Equal(
            "the lock counts toward an alarm · answer: Freeze the Counter",
            DisturbanceText.Line(kind, DisturbancePhase.Counting, null, false));
        Assert.Equal(
            "the lock's countdown answered with Freeze the Counter",
            DisturbanceText.Line(kind, DisturbancePhase.Answered, null, false));
        Assert.Equal(
            "the alarm sounds, heard to 1000 m",
            DisturbanceText.Line(kind, DisturbancePhase.WentOff, null, true));
        Assert.Equal("the alarm went off", DisturbanceText.Line(kind, DisturbancePhase.WentOff, null, false));
        Assert.Equal(
            "the alarm sounds, heard to 1000 m",
            DisturbanceText.Line(kind, DisturbancePhase.Ahead, null, true));
        Assert.Equal(string.Empty, DisturbanceText.Line(kind, DisturbancePhase.Ahead, null, false));
        Assert.Equal(string.Empty, DisturbanceText.Line(DisturbanceKind.None, DisturbancePhase.Ahead, null, false));
    }

    [Fact]
    public void EveryAheadLineFitsThePanel()
    {
        var longest = 0;
        for (var done = 0; done <= 5; done++)
        {
            foreach (var way in WorkWays.Shown)
            {
                foreach (var line in DisturbanceText.Ahead(done, way))
                {
                    longest = Math.Max(longest, line.Length);
                    Assert.True(line.Length <= LongestLine, line);
                }
            }
        }

        Assert.Equal(77, longest);
    }
}
