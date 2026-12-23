using Gametest.Generators;
using Gametest.Rules;
using Godot;

namespace Gametest.Client;

/// <summary>How much of the picture's light is worked out, and how fine; see <see cref="PlaceAir.All"/>.</summary>
/// <param name="Word">Its name on the bench and on the command line.</param>
internal sealed record PlaceAir(string Word)
{
    /// <summary>Whether what lies close to something is darker, over all of the picture and not only where the ground's shader knows what stands there.</summary>
    public bool Contacts { get; init; }

    /// <summary>How smooth the shadows' edges are.</summary>
    public RenderingServer.ShadowQuality Shadows { get; init; } = RenderingServer.ShadowQuality.SoftMedium;

    /// <summary>How many points along each side the sun's shadow map has.</summary>
    public int ShadowPoints { get; init; } = 4096;

    /// <summary>How many samples a pixel's edges are smoothed with.</summary>
    public Viewport.Msaa Edges { get; init; } = Viewport.Msaa.Msaa2X;

    /// <summary>How large the picture is worked out, before it is enlarged to the view's.</summary>
    public float Scale { get; init; } = 1;

    /// <summary>The three to choose between.</summary>
    public static IReadOnlyList<PlaceAir> All { get; } =
    [
        new("cheap") { Scale = 0.75f, ShadowPoints = 2048 },
        new("middle") { Scale = 0.82f, ShadowPoints = 3072, Shadows = RenderingServer.ShadowQuality.SoftLow },
        new("rich") { Contacts = true, Shadows = RenderingServer.ShadowQuality.SoftHigh, ShadowPoints = 6144, Edges = Viewport.Msaa.Msaa4X },
    ];
}

/// <summary>
/// The highland place's light and air: the match's own sun and hours (<see cref="DayLight"/>), under a sky that is high and cold, with thin cloud and
/// the gas giant's ring; the light that the ground throws back; and haze that lies between one ridge and the next. Or, switched off, the
/// match's own light as it is today.
/// </summary>
internal sealed class PlaceLight : IDisposable
{
    private const string CloudShader = "res://materials/highland_cloud.gdshader";
    private const string SkyShader = "res://materials/highland_sky.gdshader";
    private const string ShadowSettings = "rendering/lights_and_shadows/directional_shadow/";
    private const string ContactSettings = "rendering/environment/ssao/";

    // From here down the sun is said to be low, in degrees over the horizon, and here all the way.
    private const float LowFrom = 26;
    private const float LowTo = 3;
    private const float DayExposure = 1.3f;
    private const float DuskExposure = 1.5f;
    private const float NightExposure = 1.9f;

    // The sky gives so much more into the shade when the sun is low: else a person there is hardly seen beside rock that is lit.
    private const float DuskFills = 0.35f;

    // The clouds' shadows begin so that the silo and the rise are in the sun, with one of them over the plain behind.
    private static readonly (double X, double Z) CloudsAtFirst = (280, 500);
    private const float CloudsTake = 0.55f;

    // And so far under the horizon it is night.
    private const float NightAt = -9;

    // The cloud's dome is behind the farthest ridge, and before the camera's own end.
    private const float CloudMetres = 8_300;

    // The sun's shadow map is shared out in four: the first covers what the camera is near, the last all of the hollow.
    private const float ShadowMetres = 130;
    private const float BehindMetres = 1.6f;
    private const float NextPartMetres = 15;
    private const float ThirdPartMetres = 45;

    private readonly SubViewport view;
    private readonly PlaceMaps maps;
    private readonly MatchLight light;
    private readonly Godot.Environment todays;
    private readonly Godot.Environment air;
    private readonly ShaderMaterial sky;
    private readonly Sky dome;
    private readonly ShaderMaterial cloud;
    private readonly SphereMesh cloudForm;
    private readonly MeshInstance3D clouds;
    private readonly float todaysReach;
    private readonly DirectionalLight3D.SkyModeEnum todaysSkyMode;
    private bool isOn = true;

    // How far the clouds' shadows have gone, how much of the sun they take at this hour, and how strong it is without them.
    private (double X, double Z) gone = CloudsAtFirst;
    private float take;
    private float energy;

