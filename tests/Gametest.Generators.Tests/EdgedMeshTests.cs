using System.Numerics;
using System.Security.Cryptography;

namespace Gametest.Generators.Tests;

public class EdgedMeshTests
{
    private const float Crease = 35f;
    private const float Millimetre = 0.001f;

    public static TheoryData<int> Indexes() => CarbineFormTests.Indexes();

    [Fact]
    public void ACubeHasTwelveSharpEdgesAndNoneOnItsDiagonals()
    {
        var edged = EdgedMesh.Of(Cube(), Crease);
        // The middles of the triangles' sides: a cube's edge is met from two triangles, and so is a diagonal.
        var middles = Enumerable.Range(0, 12).SelectMany(t => new[] { (0.5f, 0.5f, 0f), (0f, 0.5f, 0.5f), (0.5f, 0f, 0.5f) }
            .Select(w => (Point: At(edged, t, w), Distance: Distance(edged, t, w)))).ToArray();
        Assert.Equal(24, middles.Count(m => m.Distance < 1e-6f));
        Assert.Equal(12, middles.Where(m => m.Distance < 1e-6f).DistinctBy(m => Rounded(m.Point)).Count());
        Assert.Equal(12, middles.Count(m => MathF.Abs(m.Distance - 10 * Millimetre) < 1e-6f));
    }

    [Fact]
    public void EveryPointOfAFaceIsAsFarFromTheEdgesAsItIs()
    {
        var edged = EdgedMesh.Of(Cube(), Crease);
        Assert.All(Enumerable.Range(0, 12), t => Assert.All(Spread(), w =>
        {
            // On a face of the cube one coordinate is 10 mm; the nearest edge is as far off as the other two leave.
            var p = Vector3.Abs(At(edged, t, w));
            var others = new[] { p.X, p.Y, p.Z }.Order().Take(2).ToArray();
            Assert.Equal(10 * Millimetre - others[1], Distance(edged, t, w), 1e-6f);
        }));
    }

    [Fact]
    public void AFaceKnowsWhatIsBeyondItsEdges()
    {
        var edged = EdgedMesh.Of(Cube(), Crease);
        for (var t = 0; t < 12; t++)
        {
            var own = Vector3.Abs(Normal(edged, t));
            var beyond = Enumerable.Range(0, 4).Select(slot => Beyond(edged, t, slot)).ToArray();
            // The four faces round it: exactly along the axes.
            Assert.All(beyond, n => Assert.Equal(0f, Vector3.Dot(own, n!.Value), 1e-7f));
            Assert.Equal(4, beyond.Select(n => Rounded(n!.Value)).Distinct().Count());
        }
    }

    [Fact]
    public void ALeaningFaceBeyondIsToldToATenthOfADegree()
    {
        var wedge = Extrude.Prism([(0, 0), (0.04f, 0), (0.01f, 0.02f)], 0.02f);
        var edged = EdgedMesh.Of(wedge, Crease);
        var faces = Enumerable.Range(0, edged.Positions.Length / 9).Select(t => Normal(edged, t)).ToArray();
        for (var t = 0; t < faces.Length; t++)
        {
            for (var slot = 0; slot < 4; slot++)
            {
                if (Beyond(edged, t, slot) is { } beyond)
                {
                    Assert.True(faces.Max(f => Vector3.Dot(f, beyond)) > 0.999999f, $"no face looks along {beyond}");
                }
            }
        }
    }

    [Theory]
    [InlineData(24)]
    [InlineData(8)]
    public void ARoundTubeHasNoSharpEdgeAlongItsSide(int segments)
    {
        var edged = EdgedMesh.Of(Lathe.Turn([(0, 0.01f), (0.1f, 0.01f)], segments, 0.006f), Crease);
        var (side, end) = (0, 0);
        for (var t = 0; t < edged.Positions.Length / 9; t++)
        {
            foreach (var w in Spread())
            {
                var p = At(edged, t, w);
                var fromEnd = MathF.Min(p.X, 0.1f - p.X);
                if (MathF.Abs(Normal(edged, t).X) > 0.5f)
                {
                    end++;
                    // Between two sides that meet at an angle, the ends' edges are chords.
                    Assert.InRange(Distance(edged, t, w), 0f, 2.01f * Millimetre);
                }
                else
                {
                    side++;
                    Assert.Equal(MathF.Min(fromEnd, EdgedMesh.Reach), MathF.Min(Distance(edged, t, w), EdgedMesh.Reach), 1e-6f);
                }
            }
        }

        Assert.True(side > 0 && end > 0);
    }

