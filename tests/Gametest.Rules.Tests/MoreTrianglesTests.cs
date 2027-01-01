using System.Numerics;
using System.Text.Json;
using Gametest.Rules.Bodies;

namespace Gametest.Rules.Tests;

/// <summary>A form with more triangles than it was made with, for measuring what they cost: everything else of it is as it was.</summary>
public class MoreTrianglesTests
{
    // The sleeve: an arm's length and width, with its elbow in the middle.
    private const float Long = 0.6f;
    private const float Radius = 0.05f;
    private const int Rings = 30;
    private const int Around = 16;

    [Fact]
    public void ItGivesAsManyAsAskedOrOneLess()
    {
        // A box is closed, so each halving gives two more; a sleeve has open ends, where one more can be had.
        for (var asked = 12; asked <= 200; asked++)
        {
            Assert.InRange(Count(MoreTriangles.Of(Box(), asked)), asked - 1, asked);
        }

        foreach (var asked in (int[])[960, 961, 1177, 1440, 3000])
        {
            Assert.Equal(asked, Count(MoreTriangles.Of(Sleeve(), asked)));
        }
    }

    [Fact]
    public void FewerThanThereAreCannotBeHad() => Assert.Throws<ArgumentOutOfRangeException>(() => MoreTriangles.Of(Box(), 11));

    [Fact]
    public void WithAnotherNumberOfBonesForAPointNothingIsMade() => Assert.Throws<ArgumentException>(() => MoreTriangles.Of(Box() with { Bones = new int[24 * 8] }, 20));

    [Fact]
    public void WithAsManyAsThereAreItIsTheSame()
    {
        var (before, after) = (Sleeve(), MoreTriangles.Of(Sleeve(), 960));

        Assert.Equal(before.At, after.At);
        Assert.Equal(before.Triangles, after.Triangles);
        Assert.Equal(before.Holds, after.Holds);
    }

    [Fact]
    public void TheSameFormGivesTheSameEachTime()
    {
        // In a box all sides are as long, so it is all ties.
        var (one, other) = (MoreTriangles.Of(Box(), 77), MoreTriangles.Of(Box(), 77));

        Assert.Equal(one.At, other.At);
        Assert.Equal(one.Triangles, other.Triangles);
    }

    [Fact]
    public void TheLongestEdgeIsHalvedFirst()
    {
        var after = MoreTriangles.Of(Sleeve(), 1440);

        // The slanted edges are the longest, one for two triangles: with half as many triangles more half of them are left, and none of their halves is halved again. Each gives two halves and two edges across, and where the corners are square these are as long as the halves.
        var longest = Edges(Sleeve()).Max(e => e.Length);
        Assert.Equal(480, Edges(Sleeve()).Count(e => e.Length > longest * 0.99f));
        Assert.Equal(240, Edges(after).Count(e => e.Length > longest * 0.99f));
        Assert.Equal(960, Edges(after).Count(e => Math.Abs(e.Length - (longest / 2)) < 1e-5f));
    }

    [Fact]
    public void TheSurfaceIsWhereItWas()
    {
        var (before, after) = (Sleeve(), MoreTriangles.Of(Sleeve(), 3000));

        Assert.Equal(3000, Count(after));
        Assert.All(after.At, point => Assert.InRange(Where(before, point).Away, 0, 1e-5f));
        Assert.Equal(1, Area(after) / Area(before), 1e-4);
        // And it is turned the same way: no triangle looks inwards.
        Assert.All(Corners(after), t => Assert.True(Vector3.Dot(Vector3.Cross(t.B - t.A, t.C - t.A), new Vector3(t.A.X + t.B.X + t.C.X, 0, t.A.Z + t.B.Z + t.C.Z)) > 0));
    }

    [Fact]
    public void BentByItsBonesTheMiddleFollowsItsNeighbours()
    {
        var (before, after) = (Sleeve(), MoreTriangles.Of(Sleeve(), 3000));
        Assert.Equal(3000, Count(after));
        var (bentBefore, bentAfter) = (Bent(before), Bent(after));

        for (var i = before.At.Length; i < after.At.Length; i++)
        {
            var (_, t, share) = Where(before, after.At[i]);
            var expected = (bentBefore[before.Triangles[t]] * share.X) + (bentBefore[before.Triangles[t + 1]] * share.Y) + (bentBefore[before.Triangles[t + 2]] * share.Z);
            Assert.InRange(Vector3.Distance(expected, bentAfter[i]), 0, 0.002f);
        }
    }

