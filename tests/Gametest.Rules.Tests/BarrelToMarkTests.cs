using Gametest.Rules.Bodies;

namespace Gametest.Rules.Tests;

/// <summary>How far whoever aims turns past the mark, and how far the barrel is raised, for the barrel to point at it.</summary>
public class BarrelToMarkTests
{
    [Fact]
    public void AtTwentyMetresItIsAFewTenthsOfADegree()
    {
        var (left, up) = BarrelToMark.Of(0.25, 0, 20);

        Assert.Equal(0.72, left, 0.01);
        Assert.Equal(0, up);
    }

    [Theory]
    [InlineData(2, 5.7)]
    [InlineData(-2, -5.7)]
    public void UphillItIsRaisedAndDownhillLowered(double over, double degrees) => Assert.Equal(degrees, BarrelToMark.Of(0.25, over, 20).Up, 0.1);

    [Theory]
    [InlineData(0.25, 0, 0.5, 6, 0)]
    [InlineData(0.25, 10, 5, 2.86, 12)]
    [InlineData(0.25, -10, 5, 2.86, -12)]
    [InlineData(0, 0, 0, 0, 0)]
    [InlineData(0.25, 1, 0, 6, 12)]
    [InlineData(-0.1, 0, 5, 0, 0)]
    public void CloseByItIsHeldWithinLimits(double beside, double over, double metres, double left, double up)
    {
        var to = BarrelToMark.Of(beside, over, metres);

        Assert.Equal(left, to.Left, 0.01);
        Assert.Equal(up, to.Up, 0.01);
    }
}
