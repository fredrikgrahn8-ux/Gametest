using Gametest.Rules.Bodies;
using Godot;

namespace Gametest.Client;

/// <summary>
/// Somebody's hair as it is under a hat: what would be inside the crown is not there, what is just under its edge lies flat, and the rest is as it was: at the temples, over
/// the ears and at the nape it is seen under the brim.
/// </summary>
internal static class HairUnderHat
{
    // How far over the hat's edge hair may still be, so that no gap is seen from below, and how far under it the hat presses it down.
    private const float Over = 0.012f;
    private const float Under = 0.030f;

    // The hair's own colour tells how far out it stands, in this many metres; so much of it is left where it is pressed.
    private const float FarOut = 0.03f;
    private const float Left = 0.2f;

    private static readonly Dictionary<(Mesh, SuitMeasures), ArrayMesh> made = [];

    /// <summary>The same form with less in it, made once.</summary>
    public static ArrayMesh Of(Mesh whole, SuitMeasures hat)
    {
        ArgumentNullException.ThrowIfNull(whole);
        ArgumentNullException.ThrowIfNull(hat);
        if (made.TryGetValue((whole, hat), out var known))
        {
            return known;
        }

        var form = new ArrayMesh();
        for (var surface = 0; surface < whole.GetSurfaceCount(); surface++)
        {
            var arrays = whole.SurfaceGetArrays(surface);
            var points = arrays[(int)Mesh.ArrayType.Vertex].AsVector3Array();
            var normals = arrays[(int)Mesh.ArrayType.Normal].AsVector3Array();
            var colours = arrays[(int)Mesh.ArrayType.Color].AsColorArray();
            var indices = arrays[(int)Mesh.ArrayType.Index].AsInt32Array();
            // The form is told as it is bound: y up, and z forward, where the hat's measures have y backward.
            var above = points.Select(p => p.Y - (float)hat.HatHeight - ((float)hat.HatSlope * (-p.Z - (float)hat.HatBack))).ToArray();
            for (var i = 0; i < points.Length; i++)
            {
                var pressed = Mathf.SmoothStep(-Under, 0, above[i]) * (1 - Left);
                points[i] -= normals[i] * colours[i].R * FarOut * pressed;
            }

            arrays[(int)Mesh.ArrayType.Vertex] = points;
            arrays[(int)Mesh.ArrayType.Index] = indices.Chunk(3).Where(t => t.Any(i => above[i] < Over)).SelectMany(t => t).ToArray();
            form.AddSurfaceFromArrays(Mesh.PrimitiveType.Triangles, arrays);
        }

        return made[(whole, hat)] = form;
    }
}
