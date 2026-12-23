using System.Numerics;
using System.Runtime.InteropServices;
using System.Security.Cryptography;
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

    /// <summary>The normals of the vertices at a point: one for each smooth surface that meets there.</summary>
    public static Vector3[] NormalsAt(Mesh m, Vector3 point) =>
        [.. Positions(m).Zip(Normals(m)).Where(v => Vector3.Distance(v.First, point) < 1e-6f).Select(v => v.Second)];

    /// <summary>
    /// Every edge, by the angle in degrees between its two triangles, and at how many of its two ends the triangles
    /// share a vertex, with the two ends. The mesh must be closed.
    /// </summary>
    public static IEnumerable<(double Degrees, int Shared, Vector3 From, Vector3 To)> Edges(Mesh m)
    {
        var p = Positions(m).ToArray();
        var first = new Dictionary<(Vector3, Vector3), (Vector3 Normal, int From, int To)>();
        for (var t = 0; t < m.Indices.Length; t += 3)
        {
            var normal = Vector3.Normalize(Vector3.Cross(
                1000 * (p[m.Indices[t + 1]] - p[m.Indices[t]]), 1000 * (p[m.Indices[t + 2]] - p[m.Indices[t]])));
            for (var k = 0; k < 3; k++)
            {
                var (from, to) = (m.Indices[t + k], m.Indices[t + (k + 1) % 3]);
                if (first.Remove((p[to], p[from]), out var other))
                {
                    var sine = Vector3.Cross(normal, other.Normal).Length();
                    var degrees = Math.Atan2(sine, Vector3.Dot(normal, other.Normal)) * 180 / Math.PI;
                    yield return (degrees, (other.From == to ? 1 : 0) + (other.To == from ? 1 : 0), p[from], p[to]);
                }
                else
                {
                    first.Add((p[from], p[to]), (normal, from, to));
                }
            }
        }

        Assert.Empty(first);
    }

    /// <summary>SHA-256 of the positions, the normals and the indices in turn: the same only for the same mesh, bit for bit.</summary>
    public static string Hash(Mesh m)
    {
        byte[] bytes =
        [
            .. MemoryMarshal.AsBytes(m.Positions.AsSpan()),
            .. MemoryMarshal.AsBytes(m.Normals.AsSpan()),
            .. MemoryMarshal.AsBytes(m.Indices.AsSpan()),
        ];
        return Convert.ToHexString(SHA256.HashData(bytes));
    }

    private static IEnumerable<Vector3> Triples(float[] values)
    {
        for (var i = 0; i < values.Length; i += 3)
        {
            yield return new Vector3(values[i], values[i + 1], values[i + 2]);
        }
    }
}
