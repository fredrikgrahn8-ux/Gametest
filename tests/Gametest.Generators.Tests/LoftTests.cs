using System.Numerics;
using Gametest.Generators;

namespace Gametest.Generators.Tests;

public class LoftTests
{
    private static readonly (float U, float V)[] Square = Profiles.RoundedRectangle(2, 2, 0, 1);

    private static Frame At(float x, (float U, float V)[] outline) =>
        new(new Vector3(x, 0, 0), Vector3.UnitZ, Vector3.UnitY, outline);

    private static (float U, float V)[] Scaled((float U, float V)[] outline, float scale) =>
        [.. outline.Select(p => (p.U * scale, p.V * scale))];

    private static (float U, float V)[] Turned((float U, float V)[] outline, double degrees)
    {
        var (sin, cos) = Math.SinCos(degrees * Math.PI / 180);
        return [.. outline.Select(p => ((float)(p.U * cos - p.V * sin), (float)(p.U * sin + p.V * cos)))];
    }

    [Fact]
    public void AStraightBoxIsClosedWithItsVolume()
    {
        var box = Loft.Between([At(1, Square), At(4, Square)], 30);

        Assert.True(ShapeChecks.IsClosed(box));
        Assert.Equal(12.0, ShapeChecks.SignedVolume(box), 0.012);
        Assert.Equal((1f, 4f), ShapeChecks.ExtentX(box));
        Assert.Equal(12 * 3, box.Indices.Length);
        MeshAssert.NormalsAreUnitAndOutward(box);
    }

    [Fact]
    public void RightAndUpPointWhereTheFrameSays()
    {
        var box = Loft.Between([At(0, [(0, 0), (3, 0), (3, 1), (0, 1)]), At(1, [(0, 0), (3, 0), (3, 1), (0, 1)])], 30);

        Assert.Equal(3f, MeshAssert.Positions(box).Max(p => p.Z), 1e-6f);
        Assert.Equal(1f, MeshAssert.Positions(box).Max(p => p.Y), 1e-6f);
        Assert.Equal(0f, MeshAssert.Positions(box).Min(p => p.Z), 1e-6f);
    }

    [Fact]
    public void AFrustumIsClosedWithItsVolume()
    {
        var frustum = Loft.Between([At(0, Square), At(3, Scaled(Square, 0.5f))], 30);

        Assert.True(ShapeChecks.IsClosed(frustum));
        // h/3 (A + a + sqrt(A a)) = 1 * (4 + 1 + 2).
        Assert.Equal(7.0, ShapeChecks.SignedVolume(frustum), 0.007);
        MeshAssert.NormalsAreUnitAndOutward(frustum);
    }

    [Fact]
    public void EitherWindingAndEitherDirectionGivesTheSameSolid()
    {
        (float U, float V)[] clockwise = [.. Square.Reverse()];
        Mesh[] boxes =
        [
            Loft.Between([At(1, clockwise), At(4, clockwise)], 30),
            Loft.Between([At(4, Square), At(1, Square)], 30),
            Loft.Between([At(4, clockwise), At(1, clockwise)], 30),
        ];

        foreach (var box in boxes)
        {
            Assert.True(ShapeChecks.IsClosed(box));
            Assert.Equal(12.0, ShapeChecks.SignedVolume(box), 0.012);
            MeshAssert.NormalsAreUnitAndOutward(box);
        }
    }

    [Fact]
    public void AnOutlineOffItsCentreMaySwingEitherWay()
    {
        // Both frames turn about the same centre, which says nothing of which way the outline goes.
        (float U, float V)[] outline = [(5, 0), (6, 0), (6, 1), (5, 1)];
        Mesh Swung(double degrees)
        {
            var (sin, cos) = Math.SinCos(degrees * Math.PI / 180);
            return Loft.Between(
                [
                    new Frame(Vector3.Zero, Vector3.UnitZ, Vector3.UnitY, outline),
                    new Frame(Vector3.Zero, new Vector3((float)sin, 0, (float)cos), Vector3.UnitY, outline),
                ],
                30);
        }

        // A wedge between two planes at 20 degrees, 1 high, whose base is two triangles' difference.
        var volume = (36 - 25) * Math.Sin(Math.PI / 9) / 2;
        foreach (var mesh in new[] { Swung(20), Swung(-20) })
        {
            Assert.True(ShapeChecks.IsClosed(mesh));
            Assert.Equal(volume, ShapeChecks.SignedVolume(mesh), 0.001 * volume);
            MeshAssert.NormalsAreUnitAndOutward(mesh);
        }
    }

