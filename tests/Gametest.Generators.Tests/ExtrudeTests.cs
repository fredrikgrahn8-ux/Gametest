using System.Numerics;
using Gametest.Generators;

namespace Gametest.Generators.Tests;

public class ExtrudeTests
{
    private static readonly (float X, float Y)[] UnitSquare = [(0, 0), (1, 0), (1, 1), (0, 1)];

    [Fact]
    public void AUnitCubeIsClosedWithAVolumeOfOne()
    {
        var cube = Extrude.Prism(UnitSquare, 0.5f);

        Assert.True(ShapeChecks.IsClosed(cube));
        Assert.Equal(1.0, ShapeChecks.SignedVolume(cube), 1e-5);
    }

    [Fact]
    public void AClockwiseOutlineStillGivesAPositiveVolume()
    {
        var clockwise = UnitSquare.Reverse().ToArray();

        var cube = Extrude.Prism(clockwise, 0.5f);

        Assert.True(ShapeChecks.IsClosed(cube));
        Assert.Equal(1.0, ShapeChecks.SignedVolume(cube), 1e-5);
    }

    [Fact]
    public void APrismSpansTheHalfWidthOnBothSidesOfTheXyPlane()
    {
        var prism = Extrude.Prism([(0, 0), (2, 0), (2, 1), (0, 1)], 0.25f);

        var z = Enumerable.Range(0, prism.Positions.Length / 3).Select(i => prism.Positions[i * 3 + 2]).ToArray();
        Assert.Equal(-0.25f, z.Min());
        Assert.Equal(0.25f, z.Max());
        Assert.Equal((0f, 2f), ShapeChecks.ExtentX(prism));
        Assert.Equal(1.0, ShapeChecks.SignedVolume(prism), 1e-5);
    }

    [Fact]
    public void APrismsNormalsAreFlatAndOutward()
    {
        var prism = Extrude.Prism([(0, 0), (3, 0), (4, 2), (1, 2)], 0.5f);

        MeshAssert.NormalsAreUnitAndOutward(prism);
        foreach (var n in MeshAssert.Normals(prism))
        {
            // Flat: every normal is along z, or lies in the xy plane.
            Assert.True(Math.Abs(Math.Abs(n.Z) - 1f) < 1e-6f || Math.Abs(n.Z) < 1e-6f, $"normal {n} is neither a cap's nor a side's");
        }
    }

    [Fact]
    public void ACollinearPointInTheOutlineIsAllowed()
    {
        var prism = Extrude.Prism([(0, 0), (0.5f, 0), (1, 0), (1, 1), (0, 1)], 0.5f);

        Assert.True(ShapeChecks.IsClosed(prism));
        Assert.Equal(1.0, ShapeChecks.SignedVolume(prism), 1e-5);
    }

    [Fact]
    public void AConcaveOutlineIsRefused()
    {
        Assert.Throws<ArgumentException>(() => Extrude.Prism([(0, 0), (2, 0), (1, 0.5f), (2, 2), (0, 2)], 0.5f));
    }

    [Fact]
    public void TooFewPointsOrNoWidthIsRefused()
    {
        Assert.Throws<ArgumentException>(() => Extrude.Prism([(0, 0), (1, 0)], 0.5f));
        Assert.Throws<ArgumentException>(() => Extrude.Prism([(0, 0), (1, 0), (2, 0)], 0.5f));
        Assert.Throws<ArgumentOutOfRangeException>(() => Extrude.Prism(UnitSquare, 0f));
        Assert.Throws<ArgumentNullException>(() => Extrude.Prism(null!, 0.5f));
    }

    // A slanted outline with a sharp and a blunt corner, clockwise and with a point where it goes straight on.
    private static readonly (float X, float Y)[] Slanted = [(1, 2), (4, 2), (3, 0), (1.5f, 0), (0, 0)];

    public static TheoryData<string> Outlines() => ["square", "slanted", "triangle"];

