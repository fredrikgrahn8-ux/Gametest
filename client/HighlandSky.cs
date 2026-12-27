using Gametest.Rules;
using Godot;

namespace Gametest.Client;

/// <summary>
/// The highland's sky and air, for the bench's place and for the match: high and cold, with thin cloud and the ringed gas giant; the light that the ground throws back; and haze that lies between one
/// ridge and the next. What hour it is comes from the rules (<see cref="DayLight"/>).
/// </summary>
internal sealed class HighlandSky : IDisposable
{
    private const string SkyShader = "res://materials/highland_sky.gdshader";
    private const string CloudShader = "res://materials/highland_cloud.gdshader";
    private const string MoonShader = "res://materials/highland_moon.gdshader";

    // From here down the sun is said to be low, in degrees over the horizon, and here all the way.
    private const float LowFrom = 26;
    private const float LowTo = 3;
    private const float DayExposure = 1.3f;
    private const float DuskExposure = 1.5f;
    private const float NightExposure = 1.9f;

    // The sky gives so much more into the shade when the sun is low: else a person there is hardly seen beside rock that is lit.
    private const float DuskFills = 0.35f;

    // The haze by day: straw and a little green, for the air is thicker than Earth's and full of what the forests let go into it.
    private static readonly Color DayHaze = new(0.68f, 0.745f, 0.7f);

    // And so far under the horizon it is night.
    private const float NightAt = -9;

    // The cloud's dome is behind the farthest ridge, and before the camera's own end.
    private const float CloudMetres = 8_300;

    private readonly ShaderMaterial sky;
    private readonly Sky dome;
    private readonly ShaderMaterial cloud;
    private readonly SphereMesh cloudForm;
    private readonly MeshInstance3D clouds;
    private readonly ShaderMaterial moon;
    private readonly QuadMesh moonForm = new() { Size = new Vector2(2, 2) };

    /// <summary>The sky over what is under this node.</summary>
    public HighlandSky(Node parent, PlaceMaps maps)
    {
        sky = new ShaderMaterial { Shader = WornSurfaces.ShaderAt(SkyShader) };
        sky.SetShaderParameter("chance", maps.Chance);
        sky.SetShaderParameter("giant", Giant);
        sky.SetShaderParameter("giant_size", RingedGiant.Size);
        sky.SetShaderParameter("axis", new Vector3(RingedGiant.Axis.X, RingedGiant.Axis.Y, RingedGiant.Axis.Z));
        dome = new Sky { SkyMaterial = sky, RadianceSize = Sky.RadianceSizeEnum.Size128 };
        // Its middle is in the camera, so by itself it is drawn after all else that one sees through, and over it: the strands of the lift's line ended where a cloud began.
        cloud = new ShaderMaterial { Shader = WornSurfaces.ShaderAt(CloudShader), RenderPriority = -2 };
        cloud.SetShaderParameter("chance", maps.Chance);
        cloudForm = new SphereMesh { Radius = CloudMetres, Height = 2 * CloudMetres, RadialSegments = 32, Rings = 16 };
        clouds = new MeshInstance3D { Name = "Clouds", Mesh = cloudForm, MaterialOverride = cloud, CastShadow = GeometryInstance3D.ShadowCastingSetting.Off };
        parent.AddChild(clouds);
        // Behind the clouds, which are drawn after it.
        moon = new ShaderMaterial { Shader = WornSurfaces.ShaderAt(MoonShader), RenderPriority = -3 };
        moon.SetShaderParameter("chance", maps.Chance);
        moon.SetShaderParameter("way", new Vector3(RingedGiant.SisterWay.X, RingedGiant.SisterWay.Y, RingedGiant.SisterWay.Z));
        moon.SetShaderParameter("size", RingedGiant.SisterSize);
        moon.SetShaderParameter("metres", CloudMetres - 100);
        // Its shader puts it where it is, so it is never left out for where its form is.
        clouds.AddChild(new MeshInstance3D
        {
            Name = "TideWorld", Mesh = moonForm, MaterialOverride = moon, CastShadow = GeometryInstance3D.ShadowCastingSetting.Off, CustomAabb = new Aabb(-CloudMetres * Vector3.One, 2 * CloudMetres * Vector3.One),
        });
        Air = new Godot.Environment
        {
            BackgroundMode = Godot.Environment.BGMode.Sky, Sky = dome,
            AmbientLightSource = Godot.Environment.AmbientSource.Sky,
            TonemapMode = Godot.Environment.ToneMapper.Aces, TonemapWhite = 2, TonemapExposure = DayExposure,
            FogEnabled = true, FogMode = Godot.Environment.FogModeEnum.Exponential, FogDensity = 0.00022f, FogSkyAffect = 0,
            FogAerialPerspective = 0.7f, FogSunScatter = 0.12f, FogLightColor = new Color(0.62f, 0.7f, 0.8f),
            SsaoRadius = 0.9f, SsaoIntensity = 1.7f, SsaoPower = 1.4f, SsaoDetail = 0.4f, SsaoLightAffect = 0.1f,
        };
    }