    // The hash is of the mesh as it was first built: a change of it is a change of every form that uses a loft.
    [Fact]
    public void ALoftIsTheSameBitForBit()
    {
        var mesh = Loft.Between(
            [
                At(0, Profiles.RoundedRectangle(0.04f, 0.06f, 0.01f, 3)),
                At(0.1f, Profiles.RoundedRectangle(0.03f, 0.05f, 0.004f, 3)),
                At(0.25f, Profiles.Ellipse(0.03f, 0.04f, 16)),
            ],
            40);

        Assert.Equal("B9E4528AF341BF6FFA985F2062F4BEFED12D8E608BC6C60F8BE91D4CA1384A2C", MeshAssert.Hash(mesh));
    }

    [Fact]
    public void SeveralFramesMakeOneClosedSolid()
    {
        var outline = Profiles.RoundedRectangle(2, 3, 0.5f, 4);

        var solid = Loft.Between([At(0, outline), At(1, outline), At(2, Scaled(outline, 0.8f)), At(3, outline)], 30);

        Assert.True(ShapeChecks.IsClosed(solid));
        Assert.Equal(0, MeshAssert.ZeroAreaTriangles(solid));
        // Three bands of two triangles a side, and two caps.
        Assert.Equal(3 * ((3 * 2 * 20) + (2 * 18)), solid.Indices.Length);
    }

    [Fact]
    public void AnEdgeAtTheCreaseOrOverHasTwoNormalsAndAFlatterOneSharesOne()
    {
        // A regular hexagon: its sides meet at 60 degrees.
        var hexagon = Profiles.Ellipse(2, 2, 6);
        var point = new Vector3(1, 0, 1);

        var smooth = Loft.Between([At(0, hexagon), At(1, hexagon), At(2, hexagon)], 61);
        var exact = Loft.Between([At(0, hexagon), At(1, hexagon), At(2, hexagon)], 60);
        var sharp = Loft.Between([At(0, hexagon), At(1, hexagon), At(2, hexagon)], 59);

        var normal = Assert.Single(MeshAssert.NormalsAt(smooth, point));
        Assert.True(Vector3.Distance(normal, Vector3.UnitZ) < 1e-5f, $"{normal}");
        Assert.Equal(2, MeshAssert.NormalsAt(exact, point).Length);
        Assert.Equal(2, MeshAssert.NormalsAt(sharp, point).Length);
        Assert.All(MeshAssert.NormalsAt(sharp, point), n => Assert.Equal(MathF.Cos(MathF.PI / 6), n.Z, 1e-5f));
    }

    [Fact]
    public void StepsMeantToBeAtTheCreaseAreSharpAtEveryPoint()
    {
        // Rounding puts some of these steps a hair under 30 degrees. From a flat side to its corner is half a step.
        for (var size = 0.01f; size < 0.05f; size += 0.0013f)
        {
            var outline = Profiles.RoundedRectangle(size, 1.4f * size, 0.31f * size, 3);
            var mesh = Loft.Between([At(0, outline), At(0.1f, outline)], 30);

            Assert.All(MeshAssert.Edges(mesh).Where(e => e.Degrees > 29), e => Assert.Equal(0, e.Shared));
        }
    }

    [Fact]
    public void TheCreaseHoldsFromFrameToFrameToo()
    {
        // Straight, and then tapered 45 degrees.
        Frame[] frames = [At(0, Scaled(Square, 2)), At(2, Scaled(Square, 2)), At(3, Square)];
        var onTheEdge = new Vector3(2, 2, 2);

        // Round the outline each corner is sharp in both; along, the bend is 45 degrees.
        Assert.Equal(4, MeshAssert.NormalsAt(Loft.Between(frames, 44), onTheEdge).Length);
        Assert.Equal(2, MeshAssert.NormalsAt(Loft.Between(frames, 46), onTheEdge).Length);
    }