    private static (float X, float Y)[] Outline(string name) => name switch
    {
        "square" => UnitSquare,
        "slanted" => Slanted,
        "hexagon" => [.. Enumerable.Range(0, 6).Select(i => (MathF.Cos(i * MathF.PI / 3), MathF.Sin(i * MathF.PI / 3)))],
        _ => [(0, 0), (2, 0), (0, 1)],
    };

    [Theory]
    [MemberData(nameof(Outlines))]
    public void RimmedPrismKeepsThePrismsBounds(string name)
    {
        var plain = MeshAssert.Positions(Extrude.Prism(Outline(name), 0.5f)).ToArray();
        var rimmed = MeshAssert.Positions(Extrude.RimmedPrism(Outline(name), 0.5f, 0.1f)).ToArray();

        // The very same floats: the rim adds points, and moves none.
        Assert.Equal(plain.Aggregate(Vector3.Min), rimmed.Aggregate(Vector3.Min));
        Assert.Equal(plain.Aggregate(Vector3.Max), rimmed.Aggregate(Vector3.Max));
        Assert.Subset(rimmed.ToHashSet(), plain.ToHashSet());
    }

    [Theory]
    [MemberData(nameof(Outlines))]
    public void RimmedPrismHasNoPointOutsideThePrismsPlanes(string name)
    {
        var planes = Planes(Extrude.Prism(Outline(name), 0.5f));
        var rimmed = Extrude.RimmedPrism(Outline(name), 0.5f, 0.1f);

        foreach (var p in MeshAssert.Positions(rimmed))
        {
            var above = planes.Max(f => Vector3.Dot(f.Normal, p) - f.Distance);
            Assert.True(Math.Abs(above) < 1e-6f, $"{p} is {above} from the prism's surface");
        }
    }

    [Theory]
    [MemberData(nameof(Outlines))]
    public void RimmedPrismHasNoHole(string name)
    {
        var plain = Extrude.Prism(Outline(name), 0.5f);
        var rimmed = Extrude.RimmedPrism(Outline(name), 0.5f, 0.1f);

        Assert.True(ShapeChecks.IsClosed(rimmed));
        Assert.Equal(0, MeshAssert.ZeroAreaTriangles(rimmed));
        MeshAssert.NormalsAreUnitAndOutward(rimmed);
        Assert.Equal(ShapeChecks.SignedVolume(plain), ShapeChecks.SignedVolume(rimmed), 1e-5);
        // A band folded over itself would cover some of the surface twice.
        Assert.Equal(Area(plain), Area(rimmed), 1e-4f);
    }

    [Theory]
    [MemberData(nameof(Outlines))]
    public void RimmedPrismBendsOnlyItsOuterNormals(string name)
    {
        var plain = Extrude.Prism(Outline(name), 0.5f);
        var corners = MeshAssert.Positions(plain).Distinct().ToArray();
        var planes = Planes(plain);
        var rimmed = Extrude.RimmedPrism(Outline(name), 0.5f, 0.1f);

        // How many vertices lie on one, two and three of the prism's faces.
        var on = new int[4];
        foreach (var (p, n) in MeshAssert.Positions(rimmed).Zip(MeshAssert.Normals(rimmed)))
        {
            var faces = planes.Where(f => Math.Abs(Vector3.Dot(f.Normal, p) - f.Distance) < 1e-6f).ToArray();
            on[faces.Length]++;
            var toCorner = corners.Min(c => Vector3.Distance(c, p));
            Assert.Equal(faces.Length switch { 3 => 0f, 2 => 0.1f, _ => Math.Max(toCorner, 0.1f) }, toCorner, 1e-6f);
            var expected = Vector3.Normalize(faces.Aggregate(Vector3.Zero, (sum, f) => sum + f.Normal));
            Assert.True(Vector3.Distance(expected, n) < 1e-6f, $"the normal at {p} is {n}, not {expected}");
        }

        // Every corner of every face (a cap has one for each side, a side four) has itself, its inner point and the
        // two points a rim's width along the edges from it.
        var sides = planes.Length - 2;
        var faceCorners = 2 * sides + 4 * sides;
        Assert.Equal([0, faceCorners, 2 * faceCorners, faceCorners], on);
    }

