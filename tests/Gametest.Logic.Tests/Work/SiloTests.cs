using Gametest.Logic.Work;
using Xunit;

namespace Gametest.Logic.Tests.Work;

public class SiloTests
{
    [Fact]
    public void TheSiloHasThe4StepsOfTheExampleInOrder()
    {
        Assert.Equal(
            ["break the casing", "bypass the lock", "release the vessel", "lift aboard"],
            Silo.Steps.Select(s => s.Name));
        Assert.Equal([40, 30, 30, 20], Silo.Steps.Select(s => s.Seconds));
        Assert.Equal([150, 20, 120, 60], Silo.Steps.Select(s => s.Sound));
        Assert.Equal([40, 5, 100, 120], Silo.Steps.Select(s => s.Vibration));
        Assert.Equal(120, Silo.TotalSeconds);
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
    public void TheTestBuoyHearsTheCasingFromTheFirstPlace()
    {
        Assert.Equal(Channels.Sound, Sensing.Notices(Buoy.Test, Silo.Steps[0].Strengths, 10_000));
        Assert.Equal(Channels.None, Sensing.Notices(Buoy.Test, Silo.Steps[1].Strengths, 10_000));
        Assert.Equal(
            Channels.Sound | Channels.Vibration, Sensing.Notices(Buoy.Test, Silo.Steps[2].Strengths, 10_000));
        Assert.Equal(Channels.Vibration, Sensing.Notices(Buoy.Test, Silo.Steps[3].Strengths, 10_000));
    }
}