    [Fact]
    public void EachPointIsWhollyHeld()
    {
        var after = MoreTriangles.Of(Sleeve(), 3000);

        Assert.Equal(3000, Count(after));
        Assert.Equal(after.At.Length * 4, after.Bones.Length);
        Assert.All(after.Holds.Chunk(4), holds => Assert.Equal(1, holds.Sum(), 1e-5f));
    }

    [Fact]
    public void OfEightBonesTheFourStrongestHold()
    {
        var form = Pair() with
        {
            Bones = [0, 1, 2, 3, 4, 5, 6, 7, 0, 0, 0, 0, 7, 6, 5, 4, 3, 2, 1, 0, 0, 0, 0, 0],
            Holds = [0.4f, 0.3f, 0.2f, 0.1f, 0.37f, 0.33f, 0.17f, 0.13f, 1, 0, 0, 0, 0.13f, 0.17f, 0.33f, 0.37f, 0.1f, 0.2f, 0.3f, 0.4f, 1, 0, 0, 0],
        };

        var after = MoreTriangles.Of(form, 4);

        // Both sides of the seam, though they name their bones in another order.
        foreach (var point in (int[])[6, 7])
        {
            Assert.Equal([0, 4, 5, 1], after.Bones[(point * 4)..((point * 4) + 4)]);
            Assert.Equal([0.2 / 0.7, 0.185 / 0.7, 0.165 / 0.7, 0.15 / 0.7], after.Holds[(point * 4)..((point * 4) + 4)].Select(h => (double)h), (a, b) => Math.Abs(a - b) < 1e-5);
        }
    }

    [Fact]
    public void AMiddlePointHasTheMeanOfEverything()
    {
        var after = MoreTriangles.Of(Pair(), 4);

        Assert.Equal(new Vector3(0.5f, 0.5f, 0), after.At[6]);
        Assert.Equal(1, after.Normals[6].Length(), 1e-5f);
        Assert.Equal(Vector3.Normalize(new Vector3(1, 0, 1)).X, after.Normals[6].X, 1e-5f);
        Assert.Equal(new Vector2(0.25f, 0.5f), after.Uvs[6]);
        Assert.Equal(new Vector4(0.5f, 0, 0.5f, 1), after.Colours[6]);
        Assert.Equal(-1, after.Tangents[6].W);
        Assert.Equal(1, new Vector3(after.Tangents[6].X, after.Tangents[6].Y, after.Tangents[6].Z).Length(), 1e-5f);
        // The other side of the seam keeps its own.
        Assert.Equal(after.At[6], after.At[7]);
        Assert.Equal(new Vector2(0.75f, 0.5f), after.Uvs[7]);
    }

    [Fact]
    public void WhatTheFormDoesNotHaveIsNotMade()
    {
        var after = MoreTriangles.Of(Pair() with { Tangents = [], Colours = [], Normals = [], Uvs = [] }, 4);

        Assert.Equal(8, after.At.Length);
        Assert.Empty(after.Tangents);
        Assert.Empty(after.Colours);
        Assert.Empty(after.Normals);
        Assert.Empty(after.Uvs);
    }

    [Fact]
    public void ItsShapesAreCarried()
    {
        var before = Sleeve();
        before = before with { Shapes = [[.. before.At.Select(p => p * 1.1f)], [.. before.At.Select(p => new Vector3(MathF.Sin(40 * p.Y), p.X * p.Y, MathF.Cos(30 * p.Z)))]] };

        var after = MoreTriangles.Of(before, 3000);

        Assert.Equal(3000, Count(after));
        Assert.Equal(2, after.Shapes.Count);
        for (var s = 0; s < 2; s++)
        {
            Assert.Equal(after.At.Length, after.Shapes[s].Length);
            for (var i = 0; i < after.At.Length; i++)
            {
                var (_, t, share) = Where(before, after.At[i]);
                var expected = (before.Shapes[s][before.Triangles[t]] * share.X) + (before.Shapes[s][before.Triangles[t + 1]] * share.Y) + (before.Shapes[s][before.Triangles[t + 2]] * share.Z);
                Assert.InRange(Vector3.Distance(expected, after.Shapes[s][i]), 0, 1e-4f);
            }
        }
    }

