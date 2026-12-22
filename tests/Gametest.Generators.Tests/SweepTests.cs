using System.Numerics;
using Gametest.Generators;

namespace Gametest.Generators.Tests;

public class SweepTests
{
    // 2 wide and 1 high, so that a turned outline shows.
    private static readonly (float U, float V)[] Flat = Profiles.RoundedRectangle(2, 1, 0, 1);

    private static float Reach(Mesh m, Func<Vector3, float> along) => MeshAssert.Positions(m).Max(along);

    [Fact]
    public void AStraightSweepIsTheLoftBetweenItsEnds()
    {
        var outline = Profiles.RoundedRectangle(2, 1, 0.2f, 3);

        var sweep = Sweep.Along([new Vector3(1, 2, 3), new Vector3(5, 2, 3)], outline, 40);

        var loft = Loft.Between(
            [
                new Frame(new Vector3(1, 2, 3), Vector3.UnitZ, Vector3.UnitY, outline),
                new Frame(new Vector3(5, 2, 3), Vector3.UnitZ, Vector3.UnitY, outline),
            ],
            40);
        Assert.Equal(loft.Indices, sweep.Indices);
        Assert.All(loft.Positions.Zip(sweep.Positions), p => Assert.Equal(p.First, p.Second, 1e-6f));
        Assert.All(loft.Normals.Zip(sweep.Normals), n => Assert.Equal(n.First, n.Second, 1e-6f));
    }

    [Fact]
    public void APointOnTheStraightChangesNothingOfTheForm()
    {
        var sweep = Sweep.Along([Vector3.Zero, new Vector3(1, 0, 0), new Vector3(4, 0, 0)], Flat, 40);

        Assert.True(ShapeChecks.IsClosed(sweep));
        Assert.Equal(8.0, ShapeChecks.SignedVolume(sweep), 0.008);
    }

    [Fact]
    public void ARightAngleKeepsTheThickness()
    {
        // Forward, and then up: the bend is across the outline's height.
        var up = Sweep.Along([Vector3.Zero, new Vector3(5, 0, 0), new Vector3(5, 5, 0)], Flat, 40);
        // Forward, and then to the right: across its width.
        var right = Sweep.Along([Vector3.Zero, new Vector3(5, 0, 0), new Vector3(5, 0, 5)], Flat, 40);

        foreach (var bent in new[] { up, right })
        {
            Assert.True(ShapeChecks.IsClosed(bent));
            // A mitre takes from the inside what it gives to the outside.
            Assert.Equal(20.0, ShapeChecks.SignedVolume(bent), 0.02);
            Assert.Equal(0, MeshAssert.ZeroAreaTriangles(bent));
        }

        Assert.Equal(5.5f, Reach(up, p => p.X), 1e-5f);
        Assert.Equal(1f, Reach(up, p => p.Z), 1e-5f);
        Assert.Equal(6f, Reach(right, p => p.X), 1e-5f);
        Assert.Equal(0.5f, Reach(right, p => p.Y), 1e-5f);
        // After the bend the end is as thick as the start.
        var end = MeshAssert.Positions(up).Where(p => p.Y > 4.99f).ToArray();
        Assert.Equal(4.5f, end.Min(p => p.X), 1e-5f);
        Assert.Equal(5.5f, end.Max(p => p.X), 1e-5f);
    }

    [Fact]
    public void AnObliqueOutlineKeepsItsThicknessRoundAnObliqueBend()
    {
        Vector3[] path = [Vector3.Zero, new(4, 1, 0), new(6, 4, 3), new(5, 8, 7)];

        var sweep = Sweep.Along(path, Profiles.Ellipse(1, 0.6f, 12), 60);

        Assert.True(ShapeChecks.IsClosed(sweep));
        var area = 12 * 0.5 * Math.Sin(Math.PI / 6) * 0.5 * 0.3;
        var length = path.Zip(path.Skip(1)).Sum(l => Vector3.Distance(l.First, l.Second));
        Assert.Equal(area * length, ShapeChecks.SignedVolume(sweep), 0.001 * area * length);
    }