    [Theory]
    [MemberData(nameof(Outlines))]
    public void AlongAnEdgeTheNormalIsConstantBetweenTheCorners(string name)
    {
        const float rim = 0.1f;
        var plain = Extrude.Prism(Outline(name), 0.5f);
        var corners = MeshAssert.Positions(plain).Distinct().ToArray();
        var planes = Planes(plain);

        var checkedPoints = 0;
        foreach (var (p, n) in Samples(Extrude.RimmedPrism(Outline(name), 0.5f, rim)))
        {
            var faces = planes.Where(f => Math.Abs(Vector3.Dot(f.Normal, p) - f.Distance) < 1e-6f).ToArray();
            if (faces.Length != 2 || corners.Any(c => Vector3.Distance(c, p) < rim - 1e-5f))
            {
                continue;
            }

            checkedPoints++;
            var expected = Vector3.Normalize(faces[0].Normal + faces[1].Normal);
            Assert.True(Vector3.Distance(expected, n) < 1e-5f, $"the normal at {p} is {n}, not {expected}");
        }

        Assert.True(checkedPoints > 0, "no point on an edge was checked");
    }

    [Fact]
    public void TheBandFadesTheSameWayAllAlongAnEdge()
    {
        // On a cube, in from the front's right edge, clear of its two corners.
        const float rim = 0.1f;
        var bent = Vector3.Normalize(new Vector3(1, 0, 1));
        var checkedPoints = 0;
        foreach (var (p, n) in Samples(Extrude.RimmedPrism(UnitSquare, 0.5f, rim)))
        {
            var inwards = 1 - p.X;
            if (p.Z < 0.5f - 1e-6f || inwards > rim || inwards < 1e-6f || Math.Abs(p.Y - 0.5f) > 0.5f - rim)
            {
                continue;
            }

            checkedPoints++;
            var expected = Vector3.Lerp(bent, Vector3.UnitZ, inwards / rim);
            Assert.True(Vector3.Distance(expected, n) < 1e-5f, $"the normal at {p} is {n}, not {expected}");
        }

        Assert.True(checkedPoints > 0, "no point in the band was checked");
    }

    [Fact]
    public void TheBandIsAsWideAsTheRim()
    {
        var rimmed = Extrude.RimmedPrism(UnitSquare, 0.5f, 0.1f);

        var cap = MeshAssert.Positions(rimmed).Zip(MeshAssert.Normals(rimmed))
            .Where(v => v.Second.Z > 0.999f)
            .Select(v => v.First)
            .ToArray();
        Assert.Equal(4, cap.Length);
        Assert.All(cap, p => Assert.Equal(0.4f, Math.Abs(p.X - 0.5f), 1e-6f));
        Assert.All(cap, p => Assert.Equal(0.4f, Math.Abs(p.Y - 0.5f), 1e-6f));
    }

    [Theory]
    [InlineData("square", 1f, 0.5f)] // two bands meet in the middle of a side's length
    [InlineData("hexagon", 1f, 0.5f)] // the same with room to spare on the cap, whose inner sides are still 0.42
    [InlineData("square", 0.1f, 0.1f)] // and of its depth
    [InlineData("triangle", 1f, 0.4f)] // the cap's inner part is gone (its inscribed circle is 0.38) with every side long enough
    [InlineData("square", 1f, 5f)]
    [InlineData("square", 1f, 0f)]
    [InlineData("square", 1f, -0.1f)]
    [InlineData("square", 1f, float.NaN)]
    public void ARimWiderThanTheShortestEdgeAllowsIsRefused(string name, float halfWidth, float rim)
    {
        var refused = Assert.Throws<ArgumentOutOfRangeException>(() => Extrude.RimmedPrism(Outline(name), halfWidth, rim));

        Assert.Equal("rim", refused.ParamName);
    }

