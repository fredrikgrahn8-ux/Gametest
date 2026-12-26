using Gametest.Logic.Work;

namespace Gametest.Logic.Tests;

// A solid: a box on the ground that stops steps, and sight and shots by its height.
public class SolidTests
{
    private static readonly Obstacle Box = new(-150, -150, 150, 150);

    [Theory]
    [InlineData(-300, 0, 300, 0)]
    [InlineData(300, 0, -300, 0)]
    [InlineData(0, -300, 0, 300)]
    [InlineData(-300, -290, 300, 290)]
    [InlineData(-200, 0, 0, 0)]
    [InlineData(0, 0, 200, 0)]
    [InlineData(-10, 0, 10, 0)]
    [InlineData(-200, 90, -90, 200)]
    public void ALineThroughTheBoxCrossesIt(int fromX, int fromZ, int toX, int toZ) =>
        Assert.NotNull(Box.Crossed(fromX, fromZ, toX, toZ));

    [Theory]
    [InlineData(-300, 200, 300, 200)]
    [InlineData(-300, 150, 300, 150)]
    [InlineData(150, -300, 150, 300)]
    [InlineData(-300, 0, -150, 0)]
    [InlineData(-300, 0, -200, 0)]
    [InlineData(200, 0, 300, 0)]
    [InlineData(-200, 110, -110, 200)]
    [InlineData(-200, 100, -100, 200)]
    [InlineData(200, 200, 200, 200)]
    public void ALineBesideTheBoxOrAlongItsEdgeDoesNot(int fromX, int fromZ, int toX, int toZ) =>
        Assert.Null(Box.Crossed(fromX, fromZ, toX, toZ));

    [Fact]
    public void TheSharesAreWhereItGoesInAndOut()
    {
        var (enter, leave) = Box.Crossed(-300, 0, 300, 0)!.Value;
        Assert.Equal(0.25, enter, 9);
        Assert.Equal(0.75, leave, 9);
    }

    [Fact]
    public void AGrownBoxReachesFurther()
    {
        Assert.Null(Box.Crossed(-300, 170, 300, 170, 20));
        Assert.NotNull(Box.Crossed(-300, 169, 300, 169, 20));
    }

    [Fact]
    public void AStepInsideAnObstacleIsTakenSoThatNobodyIsStuckThere()
    {
        var (x, z) = (Silo.XCm, Silo.ZCm);
        Assert.Equal(StepVerdict.Taken, Step(x, z, x + 30, z));
        Assert.Equal(StepVerdict.Taken, Step(x + 30, z, x + 200, z));
        Assert.Equal(StepVerdict.Blocked, Step(x + 200, z, x + 140, z));
    }

    [Fact]
    public void AnotherObstacleStillStopsTheOneInside()
    {
        var (x, z) = (Silo.XCm, Silo.ZCm);
        Obstacle[] both = [Silo.Solid, new(x + 170, z - 50, x + 260, z + 50)];
        Assert.Equal(StepVerdict.Blocked, StepCheck.Check(Ground.SmallWorld, x + 100, z, x + 200, z, 15, 15, StepCheck.TopSpeedCmPerSecond, both));
    }

    private static StepVerdict Step(int fromX, int fromZ, int toX, int toZ) =>
        StepCheck.Check(Ground.SmallWorld, fromX, fromZ, toX, toZ, 15, 15, StepCheck.TopSpeedCmPerSecond, [Silo.Solid]);

    [Theory]
    [InlineData(-400, 0, 400, 0, false)]
    [InlineData(-400, 160, 400, 160, true)]
    [InlineData(-400, 0, 0, 0, true)]
    [InlineData(0, 0, 400, 0, true)]
    [InlineData(-30_000, 0, 160, 0, false)]
    public void ASolidHigherThanTheEyeHidesWhatIsBehindIt(int fromX, int fromZ, int toX, int toZ, bool passes) =>
        Assert.Equal(passes, Sightline.Passes(null, fromX, fromZ, toX, toZ, Box, 600));

    // The eye is 200 cm up and the target 150: at the box's two sides the line is at 184 and 166 cm.
    [Theory]
    [InlineData(165, true)]
    [InlineData(167, false)]
    [InlineData(600, false)]
    public void ASolidLowerThanTheLineAllTheWayAcrossDoesNot(int heightCm, bool passes)
    {
        Assert.Equal(passes, Sightline.Passes(null, -400, 0, 400, 0, Box, heightCm));
    }

    // From the crest of the ridge, 200 m up, the line to the valley's floor 2.4 km further on is far over a box on the plain half way.
    [Fact]
    public void FromAHeightOneLooksOverIt()
    {
        var half = new Obstacle(-150, -150, 150, 150);
        Assert.True(Sightline.Passes(Ground.SmallWorld, 120_000, 0, -120_000, 0, half, 600));
        Assert.False(Sightline.Passes(null, 120_000, 0, -120_000, 0, half, 600));
    }

    [Fact]
    public void TheSilosSolidIsTheDrawnBoxAndAHandReachesPastABodyBesideIt()
    {
        Assert.Equal((Silo.WidthCm, Silo.DepthCm), (Silo.Solid.MaxXCm - Silo.Solid.MinXCm, Silo.Solid.MaxZCm - Silo.Solid.MinZCm));
        Assert.Equal((2 * Silo.XCm, 2 * Silo.ZCm), (Silo.Solid.MinXCm + Silo.Solid.MaxXCm, Silo.Solid.MinZCm + Silo.Solid.MaxZCm));

        // A body 30 cm wide to each side, at the sides and at the corners.
        Assert.True(Silo.InReach(Silo.Solid.MaxXCm + 30, Silo.ZCm));
        Assert.True(Silo.InReach(Silo.Solid.MinXCm - 30, Silo.Solid.MinZCm - 30));
    }
}
