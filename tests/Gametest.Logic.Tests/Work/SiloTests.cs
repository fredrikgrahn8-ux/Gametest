using Gametest.Logic.Work;
using Xunit;

namespace Gametest.Logic.Tests.Work;

public class SiloTests
{
    private static void Check(WorkWay way, int[] seconds, int[] sounds, int[] vibrations)
    {
        Assert.Equal(seconds, Silo.Steps.Select(s => s.In(way).Seconds));
        Assert.Equal(sounds, Silo.Steps.Select(s => s.In(way).Sound));
        Assert.Equal(vibrations, Silo.Steps.Select(s => s.In(way).Vibration));
    }

    [Fact]
    public void TheSiloHasThe4StepsOfTheExampleInOrder() =>
        Assert.Equal(
            ["break the casing", "bypass the lock", "free the ore tank", "lift aboard"],
            Silo.Steps.Select(s => s.Name));

    [Fact]
    public void TheOrderIsTheCasingThenTheLockAndTheVesselThenTheLift()
    {
        Assert.Equal(4, Silo.Before.Count);
        Assert.Empty(Silo.Before[0]);
        Assert.Equal([0], Silo.Before[1]);
        Assert.Equal([0], Silo.Before[2]);
        Assert.Equal([1, 2], Silo.Before[3]);
    }

    [Fact]
    public void FastIsBatch27sFigures() =>
        Check(WorkWay.Fast, [40, 30, 30, 20], [150, 20, 120, 60], [40, 5, 100, 120]);

    [Fact]
    public void QuietTakesElevenMinutes() =>
        Check(WorkWay.Quiet, [220, 165, 165, 110], [20, 5, 15, 10], [5, 1, 10, 15]);

    [Fact]
    public void SafeLiesInBetween() =>
        Check(WorkWay.Safe, [120, 90, 90, 60], [60, 10, 50, 30], [20, 3, 40, 50]);

    [Fact]
    public void TheWholeJobTakesTwoElevenOrSixMinutes()
    {
        Assert.Equal(120, Silo.TotalSeconds(WorkWay.Fast));
        Assert.Equal(660, Silo.TotalSeconds(WorkWay.Quiet));
        Assert.Equal(360, Silo.TotalSeconds(WorkWay.Safe));
    }

    [Fact]
    public void TheSiloStandsBesideTheFirstValleyPlace()
    {
        Assert.Equal(-110_000, Silo.XCm);
        Assert.Equal(-300, Silo.ZCm);
        Assert.Equal(300, Silo.WidthCm);
        Assert.Equal(300, Silo.DepthCm);
        Assert.Equal(600, Silo.HeightCm);
        Assert.Equal(350, Silo.ReachCm);
    }

    [Fact]
    public void ReachIsThreeAndAHalfMetresFromTheCentre()
    {
        Assert.True(Silo.InReach(-110_000, 0));
        Assert.True(Silo.InReach(-110_000, 50));
        Assert.False(Silo.InReach(-110_000, 51));
        Assert.False(Silo.InReach(-110_000, 500));
        Assert.True(Silo.InReach(-110_350, -300));
        Assert.False(Silo.InReach(-110_351, -300));
        Assert.True(Silo.InReach(-109_650, -300));
        Assert.False(Silo.InReach(-109_649, -300));
        Assert.True(Silo.InReach(-110_000, -650));
        Assert.False(Silo.InReach(-110_000, -651));
        Assert.False(Silo.InReach(int.MaxValue, int.MinValue));
    }

    [Fact]
    public void TheTestBuoyHearsFastAndNotQuietOrSafe()
    {
        Channels[] fast = [Channels.Sound, Channels.None, Channels.Sound | Channels.Vibration, Channels.Vibration];
        for (var i = 0; i < 4; i++)
        {
            Assert.Equal(fast[i], Sensing.Notices(Buoy.Test, Silo.Steps[i].In(WorkWay.Fast).Strengths, 10_000));
            Assert.Equal(Channels.None, Sensing.Notices(Buoy.Test, Silo.Steps[i].In(WorkWay.Quiet).Strengths, 10_000));
            Assert.Equal(Channels.None, Sensing.Notices(Buoy.Test, Silo.Steps[i].In(WorkWay.Safe).Strengths, 10_000));
        }
    }