    [Fact]
    public void NoHoleOpensAtASeam()
    {
        // The box's every side is a seam, and the sleeve has one along it.
        foreach (var asked in (int[])[13, 14, 20, 31, 48, 100, 777])
        {
            Assert.Empty(Open(MoreTriangles.Of(Box(), asked)));
        }

        foreach (var asked in (int[])[1441, 1920, 3001])
        {
            var after = MoreTriangles.Of(Sleeve(), asked);
            var open = Open(after);
            Assert.Equal(asked, Count(after));
            Assert.Equal(Open(Sleeve()).Sum(e => e.Length), open.Sum(e => e.Length), 1e-4f);
        }
    }

    [Fact]
    public void WhenTheLongestEdgeIsASeamBothItsSidesAreHalvedInTheSamePlace()
    {
        var after = MoreTriangles.Of(Pair(), 4);

        Assert.Equal(4, Count(after));
        Assert.Equal(8, after.At.Length);
        Assert.Equal(after.At[6], after.At[7]);
        Assert.Equal(4, Open(after).Count);
        // And never only one of them: with one triangle more another edge is taken.
        Assert.Equal(5, Open(MoreTriangles.Of(Pair(), 3)).Count);
    }

    [Fact]
    public void ATriangleWithTwoCornersInTheSamePlaceIsNoHindrance()
    {
        var box = Box();
        var form = box with { Triangles = [0, 1, 1, .. box.Triangles, 1, 0, 1, 1, 1, 0] };

        var after = MoreTriangles.Of(form, 100);

        Assert.InRange(Count(after), 99, 100);
        Assert.Equal(1, Area(after) / Area(box), 1e-4);
    }

    [Theory]
    [InlineData("man_heavy", "LegGuards")]
    [InlineData("man_hunter", "ChestPlate")]
    [InlineData("woman_light", "Whole")]
    [InlineData("woman_coat", "ChestPlate")]
    [InlineData("woman_hunter", "Hair")]
    public void OnWhatIsWornInTheMatchNoHoleOpensEither(string suit, string part)
    {
        var before = Worn(suit, part);
        var asked = Count(before) * 3 / 2;

        var after = MoreTriangles.Of(before, asked);

        Assert.InRange(Count(after), asked - 1, asked);
        Assert.Equal(1, Area(after) / Area(before), 1e-4);
        Assert.Equal(1, Open(after).Sum(e => e.Length) / Open(before).Sum(e => e.Length), 1e-4);
        Assert.All(after.Holds.Chunk(4), holds => Assert.Equal(1, holds.Sum(), 1e-3f));
    }

    [Theory]
    [InlineData("man_heavy", "LegGuards")]
    [InlineData("man_hunter", "ChestPlate")]
    [InlineData("woman_light", "Whole")]
    [InlineData("woman_hunter", "Hair")]
    public void NeighboursAreDrawnTogetherAsInTheFormItIsMadeFrom(string suit, string part)
    {
        var before = Worn(suit, part);

        foreach (var more in (double[])[1.25, 1.5, 2])
        {
            var after = MoreTriangles.Of(before, (int)(Count(before) * more));
            Assert.InRange(PointsWorkedOut(after) / Count(after), 0, PointsWorkedOut(before) / Count(before));
        }
    }

    /// <summary>How many times a card works out a point when it remembers the last 16. With the same triangles in another order it has more or less to do, and then it is not the number of triangles that is measured.</summary>
    private static double PointsWorkedOut(SkinnedForm form)
    {
        var (remembered, times) = (new Queue<int>(), 0);
        foreach (var point in form.Triangles)
        {
            if (!remembered.Contains(point))
            {
                times++;
                remembered.Enqueue(point);
                if (remembered.Count > 16)
                {
                    remembered.Dequeue();
                }
            }
        }

        return times;
    }

