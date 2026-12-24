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

    /// <summary>The longest piece of a border laid on the ground, in metres: under the drawn ground's 2.3 m spacing.</summary>
    public const float PieceMetres = 2f;

    // The grid's lines also lie 1 cm up, and its line at x = 0 runs exactly along the preset's border, so the two
    // fight over the same pixels. The shader keeps the border where it is and only pulls its depth a hair towards the
    // camera (Godot's depth is reversed: larger is nearer), so the border is drawn over the grid where they meet and
    // still behind anything standing on it.
    private const string ShaderCode = """
        shader_type spatial;
        render_mode unshaded, cull_disabled;

        uniform vec3 colour : source_color;

        // How much light there is on it, 0 to 1.
        uniform float light = 1.0;

        // How high the grass is that is not to hide it, in metres.
        uniform float over = 0.0;

        void vertex() {
            POSITION = PROJECTION_MATRIX * MODELVIEW_MATRIX * vec4(VERTEX, 1.0);
            if (over > 0.0) {
                vec4 there = MODELVIEW_MATRIX * vec4(VERTEX, 1.0);
                vec4 nearer = PROJECTION_MATRIX * vec4(there.xyz * max(1.0 - over / max(length(there.xyz), 0.01), 0.3), 1.0);
                POSITION.z = nearer.z / nearer.w * POSITION.w;
            }
            POSITION.z *= 1.0001;
        }

        void fragment() {
            ALBEDO = colour * light;
        }
        """;

    // The same line where it is a mark on wild ground: strong underfoot and gone some way off, so that it never lies as a white thread round the horizon.
    // It is paint there and has no light of its own: under a lamp it is as bright as what it is painted on, and in the dusk it is as dim.
    private const string NearCode = """
            ALBEDO = 0.5 * colour;
            ROUGHNESS = 0.95;
            SPECULAR = 0.1;
            NORMAL = normalize((VIEW_MATRIX * vec4(0.0, 1.0, 0.0, 0.0)).xyz);
            ALPHA = 0.55 * (1.0 - smoothstep(6.0, 22.0, length(VERTEX)));
        """;

    private float over;
    private float light = 1;
    private bool isNear;

    /// <summary>The line's colour; set before the first <see cref="Replace"/>.</summary>
    public Color Colour { get; init; } = new(1f, 0.15f, 0.75f);

    /// <summary>The line is seen past grass that is this high, in metres; 0 where nothing grows.</summary>
    internal void SeeOver(float metres)
    {
        over = metres;
        Tell("over", over);
    }

    /// <summary>The line is lit by so much, 0 to 1: a painted line in the dusk is no lamp. A mark on wild ground has the light that falls on it instead.</summary>
    internal void Light(float share)
    {
        light = share;
        Tell("light", light);
    }

    /// <summary>Whether the line is only seen near by: a mark on wild ground, and not a line drawn over the land.</summary>
    internal void OnlyNear(bool near)
    {
        if (isNear == near)
        {
            return;
        }

        isNear = near;
        if (Mesh is ImmediateMesh line && line.GetSurfaceCount() > 0)
        {
            ((ShaderMaterial)line.SurfaceGetMaterial(0)).Shader = Form();
        }
    }

    /// <summary>
    /// Replaces whatever was drawn with the given segments (centimetres), each cut to the square of
    /// ±<paramref name="groundHalfMetres"/>: a segment kilometres long is not drawn whole. With
    /// <paramref name="onGround"/>, which gives the drawn point on the ground of a world point (x, z) in metres, each
    /// segment is laid on the ground in pieces of at most <see cref="PieceMetres"/>, lifted by 1 cm; without, it lies
    /// flat, 1 cm up.
    /// </summary>
    public void Replace(IReadOnlyList<BorderSegment> borders, float groundHalfMetres, Func<float, float, Vector3>? onGround = null)
    {
        var lines = borders
            .Select(b => OnGround(b, groundHalfMetres))
            .OfType<(Vector3 From, Vector3 To)>()
            .SelectMany(line => onGround is null ? [line] : Laid(line.From, line.To, onGround))
            .ToList();
        if (lines.Count == 0)
        {
            Mesh = null;
            return;
        }

        var material = new ShaderMaterial { Shader = Form() };
        material.SetShaderParameter("colour", Colour);
        material.SetShaderParameter("over", over);
        material.SetShaderParameter("light", light);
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

    private Shader Form() => new() { Code = isNear
        ? ShaderCode.Replace("    ALBEDO = colour * light;", NearCode, StringComparison.Ordinal).Replace("render_mode unshaded, ", "render_mode ", StringComparison.Ordinal)
        : ShaderCode };

    private void Tell(string what, float value)
    {
        if (Mesh is ImmediateMesh line && line.GetSurfaceCount() > 0)
        {
            ((ShaderMaterial)line.SurfaceGetMaterial(0)).SetShaderParameter(what, value);
        }
    }

    /// <summary>A flat line from <paramref name="from"/> to <paramref name="to"/> cut into pieces laid on the ground.</summary>
    private static IEnumerable<(Vector3 From, Vector3 To)> Laid(Vector3 from, Vector3 to, Func<float, float, Vector3> onGround)
    {
        var pieces = Math.Max(1, (int)Math.Ceiling(from.DistanceTo(to) / PieceMetres));
        var lift = Vector3.Up * HeightMetres;
        var previous = onGround(from.X, from.Z) + lift;
        for (var k = 1; k <= pieces; k++)
        {
            var at = from.Lerp(to, k / (float)pieces);
            var next = onGround(at.X, at.Z) + lift;
            yield return (previous, next);
            previous = next;
        }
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
