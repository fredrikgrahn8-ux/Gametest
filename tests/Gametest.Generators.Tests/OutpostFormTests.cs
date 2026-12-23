using System.Numerics;
using Xunit;

namespace Gametest.Generators.Tests;

/// <summary>The outpost's forms: whole, and nowhere but where the plan has them.</summary>
public class OutpostFormTests
{
    // As the rules' ground is there: it falls some six metres in a hundred, from west to east.
    private static readonly Func<double, double, double> Slope = (x, z) => (-0.055 * x) + (0.3 * Math.Sin(x / 9)) + (0.2 * Math.Cos(z / 7));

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
            Assert.True(turned <= 0.006 * t.Length / 3, $"{piece.Key}: {turned} of {t.Length / 3} triangles are turned inward");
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
        Assert.InRange(triangles[0], 20_000, 260_000);
        Assert.True(triangles[1] < triangles[0] / 2, $"{triangles[1]} of {triangles[0]}");
        Assert.True(triangles[2] < triangles[1] / 2, $"{triangles[2]} of {triangles[1]}");
        Assert.All(Levels, l => Assert.Equal(Levels[0].Pieces.Select(p => p.Key), l.Pieces.Select(p => p.Key)));
    }
}