    [Fact]
    public void WhatTheMeshShowsAsRoundIsNotSharpHoweverCoarse()
    {
        // Eight sides, at 45 degrees to each other: once shaded as round, and once each as flat.
        Mesh Bar(float smoothUnder) => Loft.Between(
            [.. Enumerable.Range(0, 2).Select(end => new Frame(new Vector3(0.1f * end, 0, 0), Vector3.UnitZ, Vector3.UnitY, Profiles.Ellipse(0.02f, 0.02f, 8)))],
            smoothUnder);
        static float InTheMiddle(EdgedMesh edged) =>
            Enumerable.Range(0, 16).SelectMany(t => Spread().Where(w => At(edged, t, w).X is > 0.04f and < 0.06f).Select(w => Distance(edged, t, w))).Min();
        Assert.True(InTheMiddle(EdgedMesh.Of(Bar(50), Crease)) >= EdgedMesh.Reach);
        Assert.InRange(InTheMiddle(EdgedMesh.Of(Bar(30), Crease)), 0f, 1e-6f);
        Assert.True(InTheMiddle(EdgedMesh.Of(Bar(30), 46f)) >= EdgedMesh.Reach);
        Assert.InRange(InTheMiddle(EdgedMesh.Of(Bar(30), 45f)), 0f, 1e-6f);
    }

    [Fact]
    public void AnInwardCornerIsToldFromAnOutwardOne()
    {
        var edged = EdgedMesh.Of(Angle(), Crease);
        var corner = new Vector3(0.02f, 0.02f, 0);
        var met = 0;
        for (var t = 0; t < edged.Positions.Length / 9; t++)
        {
            foreach (var w in Spread().Prepend((1, 0, 0)).Prepend((0, 1, 0)).Prepend((0, 0, 1)))
            {
                var p = At(edged, t, w);
                // The two faces that meet in the corner, near it and well away from the caps.
                var fromCorner = Vector3.Distance(p with { Z = 0 }, corner);
                if (MathF.Abs(Normal(edged, t).Z) < 0.5f && MathF.Min(MathF.Abs(p.X - corner.X), MathF.Abs(p.Y - corner.Y)) < 1e-6f && p.X > 0.0199f && p.Y > 0.0199f)
                {
                    met++;
                    Assert.Equal(MathF.Min(fromCorner, EdgedMesh.Reach), MathF.Min(Distance(edged, t, w, outward: false), EdgedMesh.Reach), 1e-6f);
                }
            }
        }

        Assert.True(met >= 6);
        Assert.Equal(EdgedMesh.Reach, Enumerable.Range(0, 12).SelectMany(t => Spread().Select(w =>
            MathF.Min(Distance(EdgedMesh.Of(Cube(), Crease), t, w, outward: false), EdgedMesh.Reach))).Min(), 1e-7f);
    }

    [Fact]
    public void AnEdgeEndsWhereItEndsAlsoOnASideThatGoesOnPastIt()
    {
        // The cap is an L: the lines of the two edges in its inner corner run on across it, but the edges do not.
        var edged = EdgedMesh.Of(Angle(), Crease);
        var outline = AngleOutline;
        var caps = 0;
        for (var t = 0; t < edged.Positions.Length / 9; t++)
        {
            if (MathF.Abs(Normal(edged, t).Z) < 0.5f)
            {
                continue;
            }

            foreach (var w in Spread())
            {
                caps++;
                var p = At(edged, t, w);
                var least = Enumerable.Range(0, outline.Length).Min(i => ToSegment(
                    new Vector2(p.X, p.Y), new(outline[i].X, outline[i].Y), new(outline[(i + 1) % outline.Length].X, outline[(i + 1) % outline.Length].Y)));
                Assert.Equal(MathF.Min(least, EdgedMesh.Reach), MathF.Min(Distance(edged, t, w), EdgedMesh.Reach), 1e-6f);
            }
        }

        Assert.True(caps > 0);
    }