    [Fact]
    public void WhatIsSharedOutIsAllOfItAndNobodyGetsLess()
    {
        int[] have = [1131, 1133, 5293, 3649, 1, 0, 57];

        foreach (var all in (int[])[11_264, 11_265, 12_250, 15_000, 18_000])
        {
            var shares = MoreTriangles.Share(have, all);
            Assert.Equal(all, shares.Sum());
            Assert.All(shares.Zip(have), s => Assert.InRange(s.First, Math.Max(s.Second, (s.Second * (double)all / 11_264) - 1), (s.Second * (double)all / 11_264) + 1));
        }

        Assert.Throws<ArgumentOutOfRangeException>(() => MoreTriangles.Share(have, 11_263));
    }

    [Fact]
    public void InAnotherOrderItIsTheSameForm()
    {
        var sleeve = Sleeve();
        var before = MoreTriangles.Of(sleeve with { Shapes = [[.. sleeve.At.Select(p => 2 * p)], sleeve.Normals] }, 1200);
        // The last triangle first, and one point that none has.
        var loose = before with { At = [.. before.At, Vector3.One], Normals = [.. before.Normals, Vector3.One], Uvs = [.. before.Uvs, Vector2.One], Bones = [.. before.Bones, 1, 1, 1, 1], Holds = [.. before.Holds, 1, 0, 0, 0], Shapes = [.. before.Shapes.Select(s => (Vector3[])[.. s, Vector3.One])] };
        int[] turned = [.. before.Triangles.Chunk(3).Reverse().SelectMany(t => t)];

        var after = MoreTriangles.InOrder(loose, turned);

        Assert.Equal(turned.Distinct().Count(), after.At.Length);
        // Each new point is asked for when all before it have been.
        Assert.Equal(Enumerable.Range(0, after.At.Length), after.Triangles.Distinct());
        for (var corner = 0; corner < turned.Length; corner++)
        {
            var (was, now) = (turned[corner], after.Triangles[corner]);
            Assert.Equal(before.At[was], after.At[now]);
            Assert.Equal(before.Normals[was], after.Normals[now]);
            Assert.Equal(before.Uvs[was], after.Uvs[now]);
            Assert.Equal(before.Bones[(was * 4)..((was * 4) + 4)], after.Bones[(now * 4)..((now * 4) + 4)]);
            Assert.Equal(before.Holds[(was * 4)..((was * 4) + 4)], after.Holds[(now * 4)..((now * 4) + 4)]);
            Assert.All(before.Shapes.Zip(after.Shapes), s => Assert.Equal(s.First[was], s.Second[now]));
        }
    }

    private static int Count(SkinnedForm form) => form.Triangles.Length / 3;

    private static IEnumerable<(Vector3 A, Vector3 B, Vector3 C)> Corners(SkinnedForm form) => form.Triangles.Chunk(3).Select(t => (form.At[t[0]], form.At[t[1]], form.At[t[2]]));

    private static double Area(SkinnedForm form) => Corners(form).Sum(t => Vector3.Cross(t.B - t.A, t.C - t.A).Length() / 2.0);

    /// <summary>Every edge once, with the number of triangles on it. What is in the same place is the same point, whatever else it has.</summary>
    private static List<(float Length, int Triangles)> Edges(SkinnedForm form)
    {
        var places = new Dictionary<Vector3, int>();
        var at = form.At.Select(p => places.TryGetValue(p, out var place) ? place : places[p] = places.Count).ToArray();
        return [.. form.Triangles.Chunk(3).SelectMany(t => new[] { (t[0], t[1]), (t[1], t[2]), (t[2], t[0]) })
            .GroupBy(e => (Math.Min(at[e.Item1], at[e.Item2]), Math.Max(at[e.Item1], at[e.Item2])))
            .Select(g => (Vector3.Distance(form.At[g.First().Item1], form.At[g.First().Item2]), g.Count()))];
    }

    /// <summary>The edges with a triangle on one side only. Where only one side of a seam is halved there are three of them.</summary>
    private static List<(float Length, int Triangles)> Open(SkinnedForm form) => [.. Edges(form).Where(e => e.Triangles == 1)];

