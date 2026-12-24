using Gametest.Generators;
using Godot;

namespace Gametest.Client;

/// <summary>
/// The outpost's lamps: those that light something as the engine's own lights, each only the way that its face looks; and what is seen of them from afar, and in mist. They are lit one after the other as it grows dark, and by day they are
/// nothing at all.
/// </summary>
internal sealed class OutpostLights : IDisposable
{
    private const string GlowShader = "res://materials/outpost_glow.gdshader";
    private const string Lit = "lit";

    // From so far off a lamp's light on the ground is no longer worked out: only its shine is left.
    private const float FadesFrom = 95;
    private const float FadesOver = 35;

    // The lesser ones light so much less far, as a share of that, and so do all where little is drawn; and so far off a lamp's shadows are no longer worked out.
    private const float Lesser = 0.45f;
    private const float Little = 0.35f;
    private const float ShadowsUntil = 26;

    // The light of all of them: the same as lamp_light in the shaders, as the engine has its colours.
    private static readonly Color LampLight = new(1, 0.85f, 0.66f);

    // How far a lamp spreads its light, in degrees from straight down.
    private const float DishDegrees = 62;
    private const float FloodDegrees = 34;

    // In the shine's form, beside the lamps' own sorts: the light that lies over all of the yard, and a cone in mist.
    private const byte DomeSort = 4;
    private const byte ConeSort = 5;

    private static readonly Vector2[] Corners = [new(-1, -1), new(1, -1), new(1, 1), new(-1, 1)];

    private readonly List<(Light3D Light, OutpostLamp Lamp)> lights = [];
    private readonly ArrayMesh glowForm;
    private readonly MeshInstance3D glow;
    private readonly ShaderMaterial shine;

    /// <summary>The lamps under the outpost's node.</summary>
    public OutpostLights(Node3D parent, IReadOnlyList<OutpostLamp> lamps)
    {
        foreach (var lamp in lamps.Where(l => l.Reach > 0))
        {
            var light = NewLight(lamp);
            parent.AddChild(light);
            lights.Add((light, lamp));
        }

        shine = new ShaderMaterial { Shader = WornSurfaces.ShaderAt(GlowShader) };
        glowForm = Glows(lamps);
        glow = new MeshInstance3D
        {
            Name = "Glow", Mesh = glowForm, MaterialOverride = shine, CastShadow = GeometryInstance3D.ShadowCastingSetting.Off,
            CustomAabb = new Aabb(new Vector3(-60, -12, -60), new Vector3(140, 48, 120)),
        };
        parent.AddChild(glow);
        Show(0, 0);
        Set(PlaceAir.All[1]);
    }

    /// <summary>How many of them light something.</summary>
    public int Count => lights.Count;

    /// <summary>Only the most important are lit where little is drawn; and those throw shadows where there is room for it.</summary>
    public void Set(PlaceAir air)
    {
        var isLittle = air.Scale < 0.8f;
        // A lamp's shadow is soft of itself: the finest filter costs as much as a lamp more, and is not seen.
        RenderingServer.PositionalSoftShadowFilterSetQuality((RenderingServer.ShadowQuality)Math.Min((int)air.Shadows, (int)RenderingServer.ShadowQuality.SoftLow));
        foreach (var (light, lamp) in lights)
        {
            light.SetMeta("wanted", lamp.IsFirst || (!isLittle && (air.Contacts || lamp.Sort != OutpostLampSort.Flood)));
            // Where little is drawn their light ends sooner: from the gate one sees the lamps in the yard, and not what each of them lights.
            var share = (air.Contacts ? 1 : Little) * (lamp.IsFirst ? 1 : Lesser);
            (light.DistanceFadeBegin, light.DistanceFadeLength) = (share * FadesFrom, Math.Max(share, Little) * FadesOver);
            light.ShadowEnabled = air.Contacts && (lamp.IsFirst || lamp.Sort == OutpostLampSort.Room);
        }
    }

    /// <summary>How bright the middle of a lamp is that is seen from far off, and what is left of it half a kilometre off among all the others: less where what is bright spreads by itself.</summary>
    public void Bright(float much, float amongOthers)
    {
        shine.SetShaderParameter("bright", much);
        shine.SetShaderParameter("among_others", amongOthers);
    }

    /// <summary>They give so much of their light, 0 to 1, in air so thick with rain or mist.</summary>
    public void Show(float share, float misty)
    {
        shine.SetShaderParameter(Lit, share);
        shine.SetShaderParameter("misty", misty);
        glow.Visible = share > 0;
        foreach (var (light, lamp) in lights)
        {
            light.Visible = share > 0 && light.GetMeta("wanted", true).AsBool();
            light.LightEnergy = share * lamp.Power * (lamp.Sort switch { OutpostLampSort.Flood => 30f, OutpostLampSort.Room => 1.9f, _ => 5.2f });
        }
    }