    [Fact]
    public void AVerySharpCornerTurnsNoTriangleInsideOut()
    {
        // Its tip is 0.6 degrees, so rounding in the sides' normals would throw the inner corner there far off.
        (float X, float Y)[] needle =
            [(-0.42231837f, -0.044293635f), (-0.13429886f, -0.07630412f), (-0.11820933f, -0.07501914f)];

        // The inscribed circle's radius is 1.447 mm: the last 16 micrometres before a rim is refused.
        for (var step = 0; step <= 160; step++)
        {
            var mesh = Extrude.RimmedPrism(needle, 0.007f, 0.00143f + step * 1e-7f);
            var p = MeshAssert.Positions(mesh).ToArray();
            var normals = MeshAssert.Normals(mesh).ToArray();
            for (var t = 0; t < mesh.Indices.Length; t += 3)
            {
                var (a, b, c) = (mesh.Indices[t], mesh.Indices[t + 1], mesh.Indices[t + 2]);
                var cross = Vector3.Cross(p[b] - p[a], p[c] - p[a]);
                Assert.True(Vector3.Dot(cross, normals[a] + normals[b] + normals[c]) > 0, $"step {step}, triangle {t / 3}");
            }
        }
    }

    [Fact]
    public void ARimmedPrismRefusesWhatAPrismRefuses()
    {
        Assert.Throws<ArgumentException>(() => Extrude.RimmedPrism([(0, 0), (2, 0), (1, 0.5f), (2, 2), (0, 2)], 0.5f, 0.1f));
        Assert.Throws<ArgumentException>(() => Extrude.RimmedPrism([(0, 0), (1, 0)], 0.5f, 0.1f));
        Assert.Throws<ArgumentOutOfRangeException>(() => Extrude.RimmedPrism(UnitSquare, 0f, 0.1f));
        Assert.Throws<ArgumentNullException>(() => Extrude.RimmedPrism(null!, 0.5f, 0.1f));
    }

    /// <summary>Points spread over every triangle, its sides included, with the normal as it is shaded there.</summary>
    private static IEnumerable<(Vector3 Position, Vector3 Normal)> Samples(Mesh mesh)
    {
        const int steps = 8;
        var p = MeshAssert.Positions(mesh).ToArray();
        var n = MeshAssert.Normals(mesh).ToArray();
        for (var t = 0; t < mesh.Indices.Length; t += 3)
        {
            var (a, b, c) = (mesh.Indices[t], mesh.Indices[t + 1], mesh.Indices[t + 2]);
            for (var i = 0; i <= steps; i++)
            {
                for (var j = 0; j <= steps - i; j++)
                {
                    var (u, v) = (i / (float)steps, j / (float)steps);
                    yield return (p[a] * (1 - u - v) + p[b] * u + p[c] * v, n[a] * (1 - u - v) + n[b] * u + n[c] * v);
                }
            }
        }
    }

    /// <summary>The planes of a convex mesh with flat normals, each once.</summary>
    private static (Vector3 Normal, float Distance)[] Planes(Mesh flat) =>
        MeshAssert.Positions(flat).Zip(MeshAssert.Normals(flat))
            .GroupBy(v => v.Second)
            .Select(g => (g.Key, Vector3.Dot(g.Key, g.First().First)))
            .ToArray();

    private static float Area(Mesh mesh)
    {
        var p = MeshAssert.Positions(mesh).ToArray();
        return Enumerable.Range(0, mesh.Indices.Length / 3).Sum(t =>
        {
            var a = p[mesh.Indices[t * 3]];
            return Vector3.Cross(p[mesh.Indices[t * 3 + 1]] - a, p[mesh.Indices[t * 3 + 2]] - a).Length() / 2;
        });
    }
}