    [Fact]
    public void WhereMoreEdgesMeetThanThereIsRoomForTheNearestAreKept()
    {
        // A plate of twelve sides, 6 mm across: every triangle of its cap has more than four edges within the reach.
        var outline = Profiles.Ellipse(0.006f, 0.006f, 12);
        var edged = EdgedMesh.Of(Extrude.Prism(outline, 0.01f), 25f);
        for (var t = 0; t < edged.Positions.Length / 9; t++)
        {
            Assert.All(Enumerable.Range(0, 4), slot => Assert.NotNull(Beyond(edged, t, slot)));
            if (MathF.Abs(Normal(edged, t).Z) > 0.5f)
            {
                foreach (var w in Spread())
                {
                    var p = At(edged, t, w);
                    var least = Enumerable.Range(0, 12).Min(i => ToSegment(
                        new Vector2(p.X, p.Y), new(outline[i].U, outline[i].V), new(outline[(i + 1) % 12].U, outline[(i + 1) % 12].V)));
                    Assert.InRange(Distance(edged, t, w), least - 1e-6f, least + 0.4f * Millimetre);
                }
            }
        }
    }

    [Fact]
    public void ThePointsAndNormalsAreExactlyTheMeshs()
    {
        foreach (var mesh in CarbineTarget.Build(CarbineFormTests.Recipe(0)).Select(p => p.Mesh))
        {
            var edged = EdgedMesh.Of(mesh, Crease);
            Assert.True(edged.Positions.SequenceEqual(mesh.Indices.SelectMany(i => mesh.Positions.Skip(3 * i).Take(3))));
            Assert.True(edged.Normals.SequenceEqual(mesh.Indices.SelectMany(i => mesh.Normals.Skip(3 * i).Take(3))));
        }
    }

    [Theory]
    [MemberData(nameof(Indexes))]
    public void EveryPartOfTheTargetCarbineKnowsItsEdges(int i)
    {
        foreach (var part in CarbineTarget.Build(CarbineFormTests.Recipe(i)))
        {
            var edged = EdgedMesh.Of(part.Mesh, Crease);
            var corners = part.Mesh.Indices.Length;
            Assert.Equal((corners * 4, corners * 4), (edged.EdgesOneAndTwo.Length, edged.EdgesThreeAndFour.Length));
            Assert.Equal((corners * 4, corners * 4), (edged.HalfLengths.Length, edged.FacesBeyond.Length));
            Assert.All(edged.EdgesOneAndTwo.Concat(edged.EdgesThreeAndFour), v => Assert.InRange(v, -1.01f, 1.01f));
            Assert.All(edged.HalfLengths, v => Assert.InRange(v, 0f, 0.5f));
            Assert.All(edged.FacesBeyond, v => Assert.InRange(MathF.Abs(v), 0f, 1 << 24));
            Assert.All(edged.FacesBeyond, v => Assert.Equal(MathF.Round(v), v, 0f));
            for (var t = 0; t < corners / 3; t++)
            {
                for (var slot = 0; slot < 4; slot++)
                {
                    // A shader may take these from any corner of the triangle.
                    var first = (12 * t) + slot;
                    Assert.True(edged.HalfLengths[first].Equals(edged.HalfLengths[first + 4]) && edged.HalfLengths[first].Equals(edged.HalfLengths[first + 8]));
                    Assert.True(edged.FacesBeyond[first].Equals(edged.FacesBeyond[first + 4]) && edged.FacesBeyond[first].Equals(edged.FacesBeyond[first + 8]));
                }
            }

            Assert.Contains(edged.FacesBeyond, v => v > 0);
        }
    }

    [Theory]
    [MemberData(nameof(Indexes))]
    public void NoSeamShowsBetweenTwoTrianglesOfOneSide(int i)
    {
        var (points, apart) = (0, 0);
        foreach (var part in CarbineTarget.Build(CarbineFormTests.Recipe(i)))
        {
            var edged = EdgedMesh.Of(part.Mesh, Crease);
            foreach (var (one, other) in SoftEdges(edged))
            {
                for (var step = 0; step <= 40; step++)
                {
                    foreach (var outward in new[] { true, false })
                    {
                        // The same point, seen from each of its two triangles; beyond the reach nothing is promised.
                        var here = MathF.Min(Distance(edged, one / 3, OnSide(one, step / 40f), outward), EdgedMesh.Reach);
                        var there = MathF.Min(Distance(edged, other / 3, OnSide(other, 1 - step / 40f), outward), EdgedMesh.Reach);
                        Assert.True(MathF.Abs(here - there) < 0.7f * Millimetre, $"{part.Name}: {here * 1000} mm and {there * 1000} mm at {At(edged, one / 3, OnSide(one, step / 40f))}");
                        // Most of a seam is far from any edge and would always agree.
                        points += MathF.Min(here, there) < EdgedMesh.Reach ? 1 : 0;
                        apart += MathF.Abs(here - there) > 0.05f * Millimetre ? 1 : 0;
                    }
                }
            }
        }

        // It is only where many edges crowd that the two may know different ones: at the most at 0.8 points in a thousand of those near an edge.
        Assert.InRange(apart, 0, points / 1000);
    }