    [Fact]
    public void TheOutlineStaysUprightRoundABendInTheLevel()
    {
        var path = Enumerable.Range(0, 13).Select(i => 10 * new Vector3(MathF.Sin(i * MathF.PI / 12), 0, MathF.Cos(i * MathF.PI / 12)));

        var sweep = Sweep.Along([.. path], Flat, 40);

        Assert.True(ShapeChecks.IsClosed(sweep));
        Assert.All(MeshAssert.Positions(sweep), p => Assert.Equal(0.5f, Math.Abs(p.Y), 1e-5f));
    }

    [Fact]
    public void TheOutlineIsCarriedWithoutTwistThroughALoopOverItself()
    {
        // Straight up and over: the direction passes through the first up, where a frame looked up anew would flip.
        Vector3[] path = [Vector3.Zero, new(5, 0, 0), new(5, 5, 0), new(0, 5, 0), new(-5, 5, 0)];

        var sweep = Sweep.Along(path, Flat, 40);

        Assert.True(ShapeChecks.IsClosed(sweep));
        Assert.All(MeshAssert.Positions(sweep), p => Assert.Equal(1f, Math.Abs(p.Z), 1e-5f));
    }

    [Fact]
    public void TheFirstUpIsTheCallersAndNeedNotBeSquareToThePath()
    {
        var upright = Sweep.Along([Vector3.Zero, new Vector3(0, 4, 0)], Flat, 40, new Vector3(3, 7, 0));

        Assert.True(ShapeChecks.IsClosed(upright));
        Assert.Equal(8.0, ShapeChecks.SignedVolume(upright), 0.008);
        Assert.Equal(0.5f, Reach(upright, p => p.X), 1e-5f);
        Assert.Equal(1f, Reach(upright, p => p.Z), 1e-5f);
    }

    [Fact]
    public void AnUpAlongThePathOrOfNoLengthIsRefused()
    {
        Vector3[] rising = [Vector3.Zero, new(0, 4, 0)];

        Assert.Throws<ArgumentException>(() => Sweep.Along(rising, Flat, 40));
        Assert.Throws<ArgumentException>(() => Sweep.Along(rising, Flat, 40, Vector3.Zero));
        Assert.Throws<ArgumentException>(() => Sweep.Along(rising, Flat, 40, new Vector3(float.NaN, 0, 0)));
    }

    [Theory]
    [InlineData(1.05f, false)]
    [InlineData(0.95f, true)]
    public void ABendTighterThanTheOutlineIsRefused(float leg, bool refused)
    {
        // A U with a right angle at both ends of its bottom, whose inside is 2 * 0.5 shorter than its middle.
        Vector3[] path = [new(0, 5, 0), Vector3.Zero, new(leg, 0, 0), new(leg, 5, 0)];

        if (refused)
        {
            var e = Assert.Throws<ArgumentException>(() => Sweep.Along(path, Flat, 40, Vector3.UnitX));
            Assert.Equal("path", e.ParamName);
        }
        else
        {
            Assert.True(ShapeChecks.IsClosed(Sweep.Along(path, Flat, 40, Vector3.UnitX)));
        }
    }

    [Theory]
    [InlineData(134.0, false)]
    [InlineData(135.0, false)]
    [InlineData(136.0, true)]
    [InlineData(179.0, true)]
    public void ABendOver135DegreesIsRefusedHoweverLongItsLegs(double degrees, bool refused)
    {
        var (sin, cos) = Math.SinCos(degrees * Math.PI / 180);
        Vector3[] path = [Vector3.Zero, new(500, 0, 0), new((float)(500 + 500 * cos), (float)(500 * sin), 0)];

        if (refused)
        {
            var e = Assert.Throws<ArgumentException>(() => Sweep.Along(path, Flat, 40));
            Assert.Equal("path", e.ParamName);
            Assert.Contains("135 degrees", e.Message, StringComparison.Ordinal);
        }
        else
        {
            var bent = Sweep.Along(path, Flat, 40);

            Assert.True(ShapeChecks.IsClosed(bent));
            // The mitre reaches half the thickness times the tangent of half the bend beyond the path's point.
            Assert.Equal(500 + 0.5 * Math.Tan(degrees * Math.PI / 360), Reach(bent, p => p.X), 1e-3);
        }
    }

