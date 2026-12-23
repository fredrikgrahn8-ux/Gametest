using Gametest.Logic.Things;
using Xunit;

namespace Gametest.Logic.Tests.Things;

public class CarriedLoadTests
{
    [Fact]
    public void TheFiguresAreTwoPercentLouderFivePerMilleSlowerAndNeverBelowEightHundredFifty()
    {
        Assert.Equal(2, CarriedLoad.SignaturePercentPerKilogram);
        Assert.Equal(5, CarriedLoad.SpeedPermillePerKilogram);
        Assert.Equal(850, CarriedLoad.SlowestSpeedPermille);
    }

    [Theory]
    [InlineData(0, 0)]
    [InlineData(499, 0)]
    [InlineData(500, 1)]
    [InlineData(5803, 6)]
    [InlineData(27_475, 27)]
    [InlineData(30_000, 30)]
    public void KilogramsAreGramsRoundedHalfAwayFromZero(int grams, int kilograms) =>
        Assert.Equal(kilograms, CarriedLoad.Kilograms(grams));

    [Fact]
    public void ANegativeWeightIsRefused() =>
        Assert.Throws<ArgumentOutOfRangeException>(() => CarriedLoad.Kilograms(-1));

    [Theory]
    [InlineData(0, 1000)]
    [InlineData(5803, 970)]
    [InlineData(27_475, 865)]
    [InlineData(29_000, 855)]
    [InlineData(30_000, 850)]
    [InlineData(31_000, 850)]
    [InlineData(40_000, 850)]
    public void TheSpeedPermilleFallsPerKilogramDownToTheFloor(int grams, int permille) =>
        Assert.Equal(permille, CarriedLoad.SpeedPermille(grams));

    [Theory]
    [InlineData(800, 0, 800)]
    [InlineData(800, 27_475, 692)]
    [InlineData(500, 27_475, 432)]
    [InlineData(150, 27_475, 129)]
    [InlineData(800, 30_000, 680)]
    public void ASpeedIsScaledByThePermilleAndFloored(int empty, int grams, int expected) =>
        Assert.Equal(expected, CarriedLoad.SpeedCmPerSecond(empty, grams));

    [Fact]
    public void ANegativeSpeedIsRefused() =>
        Assert.Throws<ArgumentOutOfRangeException>(() => CarriedLoad.SpeedCmPerSecond(-1, 0));

    [Fact]
    public void ANegativeWeightIsRefusedForSpeedToo()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => CarriedLoad.SpeedPermille(-1));
        Assert.Throws<ArgumentOutOfRangeException>(() => CarriedLoad.SpeedCmPerSecond(800, -1));
    }
}
