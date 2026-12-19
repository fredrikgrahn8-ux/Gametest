namespace Gametest.Logic.Tests;

public class PaceTests
{
    [Theory]
    [InlineData(0, Pace.Still)]
    [InlineData(49, Pace.Still)]
    [InlineData(50, Pace.Creep)]
    [InlineData(250, Pace.Creep)]
    [InlineData(251, Pace.Walk)]
    [InlineData(650, Pace.Walk)]
    [InlineData(651, Pace.Run)]
    [InlineData(2000, Pace.Run)]
    [InlineData(2001, Pace.Still)]
    [InlineData(int.MaxValue, Pace.Still)]
    public void EachEdgeGivesItsPace(int cmPerSecond, Pace expected) =>
        Assert.Equal(expected, Paces.FromSpeed(cmPerSecond));

    [Fact]
    public void ANegativeSpeedIsRefused() =>
        Assert.Throws<ArgumentOutOfRangeException>(() => Paces.FromSpeed(-1));
}