    // The hash is of the mesh as it was first built: a change of it is a change of every form that uses a sweep.
    [Fact]
    public void ASweepIsTheSameBitForBit()
    {
        var mesh = Sweep.Along(
            [Vector3.Zero, new(0.04f, 0.01f, 0), new(0.06f, 0.04f, 0.03f), new(0.05f, 0.08f, 0.07f)],
            Profiles.RoundedRectangle(0.01f, 0.004f, 0.001f, 2),
            50);

        Assert.Equal("73836A29C0DEA445236942E0634F4DEA19745659F4DC645E4E8B885BFB665DA9", MeshAssert.Hash(mesh));
    }

    [Fact]
    public void ALegShorterThanItsMitreAtAnEndIsRefused()
    {
        Assert.Throws<ArgumentException>(
            () => Sweep.Along([Vector3.Zero, new Vector3(5, 0, 0), new Vector3(5, 0.45f, 0)], Flat, 40));
    }

    [Fact]
    public void ATightTriggerGuardIsClosedAndItsRoundEdgesAreSmooth()
    {
        // A strip 10 mm wide and 2 mm thick, round a corner of 6 mm in eight steps.
        List<Vector3> path = [new(0, 0, 0), new(0.03f, 0, 0)];
        for (var i = 1; i <= 8; i++)
        {
            var angle = i * MathF.PI / 16;
            path.Add(new Vector3(0.03f + 0.006f * MathF.Sin(angle), 0.006f * (1 - MathF.Cos(angle)), 0));
        }

        path.Add(new Vector3(0.036f, 0.03f, 0));
        var strip = Sweep.Along(path, Profiles.RoundedRectangle(0.01f, 0.002f, 0, 1), 30);

        Assert.True(ShapeChecks.IsClosed(strip));
        Assert.Equal(0, MeshAssert.ZeroAreaTriangles(strip));
        // Steps of at most 11.25 degrees along the strip, and its square edges.
        Assert.All(MeshAssert.Edges(strip), e => Assert.Equal(e.Degrees < 30 ? 2 : 0, e.Shared));
    }

    [Fact]
    public void APathThatIsNoPathIsRefused()
    {
        Vector3[][] paths =
        [
            [Vector3.Zero],
            [Vector3.Zero, Vector3.Zero],
            [Vector3.Zero, new(5, 0, 0), new(5, 0, 0), new(9, 0, 0)],
            // Straight back.
            [Vector3.Zero, new(5, 0, 0), new(1, 0, 0)],
            [Vector3.Zero, new(float.NaN, 0, 0)],
            [Vector3.Zero, new(float.PositiveInfinity, 0, 0)],
        ];

        foreach (var path in paths)
        {
            var e = Assert.Throws<ArgumentException>(() => Sweep.Along(path, Flat, 40));
            Assert.Equal("path", e.ParamName);
        }

        Assert.Throws<ArgumentNullException>(() => Sweep.Along(null!, Flat, 40));
    }

    [Fact]
    public void AConcaveOutlineOrACreaseThatIsNoAngleIsRefused()
    {
        Vector3[] path = [Vector3.Zero, new(5, 0, 0)];

        var e = Assert.Throws<ArgumentException>(() => Sweep.Along(path, [(0, 0), (2, 0), (1, 0.5f), (2, 2), (0, 2)], 40));
        Assert.Equal("outline", e.ParamName);
        Assert.Throws<ArgumentNullException>(() => Sweep.Along(path, null!, 40));
        Assert.Throws<ArgumentOutOfRangeException>(() => Sweep.Along(path, Flat, 181));
    }

    [Fact]
    public void TheEndsCanBeDividedFromTheirMiddle()
    {
        Vector3[] path = [Vector3.Zero, new(0.1f, 0, 0), new(0.15f, 0.05f, 0)];
        var outline = Profiles.Ellipse(0.02f, 0.02f, 12);
        var corner = Sweep.Along(path, outline, 40);
        var middle = Sweep.Along(path, outline, 40, capsFromMiddle: true);
        Assert.True(ShapeChecks.IsClosed(middle));
        Assert.Equal(corner.Indices.Length + 3 * 2 * 2, middle.Indices.Length);
        Assert.Equal(ShapeChecks.SignedVolume(corner), ShapeChecks.SignedVolume(middle), 1e-9);
    }
}