    /// <summary>The triangle that a point lies on, where in its list it begins, and how much of each corner the point is.</summary>
    private static (float Away, int Triangle, Vector3 Share) Where(SkinnedForm form, Vector3 point)
    {
        var (away, triangle, share) = (float.PositiveInfinity, -1, Vector3.Zero);
        for (var t = 0; t < form.Triangles.Length; t += 3)
        {
            var (a, b, c) = (form.At[form.Triangles[t]], form.At[form.Triangles[t + 1]], form.At[form.Triangles[t + 2]]);
            var normal = Vector3.Cross(b - a, c - a);
            var y = Vector3.Dot(Vector3.Cross(point - a, c - a), normal) / normal.LengthSquared();
            var z = Vector3.Dot(Vector3.Cross(b - a, point - a), normal) / normal.LengthSquared();
            var within = new Vector3(Math.Clamp(1 - y - z, 0, 1), Math.Clamp(y, 0, 1), Math.Clamp(z, 0, 1));
            within /= within.X + within.Y + within.Z;
            var distance = Vector3.Distance(point, (a * within.X) + (b * within.Y) + (c * within.Z));
            if (distance < away)
            {
                (away, triangle, share) = (distance, t, within);
            }
        }

        return (away, triangle, share);
    }

    /// <summary>The sleeve's points when the lower bone is bent 90 degrees at the elbow.</summary>
    private static Vector3[] Bent(SkinnedForm form)
    {
        var elbow = new Vector3(0, Long / 2, 0);
        var turn = Quaternion.CreateFromAxisAngle(Vector3.UnitX, MathF.PI / 2);
        return [.. form.At.Select((p, i) =>
        {
            var turned = elbow + Vector3.Transform(p - elbow, turn);
            return Enumerable.Range(i * 4, 4).Aggregate(Vector3.Zero, (sum, k) => sum + (form.Holds[k] * (form.Bones[k] == 1 ? turned : p)));
        })];
    }

    /// <summary>A sleeve with a seam along it, where its picture begins and ends. The two bones share the 10 cm round the elbow.</summary>
    private static SkinnedForm Sleeve()
    {
        var (at, uvs, triangles) = (new List<Vector3>(), new List<Vector2>(), new List<int>());
        for (var ring = 0; ring <= Rings; ring++)
        {
            for (var i = 0; i <= Around; i++)
            {
                var (sin, cos) = MathF.SinCos(MathF.Tau * (i % Around) / Around);
                at.Add(new Vector3(Radius * cos, Long * ring / Rings, Radius * sin));
                uvs.Add(new Vector2((float)i / Around, (float)ring / Rings));
                if (ring < Rings && i < Around)
                {
                    var a = (ring * (Around + 1)) + i;
                    triangles.AddRange([a, a + Around + 1, a + 1, a + 1, a + Around + 1, a + Around + 2]);
                }
            }
        }

        var lower = at.Select(p => Math.Clamp((p.Y - (Long / 2) + 0.05f) / 0.1f, 0, 1)).ToArray();
        return new SkinnedForm(
            [.. at],
            [.. at.Select(p => Vector3.Normalize(p with { Y = 0 }))],
            [.. at.Select(_ => new Vector4(0, 1, 0, 1))],
            [.. uvs],
            [.. at.Select(_ => Vector4.One)],
            [.. at.SelectMany(_ => Enumerable.Range(0, 4).Select(k => k % 2))],
            [.. lower.SelectMany(h => new[] { 1 - h, h, 0, 0 })],
            [.. triangles],
            []);
    }

    /// <summary>A box of 12 triangles whose six sides have points of their own, so that every edge of it is a seam.</summary>
    private static SkinnedForm Box()
    {
        var (at, normals, triangles) = (new List<Vector3>(), new List<Vector3>(), new List<int>());
        foreach (var n in (Vector3[])[Vector3.UnitX, -Vector3.UnitX, Vector3.UnitY, -Vector3.UnitY, Vector3.UnitZ, -Vector3.UnitZ])
        {
            var u = new Vector3(n.Y, n.Z, n.X);
            var v = Vector3.Cross(n, u);
            var first = at.Count;
            at.AddRange([n - u - v, n + u - v, n + u + v, n - u + v]);
            normals.AddRange([n, n, n, n]);
            triangles.AddRange([first, first + 1, first + 2, first, first + 2, first + 3]);
        }

        return new SkinnedForm([.. at], [.. normals], [], new Vector2[24], [], new int[24 * 4], [.. at.SelectMany(_ => new[] { 1f, 0, 0, 0 })], [.. triangles], []);
    }