    [Theory]
    [InlineData(20f)]
    [InlineData(40f)]
    [InlineData(100f)]
    public void EveryEdgeOverTheCreaseIsSplitAtBothEndsAndEveryFlatterOneShared(float crease)
    {
        // Corners of 30 degrees a step, straight for two bands: the angles are the same all along.
        var outline = Profiles.RoundedRectangle(2, 3, 0.5f, 3);
        var mesh = Loft.Between([At(0, outline), At(1, outline), At(2, outline)], crease);

        // The caps' borders, at 90 degrees, are split at any crease.
        foreach (var (degrees, shared, _, _) in MeshAssert.Edges(mesh).Where(e => e.Degrees < 89))
        {
            Assert.Equal(degrees < crease ? 2 : 0, shared);
        }

        Assert.All(MeshAssert.Edges(mesh).Where(e => e.Degrees > 89), e => Assert.Equal(0, e.Shared));
    }

    [Fact]
    public void AnEdgeOverTheCreaseStaysSharpWhereItsCreaseEnds()
    {
        // Straight, where the corners are 90 degrees, and then tapered 45, where they are 60.
        var mesh = Loft.Between([At(0, Scaled(Square, 2)), At(2, Scaled(Square, 2)), At(3, Square)], 75);

        Assert.True(ShapeChecks.IsClosed(mesh));
        var edges = MeshAssert.Edges(mesh).ToArray();
        // The four straight corners and the back cap's border.
        Assert.Equal([0, 0, 0, 0, 0, 0, 0, 0], edges.Where(e => e.Degrees > 89 && e.Degrees < 91).Select(e => e.Shared));
        // The tapered corners share their vertices but where the crease runs into them.
        Assert.Equal([1, 1, 1, 1], edges.Where(e => e.Degrees > 59 && e.Degrees < 61).Select(e => e.Shared));
        // The bend from straight to tapered is round.
        var bend = edges.Where(e => Math.Abs(e.From.X - 2) < 1e-6f && Math.Abs(e.To.X - 2) < 1e-6f).ToArray();
        Assert.Equal([2, 2, 2, 2], bend.Select(e => e.Shared));
        Assert.All(bend, e => Assert.Equal(45.0, e.Degrees, 0.01));
    }

    [Fact]
    public void AFlatSideNextToAFineCornerStillLooksFlat()
    {
        var outline = Profiles.RoundedRectangle(0.04f, 0.06f, 0.002f, 4);
        var mesh = Loft.Between([At(0, outline), At(0.1f, outline), At(0.2f, outline)], 40);

        // Where the top's flat side ends and the corner begins, 22.5 degrees away.
        var normal = Assert.Single(MeshAssert.NormalsAt(mesh, new Vector3(0.1f, 0.03f, 0.018f)));
        Assert.True(normal.Y > MathF.Cos(MathF.PI / 180), $"{normal} leans over a degree from the flat side's normal");
    }

    [Fact]
    public void ACapFromTheMiddleHasATriangleForEachSideAndIsElseTheSame()
    {
        var outline = Profiles.Ellipse(2, 2, 24);
        var fan = Loft.Between([At(0, outline), At(1, outline)], 30);
        var spokes = Loft.Between([At(0, outline), At(1, outline)], 30, capsFromMiddle: true);

        Assert.True(ShapeChecks.IsClosed(spokes));
        Assert.Equal(0, MeshAssert.ZeroAreaTriangles(spokes));
        Assert.Equal(ShapeChecks.SignedVolume(fan), ShapeChecks.SignedVolume(spokes), 1e-5);
        Assert.Equal(3 * ((2 * 24) + (2 * 22)), fan.Indices.Length);
        Assert.Equal(3 * ((2 * 24) + (2 * 24)), spokes.Indices.Length);
        // Each of the two middles is a point of its own cap alone.
        Assert.Single(MeshAssert.NormalsAt(spokes, Vector3.Zero));
        Assert.Single(MeshAssert.NormalsAt(spokes, Vector3.UnitX));
    }

