using Gametest.Logic.Things;
using Gametest.Logic.Work;
using Xunit;

namespace Gametest.Logic.Tests.Work;

public class LockRepairTests
{
    private static readonly WorkWay[] Ways = [WorkWay.Fast, WorkWay.Quiet, WorkWay.Safe];

    private static int[] Column(WorkWay way, Func<WorkStep, int> pick) =>
        [.. LockRepair.Steps.Select(s => pick(s.In(way)))];

    [Fact]
    public void TheRepairHasThreeStepsInThreeWays()
    {
        Assert.Equal(["open the cover", "mend the springs", "set and test it"], LockRepair.Steps.Select(s => s.Name));
        Assert.Equal([20, 30, 25], Column(WorkWay.Fast, s => s.Seconds));
        Assert.Equal([90, 150, 75], Column(WorkWay.Quiet, s => s.Seconds));
        Assert.Equal([50, 90, 40], Column(WorkWay.Safe, s => s.Seconds));
        Assert.Equal([60, 40, 30], Column(WorkWay.Fast, s => s.Sound));
        Assert.Equal([5, 5, 5], Column(WorkWay.Quiet, s => s.Sound));
        Assert.Equal([20, 15, 10], Column(WorkWay.Safe, s => s.Sound));
        Assert.Equal([20, 10, 5], Column(WorkWay.Fast, s => s.Vibration));
        Assert.Equal([2, 1, 1], Column(WorkWay.Quiet, s => s.Vibration));
        Assert.Equal([5, 3, 2], Column(WorkWay.Safe, s => s.Vibration));
        foreach (var step in LockRepair.Steps)
        {
            Assert.Equal(1, step.Hands);
            Assert.False(step.FastOneAnchor);
            foreach (var way in Ways)
            {
                Assert.Equal(0, step.OreLost(way));
                Assert.False(step.Breaks(way));
            }
        }
    }

    [Fact]
    public void TheTotalsAreSeventyFiveThreeHundredFifteenAndOneHundredEighty()
    {
        Assert.Equal(75, LockRepair.TotalSeconds(WorkWay.Fast));
        Assert.Equal(315, LockRepair.TotalSeconds(WorkWay.Quiet));
        Assert.Equal(180, LockRepair.TotalSeconds(WorkWay.Safe));
        Assert.Equal(30, LockRepair.MaxLost(WorkWay.Fast));
        Assert.Equal(0, LockRepair.MaxLost(WorkWay.Quiet));
        Assert.Equal(0, LockRepair.MaxLost(WorkWay.Safe));
        Assert.All(LockRepair.Steps, s => Assert.Equal(10, s.FastMaxLoss));
    }

    [Fact]
    public void TheWaysOutsideTheThreeThrow()
    {
        var ex = Assert.Throws<ArgumentOutOfRangeException>(() => LockRepair.TotalSeconds((WorkWay)99));
        Assert.Equal("way", ex.ParamName);
        Assert.Throws<ArgumentOutOfRangeException>(() => LockRepair.MaxLost((WorkWay)99));
    }

    [Fact]
    public void TheWholeLockIsSeventyOfAHundred()
    {
        Assert.Equal(70, LockRepair.Whole.Now);
        Assert.Equal(100, LockRepair.Whole.Max);
        Assert.Equal(20, LockRepair.LowerBy);
    }

    [Fact]
    public void MendingLowersTheMaximum()
    {
        Assert.Equal(new Durability(70, 80), LockRepair.Mended(0));
        Assert.Equal(new Durability(70, 70), LockRepair.Mended(10));
        Assert.Equal(new Durability(50, 50), LockRepair.Mended(30));
        var ex = Assert.Throws<ArgumentOutOfRangeException>(() => LockRepair.Mended(-1));
        Assert.Equal("lowered", ex.ParamName);
        Assert.False(string.IsNullOrEmpty(ex.Message));
    }
}
