using System.Numerics;

namespace Gametest.Generators.Tests;

/// <summary>The camera goes round what it looks at, at any angle and distance that a mouse can ask for, and is never in the scanned rock or behind it.</summary>
public class HighlandRoomTests
{
    // As in the client's PlaceCamera and PlaceVisit: how far out it goes, and what it looks at from the places that have a button and on the way between them.
    private const double Furthest = 45;
    private const float Shoulders = 1.55f;
    private static readonly HighlandMesh Mesh = new(new HighlandGround(HighlandGround.TrialSeed));
    private static readonly HighlandRoom Room = NewRoom();
    private static readonly double[] Ups = [-35, -12, 0, 3, 6, 9, 12, 15, 18, 22, 28, 36, 50, 80];

    private static readonly (Vector3 A, Vector3 B, Vector3 C)[] Rock = [.. Placed(ScannedRock.Cliff["cliff0"], OnCliff), .. Placed(ScannedRock.Cliff["block"], OnBlock)];

    private static HighlandRoom NewRoom() => new(ScannedRock.Cliff["cliff0"], ScannedRock.Cliff["block"], Mesh);

    public static TheoryData<float, float, float> Pivots
    {
        get
        {
            var data = new TheoryData<float, float, float> { { -0.35f, 2.3f, -0.6f }, { -0.62f, 1.35f, -1.4f } };
            foreach (var share in new[] { 0.06, HighlandPath.TopOfRise, 0.55, 0.8, 1 })
            {
                var (x, z) = HighlandPath.At(share);
                data.Add((float)x, Mesh.Drawn(x, z).Height + Shoulders, (float)z);
            }

            return data;
        }
    }

    private static Vector3 OnCliff(Vector3 p)
    {
        var (x, z) = HighlandGround.OnEdge(p.X, p.Z);
        return new Vector3((float)x, p.Y + (float)HighlandGround.EdgeBase, (float)z);
    }

    private static Vector3 OnBlock(Vector3 p)
    {
        var (turned, at) = HighlandWay.BlockStands;
        return Vector3.Transform(p, turned) + at + new Vector3(0, Mesh.Drawn(at.X, at.Z).Height, 0);
    }

    private static IEnumerable<(Vector3 A, Vector3 B, Vector3 C)> Placed(Mesh form, Func<Vector3, Vector3> placed)
    {
        var points = form.Positions.Chunk(3).Select(p => placed(new Vector3(p[0], p[1], p[2]))).ToArray();
        return Enumerable.Range(0, form.Indices.Length / 3).Select(t => (points[form.Indices[3 * t]], points[form.Indices[(3 * t) + 1]], points[form.Indices[(3 * t) + 2]]));
    }

    /// <summary>How far along a line the rock itself is met, by its triangles, as a share of it; more than 1 when it is not.</summary>
    private static double Meets(Vector3 from, Vector3 to)
    {
        var (way, nearest) = (to - from, 2.0);
        foreach (var (a, b, c) in Rock)
        {
            var (one, two) = (b - a, c - a);
            var across = Vector3.Cross(way, two);
            var leans = Vector3.Dot(one, across);
            if (Math.Abs(leans) < 1e-9f)
            {
                continue;
            }

            var off = from - a;
            var u = Vector3.Dot(off, across) / leans;
            var over = Vector3.Cross(off, one);
            var v = Vector3.Dot(way, over) / leans;
            var t = Vector3.Dot(two, over) / leans;
            nearest = u >= 0 && v >= 0 && u + v <= 1 && t >= 0 ? Math.Min(nearest, t) : nearest;
        }

        return nearest;
    }

    [Theory]
    [MemberData(nameof(Pivots))]
    public void TheCameraIsNeverInTheRockOrBehindIt(float x, float y, float z)
    {
        var pivot = new Vector3(x, y, z);
        var asked = (from round in Enumerable.Range(-90, 180) from up in Ups select (Round: round * 2, Up: up)).Select(a => (a.Round, a.Up, Room.Stand(pivot, a.Round, a.Up, Furthest).At)).ToArray();
        Parallel.ForEach(asked, a =>
        {
            // On for half a metre more: so near it may not be either.
            var on = a.At + (0.5f * Vector3.Normalize(a.At - pivot));
            Assert.True(Meets(pivot, on) > 1, $"in the rock at {a.Round}, {a.Up}");
        });
    }

    [Fact]
    public void WithoutItTheCameraWouldBeInTheRock()
    {
        var pivot = new Vector3(-0.35f, 2.3f, -0.6f);
        var way = new Vector3(MathF.Sin(1.1f), 0.15f, MathF.Cos(1.1f));
        Assert.InRange(Meets(pivot, pivot + (45 * way)), 0.2, 1);
    }

    [Theory]
    [MemberData(nameof(Pivots))]
    public void ItIsBroughtInWithoutAJump(float x, float y, float z)
    {
        var pivot = new Vector3(x, y, z);
        foreach (var up in Ups)
        {
            var ways = Enumerable.Range(0, 1441).Select(i => Room.From(pivot, i * 0.25, up, Furthest)).ToArray();
            // Four turns of a hair's breadth to a degree: and a degree is a metre and a half at the most.
            Assert.All(ways.Zip(ways.Skip(1)), w => Assert.InRange(Math.Abs(w.First - w.Second), 0, 0.376));
        }

        foreach (var round in Enumerable.Range(0, 90).Select(i => i * 4))
        {
            var ways = Enumerable.Range(0, 461).Select(i => Room.From(pivot, round, -35 + (i * 0.25), Furthest)).ToArray();
            Assert.All(ways.Zip(ways.Skip(1)), w => Assert.InRange(Math.Abs(w.First - w.Second), 0, 0.376));
        }
    }

    [Fact]
    public void WhereNoRockIsItIsAsFarAsItWasAskedFor()
    {
        var pivot = new Vector3(-0.35f, 2.3f, -0.6f);
        // What one sees first from each button, and all round when it is near.
        Assert.Equal(8.2, Room.Stand(pivot, 172, 1, 8.2).Distance, 6);
        Assert.All(Enumerable.Range(0, 24), i => Assert.Equal(12, Room.Stand(pivot, 15 * i, 10, 12).Distance, 6));
        Assert.All(Enumerable.Range(12, 8), i => Assert.Equal(45, Room.Stand(pivot, 15 * i, 10, 45).Distance, 6));
        Assert.Equal(45, Room.Stand(pivot, 45, 60, 45).Distance, 6);
        // And at the rock it stands before it, not far from it.
        Assert.InRange(Room.Stand(pivot, 45, 3, 45).Distance, 12, 26);
    }
}
