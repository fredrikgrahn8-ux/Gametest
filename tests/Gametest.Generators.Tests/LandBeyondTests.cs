namespace Gametest.Generators.Tests;

public class LandBeyondTests
{
    private static readonly LandBeyond Beyond = new(LandGroundTests.World, HighlandGround.TrialSeed);

    [Fact]
    public void ItBeginsWhereTheRulesGroundEndsAndAsHighAsThat()
    {
        var land = LandGroundTests.World;
        var end = land.Half - (land.Step / 2);
        var seen = 0;
        foreach (var positions in Beyond.Patches.Select(p => p.Mesh.Positions))
        {
            for (var i = 0; i < positions.Length; i += 3)
            {
                var (x, y, z) = (positions[i], positions[i + 1], positions[i + 2]);
                var out_ = Math.Max(Math.Abs(x - land.Middle), Math.Abs(z - land.Middle)) - end;
                Assert.True(out_ > -0.01, $"({x}, {z}) is on the rules' ground");
                if (out_ < 0.01)
                {
                    seen++;
                    Assert.Equal(land.Drawn(x, z).Height, y, 0.01);
                }
            }
        }

        Assert.True(seen >= 3456, $"{seen}");
    }

    [Fact]
    public void NoTriangleIsTurnedUpsideDown()
    {
        foreach (var mesh in Beyond.Patches.Select(p => p.Mesh))
        {
            for (var t = 0; t < mesh.Indices.Length; t += 3)
            {
                var (a, b, c) = (3 * mesh.Indices[t], 3 * mesh.Indices[t + 1], 3 * mesh.Indices[t + 2]);
                var p = mesh.Positions;
                var up = ((p[b + 2] - p[a + 2]) * (p[c] - p[a])) - ((p[b] - p[a]) * (p[c + 2] - p[a + 2]));
                Assert.True(up > 0, $"{t}: {up} at ({p[a]}, {p[a + 2]})");
            }
        }
    }

    [Fact]
    public void ThereIsNoHoleInIt()
    {
        // Seen from above it covers all from the rules' ground's outline to its own end, and nothing twice.
        var covered = Beyond.Patches.Sum(p => Enumerable.Range(0, p.Mesh.Indices.Length / 3).Sum(t =>
        {
            var (a, b, c) = (3 * p.Mesh.Indices[3 * t], 3 * p.Mesh.Indices[(3 * t) + 1], 3 * p.Mesh.Indices[(3 * t) + 2]);
            var at = p.Mesh.Positions;
            return 0.5 * (((at[b + 2] - (double)at[a + 2]) * (at[c] - (double)at[a])) - ((at[b] - (double)at[a]) * (at[c + 2] - (double)at[a + 2])));
        }));
        var land = LandGroundTests.World;
        var outline = Beyond.Outline(LandBeyond.Reach).ToArray();
        var all = 0.5 * Math.Abs(outline.Select((p, i) => (p.X * outline[(i + 1) % outline.Length].Z) - (outline[(i + 1) % outline.Length].X * p.Z)).Sum());
        Assert.Equal(1, covered / (all - Math.Pow(land.Step * (land.Points - 1), 2)), 0.0002);
    }

    [Fact]
    public void FromTheSiloTheSunIsSeenUntilItIsNearlyDownAndTheNorthIsHigh()
    {
        Assert.InRange(Highest(255), 0, 3.4);
        Assert.InRange(Highest(268), 0, 3.4);
        Assert.InRange(Enumerable.Range(-3, 7).Max(i => Highest(330 + (8 * i))), 7, 20);

        static double Highest(double degrees)
        {
            var (sin, cos) = Math.SinCos(degrees * Math.PI / 180);
            var eye = LandGroundTests.World.Drawn(LandWay.Silo.X, LandWay.Silo.Z).Height + 2;
            return Enumerable.Range(1, 800).Select(i => 10.0 * i).Max(far => Math.Atan((Beyond.Height(LandWay.Silo.X + (far * sin), LandWay.Silo.Z + (far * cos)) - eye) / far) * 180 / Math.PI);
        }
    }