    [Fact]
    public void TheCapsAreFlatWithVerticesOfTheirOwn()
    {
        var outline = Profiles.Ellipse(2, 2, 12);
        var tilted = new Frame(new Vector3(3, 0, 0), Vector3.UnitZ, Vector3.Normalize(new Vector3(1, 2, 0)), outline);

        var mesh = Loft.Between([At(0, outline), tilted], 180);

        Assert.True(ShapeChecks.IsClosed(mesh));
        var front = Vector3.Normalize(new Vector3(2, -1, 0));
        Assert.Equal(12, MeshAssert.Normals(mesh).Count(n => Vector3.Distance(n, -Vector3.UnitX) < 1e-5f));
        Assert.Equal(12, MeshAssert.Normals(mesh).Count(n => Vector3.Distance(n, front) < 1e-5f));
        Assert.Equal(4 * 12, mesh.Positions.Length / 3);
    }

    [Theory]
    [InlineData(20.0)]
    [InlineData(-20.0)]
    public void AQuadThatIsNotFlatIsSplitAlongItsShorterDiagonal(double degrees)
    {
        var mesh = Loft.Between([At(0, Square), At(2, Turned(Square, degrees))], 30);

        Assert.True(ShapeChecks.IsClosed(mesh));
        var p = MeshAssert.Positions(mesh).ToArray();
        var longest = Enumerable.Range(0, mesh.Indices.Length)
            .Select(i => (p[mesh.Indices[i]], p[mesh.Indices[i - i % 3 + (i + 1) % 3]]))
            .Where(e => Math.Abs(e.Item1.X - e.Item2.X) > 1)
            .Max(e => Vector3.Distance(e.Item1, e.Item2));
        // From a corner to the next one's place, turned towards it: a chord of 90 - 20 degrees on a radius of sqrt(2).
        var chord = 2 * Math.Sqrt(2) * Math.Sin((90 - Math.Abs(degrees)) * Math.PI / 360);
        Assert.Equal(Math.Sqrt(4 + chord * chord), longest, 1e-4);
    }

    [Fact]
    public void PointsWhereTheOutlineGoesStraightOnAreAllowed()
    {
        // One on a side, two on a side, and one on every side.
        (float U, float V)[][] outlines =
        [
            [(-1, -1), (0, -1), (1, -1), (1, 1), (-1, 1)],
            [(-1, -1), (-0.5f, -1), (0.5f, -1), (1, -1), (1, 1), (-1, 1)],
            [(-1, -1), (0, -1), (1, -1), (1, 0), (1, 1), (0, 1), (-1, 1), (-1, 0)],
            [(-1, -1), (-0.5f, -1), (0.5f, -1), (1, -1), (1, -0.5f), (1, 0.5f), (1, 1), (-1, 1)],
        ];

        foreach (var outline in outlines)
        {
            var box = Loft.Between([At(0, outline), At(3, outline)], 30);

            Assert.True(ShapeChecks.IsClosed(box));
            Assert.Equal(0, MeshAssert.ZeroAreaTriangles(box));
            Assert.Equal(12.0, ShapeChecks.SignedVolume(box), 0.012);
            MeshAssert.NormalsAreUnitAndOutward(box);
        }
    }

    [Fact]
    public void FramesOfDifferentPointCountsAreRefused()
    {
        Assert.Throws<ArgumentException>(() => Loft.Between([At(0, Square), At(1, Profiles.Ellipse(2, 2, 5))], 30));
    }

    [Fact]
    public void FramesOfDifferentWindingsAreRefused()
    {
        Assert.Throws<ArgumentException>(() => Loft.Between([At(0, Square), At(1, [.. Square.Reverse()])], 30));
    }

    [Fact]
    public void AnOutlineThatIsNotAConvexPolygonIsRefused()
    {
        (float U, float V)[][] outlines =
        [
            [(0, 0), (2, 0), (1, 0.5f), (2, 2), (0, 2)],
            // Goes out along a side and back again.
            [(0, 0), (2, 0), (1, 0), (1, 1), (0, 1)],
            // A five-pointed star, which turns the same way at every point but goes round twice.
            [.. Enumerable.Range(0, 5).Select(i => (MathF.Cos(i * 0.8f * MathF.PI), MathF.Sin(i * 0.8f * MathF.PI)))],
            // Twice round the square.
            [.. Square, .. Square],
            [(0, 0), (1, 0), (1, 0), (1, 1), (0, 1)],
            [(0, 0), (1, 0), (2, 0)],
            [(0, 0), (1, 0)],
            [(0, 0), (1, 0), (1, float.NaN), (0, 1)],
            [(0, 0), (1, 0), (1, float.PositiveInfinity), (0, 1)],
        ];

        foreach (var outline in outlines)
        {
            Assert.Throws<ArgumentException>(() => Loft.Between([At(0, outline), At(1, outline)], 30));
        }
    }

