namespace Gametest.Logic.Tests;

public class SightlineTests
{
    private const int Edge = CoarseMap.HalfSizeCm;

    // Sampled along z = 0 in the small world: the crest of the ridge is at x = 120 000 cm, 20 000 cm high; 15 000 cm
    // either side of it, at x = 105 000 and x = 135 000, the coarse ground is 18 625 cm.
    private const int CrestXCm = 120_000;
    private const int SideCm = 15_000;

    private static Ground Flat(Func<int, int, int> heightAtGridCm) =>
        new(CoarseMap.FromGrid(heightAtGridCm), 1, 0);

    // A level ground except for one ridge line of grid points at i = 1, which is the middle sample of a 1 600 cm line
    // starting at the west edge: the eye is at 200 and the target at 150 over level ground, so the line is at 175 there.
    private static Ground WithBumpAtMiddleSample(int bumpCm) => Flat((i, _) => i == 1 ? bumpCm : 0);

    [Fact]
    public void TheStepIsFourMetres() => Assert.Equal(400, Sightline.StepCm);

    [Fact]
    public void LevelGroundIsClear() =>
        Assert.True(Sightline.Clear(Flat((_, _) => 500), 0, 0, 30_000, 12_000));

    [Fact]
    public void ALineAcrossTheCrestIsBlockedBothWays()
    {
        var ground = Ground.SmallWorld;
        Assert.False(Sightline.Clear(ground, CrestXCm - SideCm, 0, CrestXCm + SideCm, 0));
        Assert.False(Sightline.Clear(ground, CrestXCm + SideCm, 0, CrestXCm - SideCm, 0));
    }

    [Fact]
    public void TheNearSideOfTheRidgeSeesTheCrestWhenNothingIsInBetween()
    {
        var ground = Ground.SmallWorld;
        Assert.True(Sightline.Clear(ground, 0, 0, 2_000, 0));
    }

    [Fact]
    public void LevelGroundOverALongLineIsClear()
    {
        Assert.True(Sightline.Clear(Flat((_, _) => 0), -Edge, 0, -Edge + 5_000, 0));
    }

    [Fact]
    public void GroundExactlyAtTheLineDoesNotBlock()
    {
        Assert.True(Sightline.Clear(WithBumpAtMiddleSample(175), -Edge, 0, -Edge + 1_600, 0));
        Assert.True(Sightline.Clear(WithBumpAtMiddleSample(175), -Edge + 1_600, 0, -Edge, 0));
    }

    [Fact]
    public void GroundOneCentimetreAboveTheLineBlocks()
    {
        Assert.False(Sightline.Clear(WithBumpAtMiddleSample(176), -Edge, 0, -Edge + 1_600, 0));
        Assert.False(Sightline.Clear(WithBumpAtMiddleSample(176), -Edge + 1_600, 0, -Edge, 0));
    }

    [Fact]
    public void TheLineIsTheEyeAboveTheSensorGroundAndTheTargetAboveTheMoverGround()
    {
        // Sensor ground 1 000, mover ground 3 000 (two grid points apart); eye 1 200, target 3 150, middle 2 175.
        var ground = Flat((i, _) => i switch { 0 => 1_000, 2 => 3_000, _ => 2_175 });
        Assert.True(Sightline.Clear(ground, -Edge, 0, -Edge + 1_600, 0));
        var higher = Flat((i, _) => i switch { 0 => 1_000, 2 => 3_000, _ => 2_176 });
        Assert.False(Sightline.Clear(higher, -Edge, 0, -Edge + 1_600, 0));
    }

    [Fact]
    public void AnEightHundredCentimetreLineIsJudgedAtItsMiddleSampleOnly()
    {
        // 800 cm apart gives one sample, at 400 cm: here exactly on grid point 1, the ground between two level
        // neighbours. The ends stand at half its height, so at 350 the line is at 350 and at 352 it is at 351.
        var atTheLine = Flat((i, _) => i == 1 ? 350 : 0);
        Assert.True(Sightline.Clear(atTheLine, -Edge + 400, 0, -Edge + 1_200, 0));
        Assert.True(Sightline.Clear(atTheLine, -Edge + 1_200, 0, -Edge + 400, 0));

        var above = Flat((i, _) => i == 1 ? 352 : 0);
        Assert.False(Sightline.Clear(above, -Edge + 400, 0, -Edge + 1_200, 0));
        Assert.False(Sightline.Clear(above, -Edge + 1_200, 0, -Edge + 400, 0));
    }

    [Theory]
    [InlineData(0)]
    [InlineData(1)]
    [InlineData(399)]
    [InlineData(400)]
    public void AMoverWithinOneStepIsAlwaysInSight(int distanceCm)
    {
        var wall = Flat((_, _) => 1_000_000);
        Assert.True(Sightline.Clear(wall, 0, 0, distanceCm, 0));
        Assert.True(Sightline.Clear(wall, 0, 0, 0, distanceCm));
    }

    [Fact]
    public void ADiagonalLineAcrossTheCrestIsBlocked() =>
        Assert.False(Sightline.Clear(Ground.SmallWorld, CrestXCm - SideCm, -SideCm, CrestXCm + SideCm, SideCm));

    [Fact]
    public void ALineAlongZIsBlockedLikeOneAlongX()
    {
        var ground = Flat((_, j) => j == 1 ? 176 : 0);
        Assert.False(Sightline.Clear(ground, 0, -Edge, 0, -Edge + 1_600));
    }

    [Theory]
    [InlineData(-200_001, 0, 0, 0)]
    [InlineData(200_001, 0, 0, 0)]
    [InlineData(0, -200_001, 0, 0)]
    [InlineData(0, 200_001, 0, 0)]
    [InlineData(0, 0, -200_001, 0)]
    [InlineData(0, 0, 200_001, 0)]
    [InlineData(0, 0, 0, -200_001)]
    [InlineData(0, 0, 0, 200_001)]
    public void APointOutsideTheWorldIsRefused(int fromX, int fromZ, int toX, int toZ) =>
        Assert.Throws<ArgumentOutOfRangeException>(() => Sightline.Clear(Ground.SmallWorld, fromX, fromZ, toX, toZ));

    [Fact]
    public void ANullGroundIsRefused() =>
        Assert.Throws<ArgumentNullException>(() => Sightline.Clear(null!, 0, 0, 1, 1));
}