    /// <summary>The very bits for one carbine, so that no change comes unseen. As for its form, only worked out on Linux x64.</summary>
    [Fact]
    public void TheEdgesOfOneCarbineAreTheSameToTheBit()
    {
        var parts = CarbineTarget.Build(CarbineFormTests.Recipe(6)).Select(p => EdgedMesh.Of(p.Mesh, Crease)).ToArray();
        var known = parts.SelectMany(p => p.FacesBeyond.Chunk(12).Select(t => t.Take(4).Count(f => MathF.Abs(f) > 0.5f))).CountBy(n => n).OrderBy(n => n.Key);
        Assert.Equal("0:778 2:268 3:705 4:2245", string.Join(" ", known.Select(n => $"{n.Key}:{n.Value}")));
        static float Snapped(float value) => MathF.Abs(value) < 1e-9f ? 0f : value;
        byte[] bytes =
        [
            .. parts.SelectMany(p => p.EdgesOneAndTwo.Concat(p.EdgesThreeAndFour).Concat(p.HalfLengths).Concat(p.FacesBeyond))
                .SelectMany(v => BitConverter.GetBytes(Snapped(v))),
        ];
        Assert.Equal("646CE03795364E6B816D97EF6AAD74D40D585EF6929F2047E06068DCEA84E028", Convert.ToHexString(SHA256.HashData(bytes)));
    }

    [Fact]
    public void WhatHasNoEdgesToTellIsRefused()
    {
        var cube = Cube();
        Assert.Throws<ArgumentNullException>(() => EdgedMesh.Of(null!, Crease));
        Assert.Throws<ArgumentException>(() => EdgedMesh.Of(cube with { Indices = cube.Indices[3..] }, Crease));
        Assert.Throws<ArgumentOutOfRangeException>(() => EdgedMesh.Of(cube, 0));
        Assert.Throws<ArgumentOutOfRangeException>(() => EdgedMesh.Of(cube, 181));
        Assert.Throws<ArgumentOutOfRangeException>(() => EdgedMesh.Of(cube, float.NaN));
    }

    /// <summary>
    /// The distance to the nearest edge as a shader finds it: in and along interpolated between the corners by these
    /// weights, and the rest taken from the first corner.
    /// </summary>
    private static float Distance(EdgedMesh edged, int triangle, (float A, float B, float C) weights, bool? outward = null)
    {
        var least = EdgedMesh.Far;
        for (var slot = 0; slot < 4; slot++)
        {
            var beyond = edged.FacesBeyond[12 * triangle + slot];
            if (MathF.Abs(beyond) < 0.5f || (outward is { } kind && kind != beyond > 0))
            {
                continue;
            }

            var values = slot < 2 ? edged.EdgesOneAndTwo : edged.EdgesThreeAndFour;
            float Between(int channel)
            {
                var first = 12 * triangle + slot % 2 * 2 + channel;
                return weights.A * values[first] + weights.B * values[first + 4] + weights.C * values[first + 8];
            }

            var past = MathF.Max(MathF.Abs(Between(1)) - edged.HalfLengths[12 * triangle + slot], 0);
            least = MathF.Min(least, new Vector2(Between(0), past).Length());
        }

        return least;
    }

    /// <summary>The normal of the face beyond an edge, unfolded as a shader does it; null when there is no such edge.</summary>
    private static Vector3? Beyond(EdgedMesh edged, int triangle, int slot)
    {
        var number = MathF.Abs(edged.FacesBeyond[12 * triangle + slot]) - 1;
        if (number < 0)
        {
            return null;
        }

        var second = MathF.Floor(number / (EdgedMesh.NormalSteps + 1));
        var first = number - second * (EdgedMesh.NormalSteps + 1);
        var (x, y) = (first / EdgedMesh.NormalSteps * 2 - 1, second / EdgedMesh.NormalSteps * 2 - 1);
        var z = 1 - MathF.Abs(x) - MathF.Abs(y);
        var under = MathF.Max(-z, 0);
        return Vector3.Normalize(new Vector3(x - (x < 0 ? -under : under), y - (y < 0 ? -under : under), z));
    }

