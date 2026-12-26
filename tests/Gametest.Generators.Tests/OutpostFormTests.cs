using System.Numerics;
using Xunit;

namespace Gametest.Generators.Tests;

/// <summary>The outpost's forms: whole, and nowhere but where the plan has them.</summary>
public class OutpostFormTests
{
    private static readonly Func<double, double, double> Slope = OutpostSlope.Height;

    private static readonly OutpostForm[] Levels = [.. Enumerable.Range(0, OutpostForm.Levels).Select(l => OutpostForm.Build(Slope, l))];

    public static TheoryData<int> EachLevel => [.. Enumerable.Range(0, OutpostForm.Levels)];

    [Theory]
    [MemberData(nameof(EachLevel))]
    public void EveryTriangleIsSeenFromOutside(int level)
    {
        foreach (var piece in Levels[level].Pieces)
        {
            var (p, n, t) = (piece.Mesh.Mesh.Positions, piece.Mesh.Mesh.Normals, piece.Mesh.Mesh.Indices);
            var (turned, thin) = (0, 0);
            for (var i = 0; i < t.Length; i += 3)
            {
                Vector3 At(float[] of, int k) => new(of[3 * t[i + k]], of[(3 * t[i + k]) + 1], of[(3 * t[i + k]) + 2]);
                var across = Vector3.Cross(At(p, 1) - At(p, 0), At(p, 2) - At(p, 0));
                if (across.Length() < 1e-9f)
                {
                    thin++;
                    continue;
                }

                turned += Vector3.Dot(across, At(n, 0) + At(n, 1) + At(n, 2)) < 0 ? 1 : 0;
            }

            // Where a cloth folds over itself, or a thin pipe bends that has only three sides, a few of them are.
            Assert.True(turned <= 0.01 * t.Length / 3, $"{piece.Key}: {turned} of {t.Length / 3} triangles are turned inward");
            Assert.True(thin < t.Length / 100, $"{piece.Key}: {thin} of {t.Length / 3} triangles are nothing");
        }
    }

    [Theory]
    [MemberData(nameof(EachLevel))]
    public void EveryPointIsANumberAndHasAllThatTheShaderReads(int level)
    {
        foreach (var piece in Levels[level].Pieces)
        {
            var mesh = piece.Mesh;
            var count = mesh.Mesh.Positions.Length / 3;
            Assert.Equal(3 * count, mesh.Mesh.Normals.Length);
            Assert.Equal(3 * count, mesh.Along.Length);
            Assert.Equal(2 * count, mesh.Laid.Length);
            Assert.Equal(2 * count, mesh.Weather.Length);
            Assert.Equal(4 * count, mesh.Traits.Length);
            Assert.All(mesh.Mesh.Positions.Concat(mesh.Mesh.Normals).Concat(mesh.Along).Concat(mesh.Laid).Concat(mesh.Weather), v => Assert.True(float.IsFinite(v), piece.Key));
            for (var i = 0; i < count; i++)
            {
                var (n, a) = (new Vector3(mesh.Mesh.Normals.AsSpan(3 * i, 3)), new Vector3(mesh.Along.AsSpan(3 * i, 3)));
                Assert.InRange(n.Length(), 0.99f, 1.01f);
                Assert.InRange(a.Length(), 0.99f, 1.01f);
                Assert.True(mesh.Traits[4 * i] <= (byte)Enum.GetValues<OutpostStuff>().Max());
            }
        }
    }

    [Fact]
    public void EachLevelIsLessThanHalfOfTheOneBefore()
    {
        int[] triangles = [.. Levels.Select(l => l.Pieces.Sum(p => p.Mesh.Triangles))];
        Assert.InRange(triangles[0], 20_000, 520_000);
        Assert.True(triangles[1] < triangles[0] / 2, $"{triangles[1]} of {triangles[0]}");
        Assert.True(triangles[2] < triangles[1] / 2, $"{triangles[2]} of {triangles[1]}");
        Assert.All(Levels, l => Assert.Equal(Levels[0].Pieces.Select(p => p.Key), l.Pieces.Select(p => p.Key)));
    }

    // Ore has scratched the counter's plate dull, and all else that is worn bright is to stay bright.
    [Fact]
    public void OnlyTheCountersPlateIsBrightAndWornDull()
    {
        var worn = Levels[0].Pieces.SelectMany(p => Enumerable.Range(0, p.Mesh.Traits.Length / 4).Where(i => p.Mesh.Traits[4 * i] == (byte)OutpostStuff.Bright && p.Mesh.Traits[(4 * i) + 2] > 0).Select(i => (p.Key, At: new Vector3(p.Mesh.Mesh.Positions.AsSpan(3 * i, 3))))).ToList();

        Assert.NotEmpty(worn);
        Assert.All(worn, w => Assert.Equal("weigh", w.Key));
        Assert.InRange(worn.Max(w => w.At.X) - worn.Min(w => w.At.X), 3.8f, 3.9f);
        Assert.InRange(worn.Max(w => w.At.Y) - worn.Min(w => w.At.Y), 0.06f, 0.08f);
    }

    // The match's ground is not as flat as a drawing board, and what came up through the plates looked like broken glass.
    [Fact]
    public void TheGroundComesUpThroughNoPlateInTheGate()
    {
        static double Uneven(double x, double z) => (0.1 * Math.Cos((z + 23.7) * 0.6)) + (0.04 * Math.Sin(2 * x));
        var mesh = OutpostForm.Build(Uneven, 0).Pieces.Single(p => p.Key == "gate").Mesh;
        var (p, t) = (mesh.Mesh.Positions, mesh.Mesh.Indices);
        Vector3 At(int k) => new(p.AsSpan(3 * t[k], 3));
        var seen = 0;
        for (var i = 0; i < t.Length; i += 3)
        {
            var (a, b, c) = (At(i), At(i + 1), At(i + 2));
            var across = Vector3.Cross(b - a, c - a);
            var middle = (a + b + c) / 3;
            if (mesh.Traits[4 * t[i]] != (byte)OutpostStuff.Bright || across.Length() < 0.05f || Vector3.Normalize(across).Y < 0.8f || Math.Abs(middle.X - 54) > 1.7f || middle.Y > 1)
            {
                continue;
            }

            seen++;
            foreach (var at in new[] { middle, (a + b) / 2, (b + c) / 2, (c + a) / 2 })
            {
                Assert.True(at.Y > Uneven(at.X, at.Z), $"the ground is {Uneven(at.X, at.Z) - at.Y:0.000} m over the plate at {at}");
            }
        }

        Assert.True(seen >= 8, $"only {seen} plates were seen");
    }
}