    /// <summary>The mountains are slabs of the crust that have tipped, all to the same side: each is steep where it broke and goes down slowly on the giant's side.</summary>
    [Fact]
    public void TheMountainsAreSlabsThatAllLeanTheSameWay()
    {
        var (steep, slow) = (0, 0);
        foreach (var slab in LandBeyond.Slabs)
        {
            var wide = slab.High / 0.6;
            var way = Enumerable.Range(-30, 90).Select(i => 0.02 * i * wide).Select(on => Beyond.Height(slab.X + (on * LandBeyond.ToGiant.X), slab.Z + (on * LandBeyond.ToGiant.Z))).ToArray();
            var steps = way.Zip(way.Skip(1), (a, b) => (b - a) / (0.02 * wide)).ToArray();
            steep += steps.Max() > 1 ? 1 : 0;
            slow += steps.Max() > 1.6 * -steps.Min() ? 1 : 0;
        }

        Assert.True(steep >= 7 && slow >= 7, $"{steep} steep and {slow} lean, of {LandBeyond.Slabs.Length}");
    }

    [Fact]
    public void TheFjordGoesOnOutToTheSea()
    {
        for (var far = 1800.0; far < 7000; far += 100)
        {
            Assert.True(Beyond.Height(-1301 - (far * 0.6459), -1101 - (far * 0.7634)) < -1, $"{far}");
        }
    }

    /// <summary>What stands out there asks how high the ground is drawn: that is the triangles' own height, from the rules' edge to the mountains.</summary>
    [Fact]
    public void ThePlaceOfWhatStandsThereIsOnTheTriangles()
    {
        var seen = new SeenGround(Beyond.Patches.Select(p => p.Mesh));
        var land = LandGroundTests.World;
        var apart = 0.0;
        for (var i = 0; i < 6_000; i++)
        {
            var (far, way) = (2_003 + (4_500 * Math.Pow(HighlandStone.Chance(i, 21), 3)), Math.Tau * HighlandStone.Chance(i, 22));
            var (sin, cos) = Math.SinCos(way);
            var longest = Math.Max(Math.Abs(sin), Math.Abs(cos));
            var (x, z) = (land.Middle + (far * sin / longest), land.Middle + (far * cos / longest));
            var (height, riseX, riseZ) = Beyond.Drawn(x, z);
            Assert.Equal(seen.Height(x, z), height, 0.02);
            Assert.Equal(seen.Height(x + 0.01, z + 0.01), height + (0.01 * riseX) + (0.01 * riseZ), 0.05);
            apart = Math.Max(apart, Math.Abs(height - Beyond.Height(x, z)));
        }

        // And that is another height than the one that they were laid by.
        Assert.True(apart > 2, $"{apart}");
        Assert.Equal(land.Drawn(-1850, 330), Beyond.Drawn(-1850, 330));
    }

    /// <summary>The way that all of them lean is the way to the giant in the sky, and not the way from it; and the layers that are drawn in their cliffs lean as they do.</summary>
    [Fact]
    public void TheWayToTheGiantIsTheSkysAndTheShaders()
    {
        var (sin, cos) = Math.SinCos(HighlandShaderTests.GiantDegrees() * Math.PI / 180);
        Assert.Equal(sin, LandBeyond.ToGiant.X, 1e-9);
        Assert.Equal(cos, LandBeyond.ToGiant.Z, 1e-9);
        var (way, falls) = HighlandShaderTests.LayersOfTheMountains();
        Assert.Equal(sin, way.X, 1e-5);
        Assert.Equal(cos, way.Z, 1e-5);
        Assert.Equal(LandBeyond.Falls, falls, 1e-9);
    }

    [Fact]
    public void ItIsTheSameEachTime() =>
        Assert.Equal(Beyond.Patches[3].Mesh.Positions, new LandBeyond(LandGroundTests.World, HighlandGround.TrialSeed).Patches[3].Mesh.Positions);
}
