using System.Numerics;
using Gametest.Generators;

namespace Gametest.Generators.Tests;

internal static class MeshAssert
{
    public static IEnumerable<Vector3> Positions(Mesh m) => Triples(m.Positions);

    public static IEnumerable<Vector3> Normals(Mesh m) => Triples(m.Normals);

    /// <summary>
    /// Every normal has length one and points away from the mesh's centre. Holds for convex shapes, which are what
    /// the tests use it on.
    /// </summary>
    public static void NormalsAreUnitAndOutward(Mesh m)
    {
        Assert.Equal(m.Positions.Length, m.Normals.Length);
        var points = Positions(m).ToArray();
        var centre = points.Aggregate(Vector3.Zero, (a, p) => a + p) / points.Length;
        foreach (var (p, n) in points.Zip(Normals(m)))
        {
            Assert.Equal(1f, n.Length(), 1e-5f);
            Assert.True(Vector3.Dot(n, p - centre) > 0, $"normal {n} at {p} points inward");
        }
    }

    public static int ZeroAreaTriangles(Mesh m)
    {
        var p = Positions(m).ToArray();
        var count = 0;
        for (var t = 0; t < m.Indices.Length; t += 3)
        {
            var a = p[m.Indices[t]];
            var cross = Vector3.Cross(p[m.Indices[t + 1]] - a, p[m.Indices[t + 2]] - a);
            if (cross.LengthSquared() < 1e-24f)
            {
                count++;
            }
        }

        return count;
    }

    private static IEnumerable<Vector3> Triples(float[] values)
    {
        for (var i = 0; i < values.Length; i += 3)
        {
            yield return new Vector3(values[i], values[i + 1], values[i + 2]);
        }
    }
}
