using Gametest.Logic;
using Gametest.Logic.Work;

namespace Gametest.Generators.Tests;

/// <summary>The rules' ground as the match draws it: its heights are the rules', and only what is seen on it is ours.</summary>
public class LandGroundTests
{
    /// <summary>The rules' own small world, as <c>GroundView</c> hands it to the engine at 2.3 m.</summary>
    internal static readonly LandGround World = new([.. GroundSamples.HeightsCm(Ground.SmallWorld, 230).Select(h => h / 100f)], 2.3, -2001, new HighlandField(HighlandGround.TrialSeed));

    [Fact]
    public void AtEachPointOfTheGridTheHeightIsTheRulesToTheCentimetre()
    {
        for (var i = 3; i < World.Points; i += 97)
        {
            for (var k = 5; k < World.Points; k += 89)
            {
                var (xCm, zCm) = (-200_000 + (230 * i), -200_000 + (230 * k));
                var drawn = World.Drawn((xCm / 100.0) - 1, (zCm / 100.0) - 1).Height;
                Assert.Equal(Ground.SmallWorld.HeightCm(xCm, zCm) / 100.0, drawn, 0.0011);
            }
        }
    }

    [Fact]
    public void BetweenThePointsItIsAsNearTheRulesAsAStraightLineCanBe()
    {
        var worst = 0.0;
        for (var i = 0; i < 4000; i++)
        {
            var (xCm, zCm) = ((int)(390_000 * HighlandStone.Chance(i, 1)) - 195_000, (int)(390_000 * HighlandStone.Chance(i, 2)) - 195_000);
            worst = Math.Max(worst, Math.Abs(World.Drawn((xCm / 100.0) - 1, (zCm / 100.0) - 1).Height - (Ground.SmallWorld.HeightCm(xCm, zCm) / 100.0)));
        }

        Assert.InRange(worst, 0, 0.35);
    }

    [Fact]
    public void HardlyAnyOfItIsSoSteepThatAHighLightLeavesItInItsOwnShade()
    {
        var steepest = Math.Tan(LandGround.SteepDegrees * Math.PI / 180);
        var places = Enumerable.Range(0, 20_000).Select(i => World.Drawn((3900 * HighlandStone.Chance(i, 1)) - 1950, (3900 * HighlandStone.Chance(i, 2)) - 1950)).ToArray();
        Assert.InRange(places.Count(p => Math.Sqrt((p.RiseX * p.RiseX) + (p.RiseZ * p.RiseZ)) > steepest) / (double)places.Length, 0, 0.01);
    }

    [Fact]
    public void TheSlopeIsThatOfTheHeights()
    {
        foreach (var (x, z) in new[] { (-1100.3, 2.2), (640.7, -512.4), (1207.1, 33.9) })
        {
            var (height, riseX, riseZ) = World.Drawn(x, z);
            Assert.Equal(height + (0.02 * riseX), World.Drawn(x + 0.02, z).Height, 0.001);
            Assert.Equal(height + (0.02 * riseZ), World.Drawn(x, z + 0.02).Height, 0.001);
        }
    }

    [Fact]
    public void TheValleyIsGreenerThanThePlainAndTheRidgeIsBare()
    {
        var (valley, plain, ridge) = (Mean(-1200, 300), Mean(-150, 300), Mean(1200, 300));
        Assert.True(valley.Hollow > plain.Hollow + 0.08, $"{valley} {plain}");
        Assert.True(ridge.Hollow < plain.Hollow - 0.15, $"{ridge} {plain}");
        Assert.True(ridge.Scree > 0.3 && plain.Scree < 0.2, $"{ridge} {plain}");
        Assert.InRange(ridge.Red, 0.12, 0.5);

        static (double Hollow, double Red, double Scree) Mean(double x, double z)
        {
            var all = Enumerable.Range(0, 900).Select(i => World.Lie(x + (4.1 * ((i % 30) - 15)), z + (4.3 * ((i / 30) - 15)))).ToArray();
            return (all.Average(l => l.Hollow), all.Average(l => l.Red), all.Average(l => l.Scree));
        }
    }

    [Fact]
    public void NothingIsOutsideWhatTheShaderCanBeTold()
    {
        for (var i = 0; i < 3000; i++)
        {
            var (hollow, steep, red, scree) = World.Lie((4200 * HighlandStone.Chance(i, 3)) - 2100, (4200 * HighlandStone.Chance(i, 4)) - 2100);
            Assert.InRange(hollow, -1, 1);
            Assert.InRange(steep, 0, 1);
            Assert.InRange(red, 0, 0.6);
            Assert.InRange(scree, 0, 1);
        }
    }

    [Fact]
    public void ItsHillsStandInALowSunsWay()
    {
        var hills = World.Hills();
        Assert.Equal(World.Points / 2, hills.Points);
        // An evening's sun low in the west: the ridge's far side is in the shade, and its near side in the sun.
        var lit = hills.Towards(-0.998, 0.05, 0);
        double Mean(double x) => Enumerable.Range(-60, 120).Average(k => lit[((int)((k * 9.0 - World.West) / (2 * World.Step)) * hills.Points) + (int)((x - World.West) / (2 * World.Step))] / 255.0);
        Assert.True(Mean(1500) < 0.25, $"{Mean(1500)}");
        Assert.True(Mean(800) > 0.6, $"{Mean(800)}");
        Assert.All(hills.Towards(0, 1, 0), l => Assert.Equal(255, l));
    }

    [Fact]
    public void TheSiloStandsWhereTheRulesPutIt()
    {
        var height = World.Drawn((Silo.XCm / 100.0) - 1, (Silo.ZCm / 100.0) - 1).Height;
        Assert.Equal(Ground.SmallWorld.HeightCm(Silo.XCm, Silo.ZCm) / 100.0, height, 0.1);
    }

    [Fact]
    public void ItIsWorkedOutWithHardlyAnyGarbage()
    {
        // The client collects while the finalizer works, and the more often the nearer it is to the engine's fault (godotengine/godot#125385).
        // This thread takes its share of the rows, and only what it allocates itself is counted: other tests run meanwhile.
        var (heights, chance) = (new float[300 * 300], new HighlandField(1));
        var before = GC.GetAllocatedBytesForCurrentThread();
        var ground = new LandGround(heights, 2.3, 0, chance);
        var garbage = GC.GetAllocatedBytesForCurrentThread() - before - ground.Traits.Length;
        Assert.True(garbage < 50_000, $"{garbage} bytes");
    }

    [Fact]
    public void AGroundThatIsNoSquareIsRefused() => Assert.Throws<ArgumentException>(() => new LandGround(new float[1000], 2.3, 0, new HighlandField(1)));
}