    /// <summary>Two triangles on either side of a seam, which is the longest edge of both, and which they go along in opposite ways.</summary>
    private static SkinnedForm Pair() => new(
        [new(1, 0, 0), new(0, 1, 0), new(0, 0, 0), new(0, 1, 0), new(1, 0, 0), new(1, 1, 0)],
        [Vector3.UnitX, Vector3.UnitZ, Vector3.UnitZ, Vector3.UnitY, Vector3.UnitY, Vector3.UnitY],
        [new(1, 0, 0, -1), new(0, 1, 0, -1), new(1, 0, 0, -1), new(1, 0, 0, 1), new(1, 0, 0, 1), new(1, 0, 0, 1)],
        [new(0.5f, 0), new(0, 1), new(0, 0), new(0.5f, 1), new(1, 0), new(1, 1)],
        [new(1, 0, 0, 1), new(0, 0, 1, 1), Vector4.One, Vector4.One, Vector4.One, Vector4.One],
        new int[6 * 4],
        [1, 0, 0, 0, 1, 0, 0, 0, 1, 0, 0, 0, 1, 0, 0, 0, 1, 0, 0, 0, 1, 0, 0, 0],
        [0, 1, 2, 3, 4, 5],
        []);

    /// <summary>One part of a suit as the match has it near by, without the shapes that it has beside its own.</summary>
    private static SkinnedForm Worn(string suit, string part)
    {
        var file = File.ReadAllBytes(RepoFile($"client/suits/{suit}.glb"));
        var told = BitConverter.ToInt32(file, 12);
        using var read = JsonDocument.Parse(file.AsMemory(20, told));
        var root = read.RootElement;
        var mesh = root.GetProperty("nodes").EnumerateArray().Single(n => n.GetProperty("name").GetString() == part).GetProperty("mesh").GetInt32();
        var form = root.GetProperty("meshes")[mesh].GetProperty("primitives")[0];

        // Laid close, as the tools do.
        float[] Numbers(JsonElement which, int each)
        {
            var accessor = root.GetProperty("accessors")[which.GetInt32()];
            var from = 28 + told + root.GetProperty("bufferViews")[accessor.GetProperty("bufferView").GetInt32()].GetProperty("byteOffset").GetInt32();
            return [.. Enumerable.Range(0, accessor.GetProperty("count").GetInt32() * each).Select(i => accessor.GetProperty("componentType").GetInt32() switch
            {
                5121 => file[from + i],
                5123 => BitConverter.ToUInt16(file, from + (2 * i)),
                5125 => BitConverter.ToUInt32(file, from + (4 * i)),
                _ => BitConverter.ToSingle(file, from + (4 * i)),
            })];
        }

        Vector3[] Points(JsonElement which) => [.. Numbers(which, 3).Chunk(3).Select(p => new Vector3(p[0], p[1], p[2]))];

        var of = form.GetProperty("attributes");
        return new SkinnedForm(
            Points(of.GetProperty("POSITION")),
            Points(of.GetProperty("NORMAL")),
            [],
            [.. Numbers(of.GetProperty("TEXCOORD_0"), 2).Chunk(2).Select(p => new Vector2(p[0], p[1]))],
            [],
            [.. Numbers(of.GetProperty("JOINTS_0"), 4).Select(b => (int)b)],
            Numbers(of.GetProperty("WEIGHTS_0"), 4),
            [.. Numbers(form.GetProperty("indices"), 1).Select(i => (int)i)],
            []);
    }

    private static string RepoFile(string path)
    {
        var folder = new DirectoryInfo(AppContext.BaseDirectory);
        while (folder is not null && !File.Exists(Path.Combine(folder.FullName, "Gametest.slnx")))
        {
            folder = folder.Parent;
        }

        return Path.Combine(folder!.FullName, path);
    }
}