    private static Vector3 At(EdgedMesh edged, int triangle, (float A, float B, float C) weights)
    {
        Vector3 Corner(int k) => new(edged.Positions[9 * triangle + 3 * k], edged.Positions[9 * triangle + 3 * k + 1], edged.Positions[9 * triangle + 3 * k + 2]);
        return weights.A * Corner(0) + weights.B * Corner(1) + weights.C * Corner(2);
    }

    private static Vector3 Normal(EdgedMesh edged, int triangle)
    {
        var a = 1000 * At(edged, triangle, (1, 0, 0));
        return Vector3.Normalize(Vector3.Cross(1000 * At(edged, triangle, (0, 1, 0)) - a, 1000 * At(edged, triangle, (0, 0, 1)) - a));
    }

    /// <summary>Weights for points spread over a triangle.</summary>
    private static IEnumerable<(float A, float B, float C)> Spread() =>
        from a in Enumerable.Range(0, 21) from b in Enumerable.Range(0, 21 - a) select (a / 20f, b / 20f, (20 - a - b) / 20f);

    /// <summary>The weights for a point on a side of a triangle, numbered as three to a triangle, so far from its first corner.</summary>
    private static (float A, float B, float C) OnSide(int side, float along) => (side % 3) switch
    {
        0 => (1 - along, along, 0),
        1 => (0, 1 - along, along),
        _ => (along, 0, 1 - along),
    };

    /// <summary>The edges that neither of their two triangles knows as sharp, as a side of each.</summary>
    private static IEnumerable<(int One, int Other)> SoftEdges(EdgedMesh edged)
    {
        var open = new Dictionary<((int, int, int), (int, int, int)), int>();
        for (var side = 0; side < edged.Positions.Length / 3; side++)
        {
            var (from, to) = (Rounded(At(edged, side / 3, OnSide(side, 0))), Rounded(At(edged, side / 3, OnSide(side, 1))));
            if (!open.Remove((to, from), out var other))
            {
                open.Add((from, to), side);
            }
            else if (Distance(edged, side / 3, OnSide(side, 0.5f)) > 1e-6f)
            {
                yield return (side, other);
            }
        }
    }

    private static (int, int, int) Rounded(Vector3 p) => ((int)MathF.Round(p.X * 1e6f), (int)MathF.Round(p.Y * 1e6f), (int)MathF.Round(p.Z * 1e6f));

    private static float ToSegment(Vector2 p, Vector2 a, Vector2 b) =>
        Vector2.Distance(p, a + Math.Clamp(Vector2.Dot(p - a, b - a) / Vector2.DistanceSquared(a, b), 0, 1) * (b - a));

    /// <summary>20 mm each way, round the origin.</summary>
    private static Mesh Cube() => Extrude.Prism([(-0.01f, -0.01f), (0.01f, -0.01f), (0.01f, 0.01f), (-0.01f, 0.01f)], 0.01f);

    private static readonly (float X, float Y)[] AngleOutline =
        [(0, 0), (0.06f, 0), (0.06f, 0.02f), (0.02f, 0.02f), (0.02f, 0.06f), (0, 0.06f)];

    /// <summary>A bar with a section like an L, 40 mm long, every face with its own flat normals.</summary>
    private static Mesh Angle()
    {
        var (positions, normals) = (new List<float>(), new List<float>());
        void Face(Vector3 a, Vector3 b, Vector3 c)
        {
            var n = Vector3.Normalize(Vector3.Cross(1000 * (b - a), 1000 * (c - a)));
            foreach (var p in new[] { a, b, c })
            {
                positions.AddRange([p.X, p.Y, p.Z]);
                normals.AddRange([n.X, n.Y, n.Z]);
            }
        }

        Vector3 Point(int i, float z) => new(AngleOutline[i % 6].X, AngleOutline[i % 6].Y, z);
        for (var i = 0; i < 6; i++)
        {
            Face(Point(i, -0.02f), Point(i + 1, -0.02f), Point(i + 1, 0.02f));
            Face(Point(i, -0.02f), Point(i + 1, 0.02f), Point(i, 0.02f));
        }

        foreach (var (a, b, c) in new[] { (0, 1, 2), (0, 2, 3), (0, 3, 4), (0, 4, 5) })
        {
            Face(Point(a, 0.02f), Point(b, 0.02f), Point(c, 0.02f));
            Face(Point(a, -0.02f), Point(c, -0.02f), Point(b, -0.02f));
        }

        return new Mesh([.. positions], [.. normals], [.. Enumerable.Range(0, positions.Count / 3)]);
    }
}
