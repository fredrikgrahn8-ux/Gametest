namespace Gametest.Generators.Tests;

/// <summary>What the ear is told that one treads on is what the eye sees there.</summary>
public class LandFeetTests
{
    private static readonly HighlandField Chance = new(HighlandGround.TrialSeed);
    private static readonly LandGround World = LandGroundTests.World;
    private static readonly HighlandCover Cover = new(World, Chance, new LandHappened(new HighlandMarks(Chance, HighlandYard.Match), Chance), knollsRise: true);
    private static readonly LandFeet Feet = new(World, Cover, Chance);

    private static LandTread[] Round(double x, double z, double wet) =>
        [.. Enumerable.Range(0, 900).Select(i => Feet.At(x + (2.1 * ((i % 30) - 15)), z + (2.3 * ((i / 30) - 15)), wet))];

    private static double Share(LandTread[] all, LandTread of) => all.Count(t => t == of) / (double)all.Length;

    [Fact]
    public void TheValleyIsWalkedOnGrassAndTheRidgeOnStone()
    {
        var (valley, ridge) = (Round(-1200, 300, 0), Round(1200, 300, 0));
        Assert.True(Share(valley, LandTread.Grass) > 0.5, $"{Share(valley, LandTread.Grass)}");
        Assert.True(Share(ridge, LandTread.Grass) < 0.35, $"{Share(ridge, LandTread.Grass)}");
        Assert.True(Share(ridge, LandTread.Gravel) + Share(ridge, LandTread.Rock) > 0.45, $"{Share(ridge, LandTread.Gravel)} {Share(ridge, LandTread.Rock)}");
    }

    [Fact]
    public void TheHatchIsTroddenDownToEarth()
    {
        // The hatch is on the silo's east side.
        var before = Enumerable.Range(0, 40).Select(i => (X: LandWay.Silo.X + 2.4, Z: LandWay.Silo.Z - 1 + (0.05 * i))).Select(p => Feet.At(p.X, p.Z, 0)).ToArray();
        Assert.True(before.Count(t => t is LandTread.Earth or LandTread.Gravel) > 20, string.Join(' ', before));
    }

    [Fact]
    public void OnlyRainStandsOnTheGroundAndNotOnMuchOfIt()
    {
        var (dry, wet) = (Round(-1100, 0, 0), Round(-1100, 0, 1));
        Assert.DoesNotContain(LandTread.Water, dry);
        Assert.InRange(Share(wet, LandTread.Water), 0.005, 0.3);
        // What is not under water is as it was.
        Assert.All(dry.Zip(wet), p => Assert.True(p.Second == p.First || p.Second == LandTread.Water));
    }
}