    [Fact]
    public void AxesThatAreNotPerpendicularUnitVectorsAreRefused()
    {
        (Vector3 Right, Vector3 Up)[] axes =
        [
            (Vector3.UnitZ * 1.01f, Vector3.UnitY),
            (Vector3.UnitZ, Vector3.UnitY * 0.99f),
            (Vector3.UnitZ, Vector3.Normalize(new Vector3(0, 1, 0.01f))),
            (Vector3.UnitZ, Vector3.Zero),
            (Vector3.UnitZ, new Vector3(0, float.NaN, 0)),
        ];

        foreach (var (right, up) in axes)
        {
            Assert.Throws<ArgumentException>(
                () => Loft.Between([At(0, Square), new Frame(Vector3.UnitX, right, up, Square)], 30));
        }
    }

    [Fact]
    public void AFrameThatIsNotWhollyAheadOfTheOneBeforeIsRefused()
    {
        var tilted = new Frame(Vector3.UnitX * 0.5f, Vector3.UnitZ, Vector3.Normalize(new Vector3(-1, 1, 0)), Square);
        Frame[][] lofts =
        [
            [At(0, Square), At(0, Square)],
            [At(0, Square), At(0, Scaled(Square, 0.5f))],
            [At(0, Square), At(2, Square), At(1, Square)],
            [At(0, Square), tilted],
            [tilted, At(0, Square)],
            // Small enough to be ahead itself, but with the first frame's lower points ahead of its plane.
            [At(0, Square), tilted with { Outline = Scaled(Square, 0.1f) }],
            [At(0, Square), new Frame(new Vector3(float.PositiveInfinity, 0, 0), Vector3.UnitZ, Vector3.UnitY, Square)],
            // Seen from in front instead of from behind.
            [At(0, Square), new Frame(Vector3.UnitX, -Vector3.UnitZ, Vector3.UnitY, Square)],
        ];

        foreach (var frames in lofts)
        {
            Assert.Throws<ArgumentException>(() => Loft.Between(frames, 30));
        }
    }

    [Fact]
    public void OutlinesThatDoNotCorrespondPointByPointAreRefused()
    {
        Assert.Throws<ArgumentException>(() => Loft.Between([At(0, Square), At(1, Turned(Square, 180))], 30));
        Assert.Throws<ArgumentException>(() => Loft.Between([At(0, Square), At(1, Turned(Square, 91))], 30));
        Assert.Throws<ArgumentException>(() => Loft.Between([At(0, Square), At(1, Turned(Square, -91))], 30));
    }

    [Fact]
    public void TooFewFramesOrACreaseThatIsNoAngleIsRefused()
    {
        Assert.Throws<ArgumentException>(() => Loft.Between([At(0, Square)], 30));
        Assert.Throws<ArgumentNullException>(() => Loft.Between(null!, 30));
        Assert.Throws<ArgumentNullException>(() => Loft.Between([At(0, Square), At(1, null!)], 30));
        Assert.Throws<ArgumentNullException>(() => Loft.Between([At(0, Square), null!], 30));
        Assert.Throws<ArgumentOutOfRangeException>(() => Loft.Between([At(0, Square), At(1, Square)], -1));
        Assert.Throws<ArgumentOutOfRangeException>(() => Loft.Between([At(0, Square), At(1, Square)], 181));
        Assert.Throws<ArgumentOutOfRangeException>(() => Loft.Between([At(0, Square), At(1, Square)], float.NaN));
    }

    [Fact]
    public void ACreaseOfZeroSharesNothingAndOneOf180Everything()
    {
        Frame[] frames = [At(0, Square), At(1, Square), At(2, Square)];
        var middle = new Vector3(1, 1, 1);

        Assert.Equal(4, MeshAssert.NormalsAt(Loft.Between(frames, 0), middle).Length);
        Assert.Single(MeshAssert.NormalsAt(Loft.Between(frames, 180), middle));
    }
}
