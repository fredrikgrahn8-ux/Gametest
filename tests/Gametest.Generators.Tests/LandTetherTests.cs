namespace Gametest.Generators.Tests;

public class LandTetherTests
{
    private static readonly LandGround World = LandGroundTests.World;
    private static readonly LandBeyond Beyond = new(World, HighlandGround.TrialSeed);
    private static readonly (LandWreck Line, LandWreck Strands) Built = LandTether.Build((x, z) => Beyond.Drawn(x, z).Height);

    private static IEnumerable<((double X, double Y, double Z) A, (double X, double Y, double Z) B, (double X, double Y, double Z) C)> Triangles(Mesh mesh)
    {
        var p = mesh.Positions;
        (double, double, double) At(int i) => (p[3 * i], p[(3 * i) + 1], p[(3 * i) + 2]);
        for (var t = 0; t < mesh.Indices.Length; t += 3)
        {
            yield return (At(mesh.Indices[t]), At(mesh.Indices[t + 1]), At(mesh.Indices[t + 2]));
        }
    }

    /// <summary>The rules know nothing of it: over the ground that one walks on it hangs high, and what comes lower is as thin as a finger.</summary>
    [Fact]
    public void ItHidesNobody()
    {
        var strands = 0;
        foreach (var (a, b, c) in Triangles(Built.Line.Mesh).Concat(Triangles(Built.Strands.Mesh)))
        {
            var low = new[] { a, b, c }.MinBy(p => p.Y);
            if (Math.Max(Math.Abs(low.X), Math.Abs(low.Z)) > 1_999 || low.Y - Math.Max(World.Drawn(low.X, low.Z).Height, 0) >= LandTether.FreeMetres)
            {
                continue;
            }

            // Its breadth as it is seen from the side, whichever side that is: at the same height no two of its points are farther from each other.
            strands++;
            foreach (var (p, q) in new[] { (a, b), (b, c), (c, a) })
            {
                var share = Math.Abs(p.Y - q.Y) / Math.Sqrt(Math.Pow(p.X - q.X, 2) + Math.Pow(p.Y - q.Y, 2) + Math.Pow(p.Z - q.Z, 2));
                Assert.True(share > 0.95 || Math.Sqrt(Math.Pow(p.X - q.X, 2) + Math.Pow(p.Z - q.Z, 2)) < 1.5 * LandTether.StrandMetres, $"{p} {q}");
            }
        }

        Assert.InRange(strands, 40, 2_000);
    }

    /// <summary>The line hangs still, and a strand is held where it hangs and where it lies on the ground.</summary>
    [Fact]
    public void OnlyTheStrandsAreMovedByTheWind()
    {
        Assert.True(Built.Strands.Sways);
        Assert.False(Built.Line.Sways);
        Assert.DoesNotContain(Built.Line.Colours.Where((_, i) => i % 4 == 3), m => m > 0);
        var (p, moved) = (Built.Strands.Mesh.Positions, Built.Strands.Colours.Where((_, i) => i % 4 == 3).ToArray());
        Assert.InRange(moved.Max(), 150, 255);
        for (var i = 0; i < moved.Length; i++)
        {
            var over = p[(3 * i) + 1] - Beyond.Drawn(p[3 * i], p[(3 * i) + 2]).Height;
            Assert.True(over > 1 || moved[i] < 12, $"{over} m over the ground it moves {moved[i]}");
        }
    }

    /// <summary>Far off a strand is thinner than a pixel and its shader draws it one pixel broad, and fainter: for that its points have to look away from its middle, and not each side its own way.</summary>
    [Fact]
    public void AStrandCanBeDrawnBroader()
    {
        var (p, n) = (Built.Strands.Mesh.Positions, Built.Strands.Mesh.Normals);
        // Each side has four points, and the two that are at the same end of it are as far apart as it is broad.
        for (var i = 0; i < p.Length; i += 12)
        {
            var other = new[] { i + 3, i + 9 }.MaxBy(j => Apart(n, i, j));
            var (broad, broader) = (Apart(p, i, other), Math.Sqrt(Enumerable.Range(0, 3).Sum(k => Math.Pow(p[i + k] + n[i + k] - p[other + k] - n[other + k], 2))));
            Assert.InRange(broader - broad, 1.35, 1.45);
        }
    }

    private static double Apart(float[] p, int i, int j) => Math.Sqrt(Enumerable.Range(0, 3).Sum(k => Math.Pow(p[i + k] - p[j + k], 2)));

    [Fact]
    public void ItGoesOverTheWayBetweenTheOutpostAndTheSilo()
    {
        var crossed = Enumerable.Range(0, 750).Select(i => -1850.0 + i).MinBy(x => LandTether.Off(x, LandWay.At(x)).Aside);
        Assert.InRange(crossed, -1750, -1400);
        Assert.True(LandTether.Off(-1850, 330).Aside > 90);
        Assert.True(LandTether.Off(LandWay.Silo.X, LandWay.Silo.Z).Aside > 300);
    }

    [Fact]
    public void TheBeltLiesUnderItAndNowhereElse()
    {
        var chance = new HighlandField(HighlandGround.TrialSeed);
        var under = Enumerable.Range(1, 199).Select(i => LandTether.Under(i / 200.0)).ToArray();
        Assert.True(under.Average(p => LandTether.Belt(chance, p.X, p.Z)) > 0.75);
        Assert.All(under, p => Assert.Equal(0, LandTether.Belt(chance, p.X + 60, p.Z), 1e-9));
        // And it is there in what is drawn: the beds that the ground's shader and the fungi are told of are wetter under it than fifty metres to its side.
        var scars = new LandScars(World, chance);
        var onThePlain = under.Where(p => Math.Max(Math.Abs(p.X), Math.Abs(p.Z)) < 1_950).ToArray();
        double Beds(double aside) => onThePlain.Average(p => scars.At(p.X + aside, p.Z).Bed);
        Assert.True(Beds(0) > 0.25 + (1.5 * Math.Max(Beds(60), Beds(-60))), $"{Beds(0)} under it, {Beds(60)} and {Beds(-60)} beside it");
        // It does not end at once: beside it there is ground where a little of it grows.
        Assert.InRange(under.Average(p => LandTether.Belt(chance, p.X + 16, p.Z)), 0.15, 0.7);
    }
}