    public void Dispose()
    {
        // The engine's setting is the project's again.
        RenderingServer.PositionalSoftShadowFilterSetQuality((RenderingServer.ShadowQuality)ProjectSettings.GetSettingWithOverride("rendering/lights_and_shadows/positional_shadow/soft_shadow_filter_quality").AsInt32());
        glowForm.Dispose();
        shine.Dispose();
    }

    private static Light3D NewLight(OutpostLamp lamp)
    {
        var isFlood = lamp.Sort == OutpostLampSort.Flood;
        var (degrees, softens) = isFlood ? (FloodDegrees, 0.7f) : (DishDegrees, 0.85f);
        degrees = lamp.Spread > 0 ? lamp.Spread : degrees;
        Light3D light = lamp.Sort == OutpostLampSort.Room
            ? new OmniLight3D { OmniRange = lamp.Reach, OmniAttenuation = 1.1f }
            : new SpotLight3D { SpotRange = lamp.Reach, SpotAngle = degrees, SpotAttenuation = 1.05f, SpotAngleAttenuation = softens };
        light.Name = $"Lamp{lamp.Number}";
        light.LightColor = LampLight;
        light.LightSpecular = 0.5f;
        (light.ShadowBias, light.ShadowNormalBias, light.ShadowBlur) = (0.05f, 1.2f, 1.4f);
        (light.DistanceFadeEnabled, light.DistanceFadeBegin, light.DistanceFadeLength, light.DistanceFadeShadow) = (true, FadesFrom, FadesOver, ShadowsUntil);
        // In a room it is a little under its own globe, whose shadow would else lie over all of the ceiling.
        light.Position = new Vector3(lamp.At.X, lamp.At.Y - (lamp.Sort == OutpostLampSort.Room ? 0.5f : 0), lamp.At.Z);
        var way = new Vector3(lamp.Way.X, lamp.Way.Y, lamp.Way.Z);
        light.Basis = Basis.LookingAt(way, Math.Abs(way.Y) > 0.95f ? Vector3.Right : Vector3.Up);
        return light;
    }

    /// <summary>A square for each lamp, all in one form.</summary>
    private static ArrayMesh Glows(IReadOnlyList<OutpostLamp> lamps)
    {
        var (points, ways, corners, sizes, colours, indices) = (new List<Vector3>(), new List<Vector3>(), new List<Vector2>(), new List<Vector2>(), new List<Color>(), new List<int>());
        foreach (var lamp in lamps)
        {
            var size = lamp.Sort switch
            {
                OutpostLampSort.Beacon => new Vector2(1.5f, 10), OutpostLampSort.Flood => new Vector2(1.7f, 5), OutpostLampSort.Room => new Vector2(0.6f, 1), _ => new Vector2(0.9f, 4),
            };
            var (at, way) = (new Vector3(lamp.At.X, lamp.At.Y, lamp.At.Z), new Vector3(lamp.Way.X, lamp.Way.Y, lamp.Way.Z));
            // Which way its strip lies, half a turn at the most, and half of its length, two metres at the most.
            var turn = MathF.Atan2(lamp.Half.Z, lamp.Half.X);
            turn = turn < 0 ? turn + MathF.PI : turn;
            var strip = new Color(lamp.Number / 255f, (byte)lamp.Sort / 255f, turn / MathF.PI, lamp.Half.Length() / 2);
            Square(at, size, strip, way);
            if (lamp.Sort is OutpostLampSort.Hanging or OutpostLampSort.Flood)
            {
                Square(at, lamp.Sort == OutpostLampSort.Flood ? new Vector2(16, 5) : new Vector2(3.4f, 2.6f), new Color(lamp.Number / 255f, ConeSort / 255f, 0, 0), way);
            }
        }

        // And one more, large and faint, for the light that lies in the air over the yard.
        Square(new Vector3(-2, 4, -3), new Vector2(34, 0), Color.Color8(0, DomeSort, 0, 0));
        return OutpostTown.FormOf(points, ways, corners, sizes, colours, indices);

        void Square(Vector3 at, Vector2 size, Color told, Vector3? way = null)
        {
            var first = points.Count;
            foreach (var corner in Corners)
            {
                points.Add(at);
                ways.Add(way ?? Vector3.Up);
                corners.Add(corner);
                sizes.Add(size);
                colours.Add(told);
            }

            indices.AddRange([first, first + 1, first + 2, first, first + 2, first + 3]);
        }
    }
}
