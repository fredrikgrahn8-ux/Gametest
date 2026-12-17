using Gametest.Rules;
using Godot;

namespace Gametest.Client;

/// <summary>
/// The border on the ground for a preset that asks for it: each segment a thin line, 5 cm wide and 1 cm above the
/// ground, in a colour that stands out from the grid. Empty until it is given segments.
/// </summary>
public partial class BorderView : MeshInstance3D
{
    private const float WidthMetres = 0.05f;
    private const float HeightMetres = 0.01f;

    // The grid's lines also lie 1 cm up, and its line at x = 0 runs exactly along the preset's border, so the two
    // fight over the same pixels. The shader keeps the border where it is and only pulls its depth a hair towards the
    // camera (Godot's depth is reversed: larger is nearer), so the border is drawn over the grid where they meet and
    // still behind anything standing on it.
    private const string ShaderCode = """
        shader_type spatial;
        render_mode unshaded, cull_disabled;

        uniform vec3 colour : source_color;

        void vertex() {
            POSITION = PROJECTION_MATRIX * MODELVIEW_MATRIX * vec4(VERTEX, 1.0);
            POSITION.z *= 1.0001;
        }

        void fragment() {
            ALBEDO = colour;
        }
        """;

    private static readonly Color LineColour = new(1f, 0.15f, 0.75f);

    /// <summary>
    /// Replaces whatever was drawn with the given segments (centimetres), each cut to the ground's square of
    /// ±<paramref name="groundHalfMetres"/>: a segment kilometres long is not drawn whole, and past the ground there
    /// is nothing to draw it on.
    /// </summary>
    public void Replace(IReadOnlyList<BorderSegment> borders, float groundHalfMetres)
    {
        var lines = borders
            .Select(b => OnGround(b, groundHalfMetres))
            .OfType<(Vector3 From, Vector3 To)>()
            .ToList();
        if (lines.Count == 0)
        {
            Mesh = null;
            return;
        }

        var material = new ShaderMaterial { Shader = new Shader { Code = ShaderCode } };
        material.SetShaderParameter("colour", LineColour);
        var mesh = new ImmediateMesh();
        mesh.SurfaceBegin(Mesh.PrimitiveType.Triangles, material);
        foreach (var (from, to) in lines)
        {
            var along = to - from;
            var side = new Vector3(-along.Z, 0f, along.X).Normalized() * (WidthMetres / 2f);
            mesh.SurfaceAddVertex(from - side);
            mesh.SurfaceAddVertex(from + side);
            mesh.SurfaceAddVertex(to + side);
            mesh.SurfaceAddVertex(from - side);
            mesh.SurfaceAddVertex(to + side);
            mesh.SurfaceAddVertex(to - side);
        }

        mesh.SurfaceEnd();

        // Far off, 5 cm is less than a pixel and the strip vanishes; a line along its middle keeps one pixel.
        mesh.SurfaceBegin(Mesh.PrimitiveType.Lines, material);
        foreach (var (from, to) in lines)
        {
            mesh.SurfaceAddVertex(from);
            mesh.SurfaceAddVertex(to);
        }

        mesh.SurfaceEnd();
        Mesh = mesh;
    }

    /// <summary>
    /// The part of a segment inside the square of ground, ±<paramref name="half"/> metres around the origin, by
    /// Liang–Barsky; none if it lies outside or has no length.
    /// </summary>
    private static (Vector3 From, Vector3 To)? OnGround(BorderSegment segment, float half)
    {
        var (x1, z1) = (segment.X1Cm / 100f, segment.Z1Cm / 100f);
        var (dx, dz) = ((segment.X2Cm / 100f) - x1, (segment.Z2Cm / 100f) - z1);
        if (dx == 0f && dz == 0f)
        {
            return null;
        }

        var (enter, leave) = (0f, 1f);
        foreach (var (p, q) in new[] { (-dx, x1 + half), (dx, half - x1), (-dz, z1 + half), (dz, half - z1) })
        {
            if (p == 0f)
            {
                if (q < 0f)
                {
                    return null;
                }

                continue;
            }

            var t = q / p;
            if (p < 0f)
            {
                enter = Math.Max(enter, t);
            }
            else
            {
                leave = Math.Min(leave, t);
            }
        }

        if (enter >= leave)
        {
            return null;
        }

        return (new Vector3(x1 + (enter * dx), HeightMetres, z1 + (enter * dz)),
            new Vector3(x1 + (leave * dx), HeightMetres, z1 + (leave * dz)));
    }
}
