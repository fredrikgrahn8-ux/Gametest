using Gametest.Rules;
using Gametest.Rules.Protocol;
using Godot;

namespace Gametest.Client;

/// <summary>
/// The footsteps the server sends as flat, dark, unshaded quads of 0.15 m by 0.30 m lying 2 cm over the drawn ground,
/// turned by their heading, their alpha following their freshness (<see cref="TraceLook.Alpha"/>). It keeps the marks
/// of the last <see cref="TracesNear"/> only, in a pool of quads made in code and reused between messages.
/// </summary>
public partial class TraceView : Node3D
{
    private const float WidthMetres = 0.15f;
    private const float LengthMetres = 0.30f;
    private const float LiftMetres = 0.02f;

    private static readonly Color DarkColour = new(0.05f, 0.04f, 0.03f);

    // Kept: each mark is told it anew by every message.
    private static readonly StringName Fresh = "fresh";

    private readonly List<(MeshInstance3D Quad, StandardMaterial3D Material)> pool = [];
    private ShaderMaterial? dress;

    /// <summary>What they are drawn with where grass grows, or null for the plain quads.</summary>
    internal ShaderMaterial? Dress
    {
        get => dress;
        set
        {
            dress = value;
            foreach (var (quad, material) in pool)
            {
                quad.MaterialOverride = value is null ? material : value;
            }
        }
    }

    /// <summary>Shows exactly these marks: reuses the quads it has, makes more when needed and hides the rest.</summary>
    /// <param name="traces">The newest message; an empty one clears every footprint.</param>
    /// <param name="onGround">The drawn point on the ground for a place in centimetres.</param>
    public void ShowMarks(TracesNear traces, Func<int, int, Vector3> onGround)
    {
        var marks = traces.Marks ?? [];
        while (pool.Count < marks.Length)
        {
            pool.Add(MakeQuad());
        }

        for (var i = 0; i < pool.Count; i++)
        {
            var (quad, material) = pool[i];
            if (i >= marks.Length)
            {
                quad.Visible = false;
                continue;
            }

            var mark = marks[i];
            var at = onGround(mark.XCm, mark.ZCm);
            if (!float.IsFinite(at.Y))
            {
                quad.Visible = false;
                continue;
            }

            // Heading h faces (sin h, -cos h) on the ground, which a turn of -h about the up axis gives a quad's -Z.
            quad.Position = at + (Vector3.Up * LiftMetres);
            quad.Rotation = new Vector3(0, -Mathf.DegToRad(mark.HeadingCentiDegrees / 100f), 0);
            material.AlbedoColor = new Color(DarkColour, TraceLook.Alpha(mark.FreshPercent));
            quad.SetInstanceShaderParameter(Fresh, TraceLook.Alpha(mark.FreshPercent));
            quad.Visible = true;
        }
    }

    private (MeshInstance3D, StandardMaterial3D) MakeQuad()
    {
        var material = new StandardMaterial3D
        {
            AlbedoColor = DarkColour,
            ShadingMode = BaseMaterial3D.ShadingModeEnum.Unshaded,
            Transparency = BaseMaterial3D.TransparencyEnum.Alpha,
        };
        var quad = new MeshInstance3D
        {
            Name = $"Trace{pool.Count}",
            // A quad faces +Z by default; laid flat it faces up, its long side along the heading (-Z).
            Mesh = new QuadMesh { Size = new Vector2(WidthMetres, LengthMetres), Orientation = PlaneMesh.OrientationEnum.Y },
            MaterialOverride = dress is null ? material : dress,
            CastShadow = GeometryInstance3D.ShadowCastingSetting.Off,
            Visible = false,
        };
        AddChild(quad);
        return (quad, material);
    }
}