    /// <summary>What the star's light is against the Sun's: it is a smaller and redder one, and Fjord World goes nearer to it. As a light's colour, for whoever lights the land under this sky.</summary>
    public static Color Star { get; } = new(1f, 0.93f, 0.81f);

    /// <summary>The way to the ringed giant.</summary>
    public static Vector3 Giant { get; } = new(RingedGiant.Way.X, RingedGiant.Way.Y, RingedGiant.Way.Z);

    /// <summary>The sky, the haze and the light that they give; it is this one's.</summary>
    public Godot.Environment Air { get; }

    /// <summary>How low the sun is: 0 by day, 1 when it touches the horizon.</summary>
    public float Low { get; private set; }

    /// <summary>How far into the night it is: 0 until the sun has set, and then up to 1.</summary>
    public float Night { get; private set; }

    /// <summary>Shows the cloud and Tide World behind it, or not.</summary>
    public void ShowClouds(bool on) => clouds.Visible = on;

    /// <summary>The cloud's dome goes with the camera.</summary>
    public void Follow(Vector3 camera) => clouds.Position = camera;

    /// <summary>Tells the sky and the cloud of something more: how it looks in other weather.</summary>
    public void Tell(StringName name, Variant value)
    {
        sky.SetShaderParameter(name, value);
        cloud.SetShaderParameter(name, value);
        moon.SetShaderParameter(name, value);
    }

    /// <summary>The light of an hour.</summary>
    /// <param name="hour">The hour's light, by the rules.</param>
    /// <param name="toSun">The way to the sun.</param>
    /// <param name="ambient">The colour of the light that is not the sky's.</param>
    public void ShowTime(SkyLight hour, Vector3 toSun, Color ambient)
    {
        var low = Low = Math.Clamp((LowFrom - hour.ElevationDegrees) / (LowFrom - LowTo), 0, 1);
        var night = Night = Math.Clamp(hour.ElevationDegrees / NightAt, 0, 1);
        Tell(Names.Low, low);
        Tell(Names.Night, night);
        Tell(Names.Bright, hour.BackgroundEnergy);
        var shines = hour.SunEnergy * new Vector3(hour.Sun.Red * Star.R, hour.Sun.Green * Star.G, hour.Sun.Blue * Star.B);
        sky.SetShaderParameter(Names.ToTheSun, toSun);
        cloud.SetShaderParameter(Names.ToSun, toSun);
        moon.SetShaderParameter(Names.ToSun, toSun);
        Tell(Names.SunLight, shines);
        // The eye opens in the dark, or nothing would be seen of what the match lets one see.
        Air.TonemapExposure = Mathf.Lerp(Mathf.Lerp(DayExposure, DuskExposure, low), NightExposure, night);
        (Air.AmbientLightEnergy, Air.AmbientLightSkyContribution, Air.AmbientLightColor) = (hour.AmbientEnergy * (1 + (DuskFills * low * (1 - night))), hour.SkyShare, ambient);
        Air.FogLightEnergy = hour.FogEnergy * (1 - (0.24f * low));
        Air.FogLightColor = DayHaze.Lerp(new Color(0.78f, 0.66f, 0.58f), low * 0.7f).Lerp(new Color(0.3f, 0.38f, 0.55f), Math.Min(2.5f * night, 1));
    }

    public void Dispose()
    {
        Air.Dispose();
        cloud.Dispose();
        cloudForm.Dispose();
        moon.Dispose();
        moonForm.Dispose();
        dome.Dispose();
        sky.Dispose();
    }

    // The shaders' names, kept: a text given instead would make a name each time.
    private static class Names
    {
        public static readonly StringName Low = "low";
        public static readonly StringName Night = "night";
        public static readonly StringName Bright = "bright";
        public static readonly StringName SunLight = "sun_light";
        public static readonly StringName ToTheSun = "to_the_sun";
        public static readonly StringName ToSun = "to_sun";
    }
}
