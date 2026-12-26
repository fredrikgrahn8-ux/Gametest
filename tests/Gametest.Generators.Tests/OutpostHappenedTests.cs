namespace Gametest.Generators.Tests;

/// <summary>What is worn, dark and lush on the ground round the outpost.</summary>
public class OutpostHappenedTests
{
    private static readonly OutpostHappened Happened = new(new HighlandField(HighlandGround.TrialSeed));

    [Fact]
    public void TheYardIsWornAndTheLandOutsideIsNot()
    {
        Assert.InRange(Happened.At(-12, -20).Bare, 0.8, 1);
        Assert.InRange(Happened.At(5, 0).Bare, 0.12, 0.7);
        Assert.InRange(Happened.At(-10, 45).Bare, 0, 0.02);
    }

    [Fact]
    public void ItIsDarkUnderTheHousesAndTheWayHasTwoTracks()
    {
        Assert.InRange(Happened.At(-22, -20).Dark, 0.7, 0.8);
        Assert.InRange(Happened.At(5, 0).Dark, 0, 0.01);
        // Half way between two of the way's points, beside its middle line and on it.
        var (a, b) = (OutpostPlan.Way[1], OutpostPlan.Way[2]);
        var (x, z) = ((a.XCm + b.XCm) / 200.0, (a.ZCm + b.ZCm) / 200.0);
        var length = Math.Sqrt(Math.Pow(b.XCm - a.XCm, 2) + Math.Pow(b.ZCm - a.ZCm, 2));
        var (asideX, asideZ) = (-(b.ZCm - a.ZCm) / length, (b.XCm - a.XCm) / length);
        Assert.Equal(1, OutpostHappened.Ruts(x + (1.05 * asideX), z + (1.05 * asideZ)), 0.001);
        Assert.Equal(0, OutpostHappened.Ruts(x, z), 0.001);
    }

    [Fact]
    public void AmongOtherThingsItIsWhereTheTownIsAndNowhereElse()
    {
        var both = Happened.Among(new Everywhere(new HighlandMark(0.1, 0.2, 0.3, 0.4)), (-1_851, 329));
        Assert.Equal(Happened.At(-12, -20).Bare, both.At(-1_863, 309).Bare, 1e-9);
        Assert.Equal(0.2, both.At(-1_863, 309).Burnt, 1e-9);
        Assert.Equal(new HighlandMark(0.1, 0.2, 0.3, 0.4), both.At(-1_100, 0));
    }

    private sealed class Everywhere(HighlandMark mark) : IHighlandHappened
    {
        public HighlandMark At(double x, double z) => mark;
    }
}
