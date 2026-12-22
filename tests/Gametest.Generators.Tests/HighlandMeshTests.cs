namespace Gametest.Generators.Tests;

public class HighlandMeshTests
{
    private static readonly HighlandGround Ground = new(HighlandGround.TrialSeed);
    private static readonly HighlandMesh Mesh = new(Ground);

    private static (double X, double Y, double Z) Point(Mesh mesh, int index) =>
        (mesh.Positions[3 * index], mesh.Positions[(3 * index) + 1], mesh.Positions[(3 * index) + 2]);

    [Fact]
    public void ItIsLightEnoughToDraw()
    {
        var triangles = Mesh.Patches.Sum(p => p.Mesh.Indices.Length / 3);
        Assert.InRange(triangles, 50_000, 90_000);
        Assert.InRange(Mesh.Patches.Where(p => !p.IsFar).Sum(p => p.Mesh.Indices.Length / 3), 25_000, 60_000);
        Assert.All(Mesh.Patches, p => Assert.Equal(p.Mesh.Positions.Length / 3 * 4, p.Traits.Length));
    }

    [Fact]
    public void EveryTriangleFacesUp() => Assert.All(Mesh.Patches, p =>
    {
        for (var t = 0; t < p.Mesh.Indices.Length; t += 3)
        {
            var (a, b, c) = (Point(p.Mesh, p.Mesh.Indices[t]), Point(p.Mesh, p.Mesh.Indices[t + 1]), Point(p.Mesh, p.Mesh.Indices[t + 2]));
            // The height of the cross product of two of its sides.
            Assert.True(((b.Z - a.Z) * (c.X - a.X)) - ((b.X - a.X) * (c.Z - a.Z)) > 0);
        }
    });

    [Fact]
    public void ThereIsNoGapAnywhere()
    {
        // Each side of a triangle is another's too, turned round, except along the outer end.
        var sides = new Dictionary<((int, int), (int, int)), int>();
        foreach (var patch in Mesh.Patches)
        {
            for (var t = 0; t < patch.Mesh.Indices.Length; t += 3)
            {
                var corners = Enumerable.Range(0, 3).Select(i => Point(patch.Mesh, patch.Mesh.Indices[t + i])).Select(p => ((int)Math.Round(p.X * 500), (int)Math.Round(p.Z * 500))).ToArray();
                for (var i = 0; i < 3; i++)
                {
                    var (from, to) = (corners[i], corners[(i + 1) % 3]);
                    sides[(from, to)] = sides.GetValueOrDefault((from, to)) + 1;
                }
            }
        }

        var open = sides.Keys.Where(s => !sides.ContainsKey((s.Item2, s.Item1))).ToArray();
        Assert.All(open, s => Assert.True(Math.Sqrt(Math.Pow(s.Item1.Item1 / 500.0, 2) + Math.Pow(s.Item1.Item2 / 500.0, 2)) > HighlandGround.EndMetres - 5));
        Assert.All(sides.Values, n => Assert.Equal(1, n));
    }

    [Fact]
    public void WhatIsDrawnIsTheGroundWithinAHandsBreadth()
    {
        for (var i = 0; i <= 200; i++)
        {
            var (x, z) = HighlandPath.At(i / 200.0);
            Assert.InRange(Mesh.Drawn(x, z).Height - Ground.Height(x, z), -0.05, 0.05);
        }

        Assert.InRange(Mesh.Drawn(0.3, -0.2).Height, -0.001f, 0.001f);
        Assert.InRange(Mesh.Drawn(0, 0).RiseX, -0.001f, 0.001f);
    }

    [Fact]
    public void AVertexOfTheMeshLiesOnTheDrawnGround() => Assert.All(Mesh.Patches.Take(3), p =>
    {
        for (var i = 0; i < p.Mesh.Positions.Length / 3; i += 37)
        {
            var (x, y, z) = Point(p.Mesh, i);
            Assert.InRange(Mesh.Drawn(x, z).Height - y, -0.002, 0.002);
        }
    });

    [Fact]
    public void ItIsGivenUpWhenNobodyWantsIt()
    {
        using var source = new CancellationTokenSource();
        source.Cancel();
        Assert.ThrowsAny<OperationCanceledException>(() => new HighlandMesh(Ground, source.Token));
    }
}