    [Fact]
    public void TheSiloHoldsAThousandOre()
    {
        Assert.Equal(1000, Silo.Ore);
        Assert.Equal(1_000_000, Silo.ThingId);
    }

    [Fact]
    public void OnlyTheVesselHasAPrice()
    {
        Assert.Equal([0, 0, 100, 0], Silo.Steps.Select(s => s.OreLost(WorkWay.Fast)));
        Assert.Equal([0, 0, 0, 0], Silo.Steps.Select(s => s.OreLost(WorkWay.Quiet)));
        Assert.Equal([0, 0, 0, 0], Silo.Steps.Select(s => s.OreLost(WorkWay.Safe)));
    }

    [Fact]
    public void TheVesselCostsATenth() => Assert.Equal(Silo.Ore, Silo.Steps[2].FastOre * 10);

    [Fact]
    public void TheWholeJobLosesATenthFastAndNothingOtherwise()
    {
        Assert.Equal(100, Silo.OreLost(WorkWay.Fast));
        Assert.Equal(0, Silo.OreLost(WorkWay.Quiet));
        Assert.Equal(0, Silo.OreLost(WorkWay.Safe));
    }

    [Fact]
    public void TheSilosLockIsWornThirtyPercent() => Assert.Equal(30, Silo.Numbers.LockWearPercent);

    [Fact]
    public void TheSilosCasingWallIsTwelveMillimetres() => Assert.Equal(12, Silo.Numbers.CasingWallMm);

    [Fact]
    public void OnlyTheLiftNeedsTwo() =>
        Assert.Equal([1, 1, 1, 2], Silo.Steps.Select(s => s.Hands));

    [Fact]
    public void TheFastLiftIsOnOneAnchorPoint()
    {
        Assert.False(Silo.Steps[0].FastOneAnchor);
        Assert.False(Silo.Steps[1].FastOneAnchor);
        Assert.False(Silo.Steps[2].FastOneAnchor);
        Assert.True(Silo.Steps[3].FastOneAnchor);
    }

    [Fact]
    public void TheSplitGivesTheOddOreToTheFirst()
    {
        Assert.Equal([450, 450], Silo.Split(900, 2));
        Assert.Equal([451, 450], Silo.Split(901, 2));
        Assert.Equal([1, 0], Silo.Split(1, 2));
        Assert.Equal([0, 0], Silo.Split(0, 2));
        Assert.Equal([900], Silo.Split(900, 1));
        Assert.Throws<ArgumentOutOfRangeException>(() => Silo.Split(-1, 1));
        Assert.Throws<ArgumentOutOfRangeException>(() => Silo.Split(9, 0));
        Assert.Throws<ArgumentOutOfRangeException>(() => Silo.Split(9, 3));
    }

    [Theory]
    [InlineData(0, 0)]
    [InlineData(1, 1)]
    [InlineData(2, 1)]
    [InlineData(901, 451)]
    [InlineData(1_000, 500)]
    public void TheOddOreIsInTheHalf(int ore, int half) => Assert.Equal(half, Silo.HalfOf(ore));

    [Fact]
    public void OnlyTheFastLockBreaks()
    {
        Assert.False(Silo.Steps[0].FastBreaks);
        Assert.True(Silo.Steps[1].FastBreaks);
        Assert.False(Silo.Steps[2].FastBreaks);
        Assert.False(Silo.Steps[3].FastBreaks);
        Assert.All(Silo.Steps, s => Assert.Equal(0, s.FastMaxLoss));
    }
}
