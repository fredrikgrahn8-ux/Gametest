using Gametest.Rules;
using Godot;

namespace Gametest.Client;

/// <summary>
/// Where the bench's things stand: flat ground in the colour of the valley's or in green, under the match's own sky, fog and sun, taken
/// from its scene, at an hour that is chosen. The valley itself is not drawn: it takes most of a frame on integrated graphics.
/// </summary>
internal sealed class ThingsPlace : IDisposable
{
    private const string MatchScene = "res://Match.tscn";
    private const string GroundShader = "res://materials/bench_ground.gdshader";
    private const float GroundMetres = 6_000f;

    // Half as big again as the project's map each way, for as long as the place is there.
    private const int ShadowMapSize = 6144;
    private const string ShadowSettings = "rendering/lights_and_shadows/directional_shadow/";

    // The valley's earth, as GroundView has it, and a paler sand; and two greens of grass.
    private static readonly (string Word, Color One, Color Other)[] Grounds =
        [("sand", new(0.4f, 0.32f, 0.22f), new(0.45f, 0.365f, 0.26f)), ("grass", new(0.22f, 0.26f, 0.13f), new(0.31f, 0.33f, 0.19f))];

    private readonly Godot.Environment sky;
    private readonly DirectionalLight3D sun;
    private readonly Basis sceneSun;
    private readonly ShaderMaterial ground;
    private readonly PlaneMesh plane;

    /// <summary>The place in a 3D view of its own.</summary>
    /// <param name="parent">The view.</param>
    /// <param name="chance">The noise, from <see cref="WornSurfaces.NewChance"/>; it is the caller's.</param>
    public ThingsPlace(Node parent, ImageTexture3D chance)
    {
        // The match's scene is made but never put in the tree, so that nothing of it runs: only its light is taken.
        var match = GD.Load<PackedScene>(MatchScene).Instantiate();
        try
        {
            sky = (Godot.Environment)match.GetNode<WorldEnvironment>("Environment").Environment.Duplicate();
            sun = match.GetNode<DirectionalLight3D>("Sun");
            match.RemoveChild(sun);
            sun.Owner = null;
        }
        finally
        {
            match.Free();
        }

        sceneSun = sun.Basis;
        // The match shares its shadow map out over 500 m, and the edges of shadows on flat sides are then striped and dotted. Here all of it
        // covers what is looked at, and no more: see LookFrom. A finer filter would be no help: with one the Intel card draws red and
        // black specks on bare metal.
        sun.DirectionalShadowMode = DirectionalLight3D.ShadowMode.Orthogonal;
        RenderingServer.DirectionalShadowAtlasSetSize(ShadowMapSize, true);
        (sun.ShadowBias, sun.ShadowNormalBias, sun.ShadowBlur) = (0.03f, 1f, 0.7f);
        parent.AddChild(new WorldEnvironment { Environment = sky });
        parent.AddChild(sun);
        ground = new ShaderMaterial { Shader = WornSurfaces.ShaderAt(GroundShader) };
        ground.SetShaderParameter("chance", chance);
        plane = new PlaneMesh { Size = new Vector2(GroundMetres, GroundMetres) };
        parent.AddChild(new MeshInstance3D
        {
            Name = "Ground", Mesh = plane, MaterialOverride = ground, CastShadow = GeometryInstance3D.ShadowCastingSetting.Off,
        });
        ShowGround(0);
    }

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

    /// <summary>Lays the shadow map over what a camera sees that is so far from what it looks at, and as far behind that as the thing and its shadow go; in metres.</summary>
    public void LookFrom(float distance, float behind) => sun.DirectionalShadowMaxDistance = distance + behind;

    /// <summary>The light of a time of day, as the match sets it in clear weather.</summary>
    public void ShowTime(uint dayMs)
    {
        var light = DayLight.At(dayMs);
        var r = DayLight.SunTurn(light.ElevationDegrees, light.AzimuthDegrees);
        var turn = new Basis(
            new Vector3((float)r[0], (float)r[3], (float)r[6]),
            new Vector3((float)r[1], (float)r[4], (float)r[7]),
            new Vector3((float)r[2], (float)r[5], (float)r[8]));
        sun.Basis = turn * sceneSun;
        sun.LightColor = new Color(light.Sun.Red, light.Sun.Green, light.Sun.Blue);
        sun.LightEnergy = light.SunEnergy;
        sun.ShadowEnabled = light.SunShines;
        sky.AmbientLightEnergy = light.AmbientEnergy;
        sky.BackgroundEnergyMultiplier = light.BackgroundEnergy;
        sky.AmbientLightSkyContribution = light.SkyShare;
        sky.AmbientLightColor = new Color(DayLight.AmbientColour.Red, DayLight.AmbientColour.Green, DayLight.AmbientColour.Blue);
        sky.FogLightEnergy = light.FogEnergy;
    }

    public void Dispose()
    {
        // The project's own again.
        RenderingServer.DirectionalShadowAtlasSetSize(
            ProjectSettings.GetSettingWithOverride(ShadowSettings + "size").AsInt32(), ProjectSettings.GetSettingWithOverride(ShadowSettings + "16_bits").AsBool());
        plane.Dispose();
        ground.Dispose();
        sky.Dispose();
    }
}
