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
            Assert.Equal(Pace.Run, Paces.FromSpeed(CarriedLoad.SpeedCmPerSecond(FootSpeeds.RunCmPerSecond, grams)));
        }
    }
}
