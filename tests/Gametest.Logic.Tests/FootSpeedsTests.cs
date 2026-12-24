using Gametest.Logic.Things;
using Xunit;

namespace Gametest.Logic.Tests;

public class FootSpeedsTests
{
    [Fact]
    public void TheSpeedsAreTheClientsOwnWhenEmpty()
    {
        Assert.Equal(150, CarriedLoad.SpeedCmPerSecond(FootSpeeds.CreepCmPerSecond, 0));
        Assert.Equal(500, CarriedLoad.SpeedCmPerSecond(FootSpeeds.WalkCmPerSecond, 0));
        Assert.Equal(170, CarriedLoad.SpeedCmPerSecond(FootSpeeds.StrollCmPerSecond, 0));
        Assert.Equal(800, CarriedLoad.SpeedCmPerSecond(FootSpeeds.RunCmPerSecond, 0));
        Assert.Equal(StepCheck.TopSpeedCmPerSecond, FootSpeeds.RunCmPerSecond);
    }

    [Fact]
    public void EverySlowedSpeedKeepsItsPaceForEveryWholeKilogramToForty()
    {
        for (var kg = 0; kg <= 40; kg++)
        {
            var grams = kg * 1000;
            Assert.Equal(Pace.Creep, Paces.FromSpeed(CarriedLoad.SpeedCmPerSecond(FootSpeeds.CreepCmPerSecond, grams)));
            Assert.Equal(Pace.Walk, Paces.FromSpeed(CarriedLoad.SpeedCmPerSecond(FootSpeeds.WalkCmPerSecond, grams)));
            Assert.Equal(Pace.Stroll, Paces.Of(CarriedLoad.SpeedCmPerSecond(FootSpeeds.StrollCmPerSecond, grams), true));
            Assert.Equal(Pace.Run, Paces.FromSpeed(CarriedLoad.SpeedCmPerSecond(FootSpeeds.RunCmPerSecond, grams)));
        }
    }

    [Fact]
    public void EachPaceHasItsSpeed()
    {
        Assert.Equal(0, FootSpeeds.Of(Pace.Still));
        Assert.Equal(FootSpeeds.CreepCmPerSecond, FootSpeeds.Of(Pace.Creep));
        Assert.Equal(FootSpeeds.StrollCmPerSecond, FootSpeeds.Of(Pace.Stroll));
        Assert.Equal(FootSpeeds.WalkCmPerSecond, FootSpeeds.Of(Pace.Walk));
        Assert.Equal(FootSpeeds.RunCmPerSecond, FootSpeeds.Of(Pace.Run));
        Assert.Throws<ArgumentOutOfRangeException>(() => FootSpeeds.Of((Pace)99));
    }
}