    /// <summary>The light in this view.</summary>
    /// <param name="view">The view.</param>
    /// <param name="maps">What the place's shaders read; it is the caller's.</param>
    public PlaceLight(SubViewport view, PlaceMaps maps)
    {
        this.maps = maps;
        this.view = view;
        light = new MatchLight(view);
        todays = light.Air.Environment;
        todaysReach = light.Sun.DirectionalShadowMaxDistance;
        todaysSkyMode = light.Sun.SkyMode;
        sky = new ShaderMaterial { Shader = WornSurfaces.ShaderAt(SkyShader) };
        sky.SetShaderParameter("chance", maps.Chance);
        sky.SetShaderParameter("giant", new Vector3(-0.5f, 0.27f, 0.82f).Normalized());
        sky.SetShaderParameter("axis", new Vector3(0.45f, 0.8f, 0.36f).Normalized());
        dome = new Sky { SkyMaterial = sky, RadianceSize = Sky.RadianceSizeEnum.Size128 };
        cloud = new ShaderMaterial { Shader = WornSurfaces.ShaderAt(CloudShader) };
        cloud.SetShaderParameter("chance", maps.Chance);
        cloudForm = new SphereMesh { Radius = CloudMetres, Height = 2 * CloudMetres, RadialSegments = 32, Rings = 16 };
        clouds = new MeshInstance3D { Name = "Clouds", Mesh = cloudForm, MaterialOverride = cloud, CastShadow = GeometryInstance3D.ShadowCastingSetting.Off };
        view.AddChild(clouds);
        air = new Godot.Environment
        {
            BackgroundMode = Godot.Environment.BGMode.Sky, Sky = dome,
            AmbientLightSource = Godot.Environment.AmbientSource.Sky,
            TonemapMode = Godot.Environment.ToneMapper.Aces, TonemapWhite = 2, TonemapExposure = DayExposure,
            FogEnabled = true, FogMode = Godot.Environment.FogModeEnum.Exponential, FogDensity = 0.00022f, FogSkyAffect = 0,
            FogAerialPerspective = 0.7f, FogSunScatter = 0.12f, FogLightColor = new Color(0.62f, 0.7f, 0.8f),
            SsaoRadius = 0.9f, SsaoIntensity = 1.7f, SsaoPower = 1.4f, SsaoDetail = 0.4f, SsaoLightAffect = 0.1f,
        };
        Set(PlaceAir.All[1]);
    }

    /// <summary>Which of the three it is.</summary>
    public PlaceAir Setting { get; private set; } = PlaceAir.All[1];

    /// <summary>How low the sun is: 0 by day, 1 when it touches the horizon.</summary>
    public float Low { get; private set; }

    /// <summary>How far into the night it is: 0 until the sun has set, and then up to 1.</summary>
    public float Night { get; private set; }

    /// <summary>The place's own air, for trials.</summary>
    internal Godot.Environment Air => air;

    /// <summary>The sun, for trials.</summary>
    internal DirectionalLight3D Sun => light.Sun;

    /// <summary>The place's own light and air, or the match's as they are today.</summary>
    public void Show(bool on)
    {
        isOn = on;
        light.Air.Environment = on ? air : todays;
        clouds.Visible = on;
        Set(Setting);
        FollowSun();
    }

    /// <summary>Another of the three. Without the place's own light only how the picture's edges are drawn is left of it.</summary>
    public void Set(PlaceAir setting)
    {
        Setting = setting;
        air.SsaoEnabled = setting.Contacts;
        // Half the picture's size, and few samples: it is soft all the same. The other means that the engine has for light between things were tried
        // and left out: they cost from a half to more than all of the rest of the frame here, and out of doors the sky's own underside does as well.
        RenderingServer.EnvironmentSetSsaoQuality(RenderingServer.EnvironmentSsaoQuality.Low, true, 0.5f, 2, 40, 90);
        RenderingServer.DirectionalShadowAtlasSetSize(setting.ShadowPoints, true);
        RenderingServer.DirectionalSoftShadowFilterSetQuality(setting.Shadows);
        view.Msaa3D = setting.Edges;
        view.ScreenSpaceAA = setting.Edges == Viewport.Msaa.Disabled ? Viewport.ScreenSpaceAAEnum.Fxaa : Viewport.ScreenSpaceAAEnum.Disabled;
        view.Scaling3DScale = setting.Scale;
        var sun = light.Sun;
        // The sky has the sun's place and light of its own: read from the engine's, all of its light would be worked out anew whenever a cloud dims that.
        sun.SkyMode = isOn ? DirectionalLight3D.SkyModeEnum.LightOnly : todaysSkyMode;
        sun.DirectionalShadowMode = DirectionalLight3D.ShadowMode.Parallel4Splits;
        sun.DirectionalShadowMaxDistance = isOn ? ShadowMetres : todaysReach;
        sun.DirectionalShadowSplit2 = NextPartMetres / sun.DirectionalShadowMaxDistance;
        sun.DirectionalShadowSplit3 = ThirdPartMetres / sun.DirectionalShadowMaxDistance;
        sun.DirectionalShadowBlendSplits = false;
        sun.DirectionalShadowFadeStart = 0.85f;
        (sun.ShadowBias, sun.ShadowNormalBias, sun.ShadowBlur) = (0.05f, 1.6f, 1f);
    }

    /// <summary>Holds the clouds' shadows where they are, for pictures that are to be alike.</summary>
    public bool IsStill { get; set; }

