using System.Numerics;
using Xunit;

namespace Gametest.Generators.Tests;

/// <summary>The bodies that the outpost is built out of.</summary>
public class OutpostShellTests
{
    /// <summary>
    /// A round corner goes round in steps, and is lit as if it had none: each of its points faces the way the corner does there, between the two lengths that meet, and each length has two such ways. Lit length by length it was splinters.
    /// </summary>
    [Fact]
    public void ARoundCornerIsLitAsOne()
    {
        var shell = new OutpostShell(0, (_, _) => 0);
        shell.Frames(new(0, 1, 0), new(1, 2, 0.02f), 0.1f, 0.03f, OutpostStuff.Hull, 0.3f);
        var mesh = shell.Build().Mesh;
        var rounded = 0;
        for (var i = 0; i < mesh.Indices.Length; i += 3)
        {
            var (a, b, c) = (At(mesh.Positions, mesh.Indices[i]), At(mesh.Positions, mesh.Indices[i + 1]), At(mesh.Positions, mesh.Indices[i + 2]));
            var faces = Vector3.Normalize(Vector3.Cross(b - a, c - a));
            var normals = Enumerable.Range(i, 3).Select(k => At(mesh.Normals, mesh.Indices[k])).ToArray();
            // A corner has five steps, so half of one is nine degrees.
            Assert.All(normals, n => Assert.InRange(Vector3.Dot(n, faces), MathF.Cos(9.1f * MathF.PI / 180), 1.0001f));
            // Between two corners it is straight, and faces one way but for the last bits of a number: a step's two ways are eighteen degrees apart.
            rounded += normals.Any(n => Vector3.Dot(n, normals[0]) < 0.9999f) ? 1 : 0;
        }

        // Four corners of five steps, two triangles for each, on its outer side and on its inner.
        Assert.Equal(4 * 5 * 2 * 2, rounded);
    }

    private static Vector3 At(float[] numbers, int point) => new(numbers[3 * point], numbers[(3 * point) + 1], numbers[(3 * point) + 2]);
}
