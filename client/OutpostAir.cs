using Gametest.Generators;
using Godot;

namespace Gametest.Client;

/// <summary>What moves in the air over the outpost: smoke from its flues, and on the bench's page the rain. One form each, and all of the movement in its shader.</summary>
internal sealed class OutpostAir : IDisposable
{
    private const int Puffs = 26;
    private const int Drops = 2600;
    private const string SmokeShader = "res://materials/outpost_smoke.gdshader";
    private const string RainShader = "res://materials/outpost_rain.gdshader";

    // Kept, for they are told in every picture: a text given instead would make a name each time.
    private static readonly StringName Wind = "wind";
    private static readonly StringName Tone = "tone";
    private static readonly StringName Raining = "raining";

    private readonly ArrayMesh smokeForm;
    private readonly ShaderMaterial smoke;
    private readonly ArrayMesh? rainForm;
    private readonly ShaderMaterial? rain;
    private readonly MeshInstance3D? rains;

    /// <summary>Under the outpost's node.</summary>
    /// <param name="parent">The node.</param>
    /// <param name="flues">Where smoke comes up.</param>
    /// <param name="chance">The fields of chance.</param>
    /// <param name="give">Gives the rain the grid of what is open to the sky; null when it draws no rain.</param>
    public OutpostAir(Node3D parent, IReadOnlyList<OutpostSmoke> flues, Texture2D chance, Action<ShaderMaterial>? give)
    {
        smoke = new ShaderMaterial { Shader = WornSurfaces.ShaderAt(SmokeShader) };
        smoke.SetShaderParameter("chance", chance);
        smokeForm = SmokeOf(flues);
        parent.AddChild(new MeshInstance3D
        {
            Name = "Smoke", Mesh = smokeForm, MaterialOverride = smoke, CastShadow = GeometryInstance3D.ShadowCastingSetting.Off,
            CustomAabb = new Aabb(new Vector3(-40, -5, -45), new Vector3(90, 40, 90)), VisibilityRangeEnd = 900,
        });
        if (give is null)
        {
            return;
        }

        rain = new ShaderMaterial { Shader = WornSurfaces.ShaderAt(RainShader) };
        give(rain);
        rainForm = RainOf();
        rains = new MeshInstance3D
        {
            Name = "Rain", Mesh = rainForm, MaterialOverride = rain, CastShadow = GeometryInstance3D.ShadowCastingSetting.Off, Visible = false,
            CustomAabb = new Aabb(new Vector3(-9000, -9000, -9000), new Vector3(18000, 18000, 18000)),
        };
        parent.AddChild(rains);
    }

    /// <summary>The shaders that it draws with.</summary>
    public static IReadOnlyList<string> Shaders(bool hasRain) => hasRain ? [SmokeShader, RainShader] : [SmokeShader];

    /// <summary>The wind is so strong and it rains so hard; and what floats in the air has this colour at this hour.</summary>
    public void Tell(float wind, float raining, Color tone)
    {
        smoke.SetShaderParameter(Wind, wind);
        smoke.SetShaderParameter(Tone, tone);
        if (rain is null || rains is null)
        {
            return;
        }

        rain.SetShaderParameter(Raining, raining);
        rain.SetShaderParameter(Tone, tone.Lightened(0.25f));
        rains.Visible = raining > 0;
    }

    public void Dispose()
    {
        smokeForm.Dispose();
        smoke.Dispose();
        rainForm?.Dispose();
        rain?.Dispose();
    }

    private static ArrayMesh SmokeOf(IReadOnlyList<OutpostSmoke> flues)
    {
        var form = new OutpostQuads();
        foreach (var (flue, i) in flues.Select((f, i) => (f, i)))
        {
            for (var k = 0; k < Puffs; k++)
            {
                var own = Chance((i * 100) + k);
                form.Add(new Vector3(flue.At.X, flue.At.Y, flue.At.Z), Vector3.Up, new Vector2(flue.Wide, flue.Thick), new Color(own, k / (float)Puffs, 0));
            }
        }

        return form.Build();
    }

    private static ArrayMesh RainOf()
    {
        var form = new OutpostQuads();
        for (var i = 0; i < Drops; i++)
        {
            form.Add(new Vector3(Chance(4 * i), Chance((4 * i) + 1), Chance((4 * i) + 2)), Vector3.Up, Vector2.Zero, new Color(Chance((4 * i) + 3), 0, 0));
        }

        return form.Build();
    }

    /// <summary>A number of chance from 0 to 1, always the same for the same number.</summary>
    private static float Chance(int number)
    {
        var mixed = ((uint)number + 1) * 2_654_435_761u;
        mixed = (mixed ^ (mixed >> 15)) * 2_246_822_519u;
        return (mixed ^ (mixed >> 13)) / (float)uint.MaxValue;
    }
}