    /// <summary>One frame more: the finest shadows reach as far as what the camera looks at, the cloud's dome goes with it, and the clouds' shadows go on.</summary>
    public void LookFrom(PlaceCamera camera, double delta)
    {
        clouds.Position = camera.Node.Position;
        if (!IsStill)
        {
            (gone.X, gone.Z) = (gone.X + (HighlandWeather.Speed.X * delta), gone.Z + (HighlandWeather.Speed.Z * delta));
        }

        // The silo and the figure are lit by the sun itself: it is as strong as where one looks, and the ground's shaders reckon from there.
        var left = isOn ? HighlandWeather.Left(maps.Field, camera.LooksAt.X, camera.LooksAt.Z, gone, take) : 1;
        light.Sun.LightEnergy = (float)(energy * left);
        maps.Cloud(new Vector2((float)gone.X, (float)gone.Z), isOn ? take : 0, (float)left);
        var metres = camera.Distance;
        var part = Math.Clamp(metres + BehindMetres, 2, NextPartMetres - 1) / light.Sun.DirectionalShadowMaxDistance;
        if (!Mathf.IsEqualApprox(part, light.Sun.DirectionalShadowSplit1))
        {
            light.Sun.DirectionalShadowSplit1 = part;
        }
    }

    /// <summary>The light of a time of day, the sun as the match sets it in clear weather.</summary>
    public void ShowTime(uint dayMs)
    {
        light.ShowTime(dayMs);
        FollowSun();
        var hour = DayLight.At(dayMs);
        var low = Low = Math.Clamp((LowFrom - hour.ElevationDegrees) / (LowFrom - LowTo), 0, 1);
        var night = Night = Math.Clamp(hour.ElevationDegrees / NightAt, 0, 1);
        foreach (var material in new[] { sky, cloud })
        {
            material.SetShaderParameter("low", low);
            material.SetShaderParameter("night", night);
            material.SetShaderParameter("bright", hour.BackgroundEnergy);
        }

        var (toSun, shines) = (light.Sun.Basis.Z.Normalized(), hour.SunEnergy * new Vector3(hour.Sun.Red, hour.Sun.Green, hour.Sun.Blue));
        sky.SetShaderParameter("to_the_sun", toSun);
        sky.SetShaderParameter("sun_light", shines);
        cloud.SetShaderParameter("to_sun", toSun);
        cloud.SetShaderParameter("sun_light", shines);
        (energy, take) = (hour.SunEnergy, CloudsTake * (1 - night));
        // The eye opens in the dark, or nothing would be seen of what the match lets one see.
        air.TonemapExposure = Mathf.Lerp(Mathf.Lerp(DayExposure, DuskExposure, low), NightExposure, night);
        (air.AmbientLightEnergy, air.AmbientLightSkyContribution, air.AmbientLightColor) = (hour.AmbientEnergy * (1 + (DuskFills * low * (1 - night))), hour.SkyShare, todays.AmbientLightColor);
        air.FogLightEnergy = hour.FogEnergy * (1 - (0.24f * low));
        air.FogLightColor = new Color(0.6f, 0.69f, 0.8f).Lerp(new Color(0.78f, 0.66f, 0.58f), low * 0.7f).Lerp(new Color(0.3f, 0.38f, 0.55f), Math.Min(2.5f * night, 1));
    }

    /// <summary>Lets the ground's own hills stand in this sun's way, in the place's own light alone.</summary>
    private void FollowSun() => maps.Follow(light.Sun.Basis.Z.Normalized(), isOn);

    /// <summary>All of the engine's settings that it has changed are the project's again.</summary>
    public void Dispose()
    {
        RenderingServer.DirectionalShadowAtlasSetSize(Number(ShadowSettings + "size"), ProjectSettings.GetSettingWithOverride(ShadowSettings + "16_bits").AsBool());
        RenderingServer.DirectionalSoftShadowFilterSetQuality((RenderingServer.ShadowQuality)Number(ShadowSettings + "soft_shadow_filter_quality"));
        RenderingServer.EnvironmentSetSsaoQuality((RenderingServer.EnvironmentSsaoQuality)Number(ContactSettings + "quality"), ProjectSettings.GetSettingWithOverride(ContactSettings + "half_size").AsBool(),
            Share(ContactSettings + "adaptive_target"), Number(ContactSettings + "blur_passes"), Share(ContactSettings + "fadeout_from"), Share(ContactSettings + "fadeout_to"));
        air.Dispose();
        cloud.Dispose();
        cloudForm.Dispose();
        dome.Dispose();
        sky.Dispose();
        light.Dispose();

        static int Number(string setting) => ProjectSettings.GetSettingWithOverride(setting).AsInt32();
        static float Share(string setting) => ProjectSettings.GetSettingWithOverride(setting).AsSingle();
    }
}
