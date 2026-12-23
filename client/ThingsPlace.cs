using Godot;

namespace Gametest.Client;

/// <summary>
/// Where the bench's things stand: flat ground in the colour of the valley's or in green, under the match's own light
/// (<see cref="MatchLight"/>), at an hour that is chosen. The valley itself is not drawn: it takes most of a frame on integrated graphics.
/// </summary>
internal sealed class ThingsPlace : IDisposable
{
    private const string GroundShader = "res://materials/bench_ground.gdshader";
    private const float GroundMetres = 6_000f;

    // Half as big again as the project's map each way, for as long as the place is there.
    private const int ShadowMapSize = 6144;
    private const string ShadowSettings = "rendering/lights_and_shadows/directional_shadow/";

    // The valley's earth, as GroundView has it, and a paler sand; and two greens of grass.
    private static readonly (string Word, Color One, Color Other)[] Grounds =
        [("sand", new(0.4f, 0.32f, 0.22f), new(0.45f, 0.365f, 0.26f)), ("grass", new(0.22f, 0.26f, 0.13f), new(0.31f, 0.33f, 0.19f))];

    private readonly MatchLight light;
    private readonly ShaderMaterial ground;
    private readonly PlaneMesh plane;

    /// <summary>The place in a 3D view of its own.</summary>
    /// <param name="parent">The view.</param>
    /// <param name="chance">The noise, from <see cref="WornSurfaces.NewChance"/>; it is the caller's.</param>
    public ThingsPlace(Node parent, ImageTexture3D chance)
    {
        light = new MatchLight(parent);
        // The match shares its shadow map out over 500 m, and the edges of shadows on flat sides are then striped and dotted. Here all of it
        // covers what is looked at, and no more: see LookFrom. A finer filter would be no help: with one the Intel card draws red and
        // black specks on bare metal.
        light.Sun.DirectionalShadowMode = DirectionalLight3D.ShadowMode.Orthogonal;
        RenderingServer.DirectionalShadowAtlasSetSize(ShadowMapSize, true);
        (light.Sun.ShadowBias, light.Sun.ShadowNormalBias, light.Sun.ShadowBlur) = (0.03f, 1f, 0.7f);
        ground = new ShaderMaterial { Shader = WornSurfaces.ShaderAt(GroundShader) };
        ground.SetShaderParameter("chance", chance);
        plane = new PlaneMesh { Size = new Vector2(GroundMetres, GroundMetres) };
        parent.AddChild(new MeshInstance3D
        {
            Name = "Ground", Mesh = plane, MaterialOverride = ground, CastShadow = GeometryInstance3D.ShadowCastingSetting.Off,
        });
        ShowGround(0);
    }

    /// <summary>What the ground is drawn with, for the sand that has blown up on a thing: then one does not see where that begins.</summary>
    public Material Ground => ground;

    /// <summary>The grounds there are.</summary>
    public static IEnumerable<string> GroundWords => Grounds.Select(g => g.Word);

    /// <summary>Another ground, by its place among the words.</summary>
    public void ShowGround(int which)
    {
        ground.SetShaderParameter("colour", Grounds[which].One);
        ground.SetShaderParameter("other_colour", Grounds[which].Other);
    }

    /// <summary>What stands on the ground shades it from the sky: half its sides in metres, how much, 0 to 1, and whether it stands flat on it, with a dark line along its foot.</summary>
    public void Shade(Vector2 half, float share, bool isFlat)
    {
        ground.SetShaderParameter("shaded", new Vector3(half.X, half.Y, share));
        ground.SetShaderParameter("touched", isFlat ? 0.8f : 0f);
    }

    /// <summary>Lays what has fallen from a torch on the ground: on both sides of a thing along x, so far out and so broad, and so far along z to either side, in metres; or nothing.</summary>
    public void Spatter(Vector3? where) => ground.SetShaderParameter("spattered", where is { } w ? new Vector4(w.X, w.Y, w.Z, 1) : Vector4.Zero);

    /// <summary>Lays the shadow map over what a camera sees that is so far from what it looks at, and as far behind that as the thing and its shadow go; in metres.</summary>
    public void LookFrom(float distance, float behind) => light.Sun.DirectionalShadowMaxDistance = distance + behind;

    /// <summary>The light of a time of day, as the match sets it in clear weather.</summary>
    public void ShowTime(uint dayMs) => light.ShowTime(dayMs);

    public void Dispose()
    {
        // The project's own again.
        RenderingServer.DirectionalShadowAtlasSetSize(
            ProjectSettings.GetSettingWithOverride(ShadowSettings + "size").AsInt32(), ProjectSettings.GetSettingWithOverride(ShadowSettings + "16_bits").AsBool());
        plane.Dispose();
        ground.Dispose();
        light.Dispose();
    }
}
