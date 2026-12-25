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
    public RenderingServer.ShadowQuality Shadows { get; init; } = RenderingServer.ShadowQuality.SoftLow;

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
        new("middle") { Scale = 0.82f, ShadowPoints = 3072 },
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
    // The clouds' shadows begin so that the silo and the rise are in the sun, with one of them over the plain behind.
    private static readonly (double X, double Z) CloudsAtFirst = (280, 500);
    private const float CloudsTake = 0.55f;

    // The sun's shadow map is shared out in four: the first covers what the camera is near, the last all of the hollow.
    private const float ShadowMetres = 130;
    private const float BehindMetres = 1.6f;
    private const float NextPartMetres = 15;
    private const float ThirdPartMetres = 45;

    private readonly SubViewport view;
    private readonly PlaceMaps maps;
    private readonly MatchLight light;
    private readonly Godot.Environment todays;
    private readonly HighlandSky sky;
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
        sky = new HighlandSky(view, maps);
        Set(PlaceAir.All[1]);
    }

    /// <summary>Which of the three it is.</summary>
    public PlaceAir Setting { get; private set; } = PlaceAir.All[1];

    /// <summary>How low the sun is: 0 by day, 1 when it touches the horizon.</summary>
    public float Low => sky.Low;

    /// <summary>How far into the night it is: 0 until the sun has set, and then up to 1.</summary>
    public float Night => sky.Night;

    /// <summary>The place's own air, for trials.</summary>
    internal Godot.Environment Air => sky.Air;

    /// <summary>The sun, for trials.</summary>
    internal DirectionalLight3D Sun => light.Sun;

    /// <summary>The place's own light and air, or the match's as they are today.</summary>
    public void Show(bool on)
    {
        isOn = on;
        light.Air.Environment = on ? sky.Air : todays;
        sky.ShowClouds(on);
        Set(Setting);
        FollowSun();
    }

    /// <summary>Another of the three. Without the place's own light only how the picture's edges are drawn is left of it.</summary>
    public void Set(PlaceAir setting)
    {
        Setting = setting;
        LightSettings.Use(view, sky.Air, setting);
        var sun = light.Sun;
        // The sky has the sun's place and light of its own: read from the engine's, all of its light would be worked out anew whenever a cloud dims that.
        sun.SkyMode = isOn ? DirectionalLight3D.SkyModeEnum.LightOnly : todaysSkyMode;
        LightSettings.Reach(sun, isOn ? ShadowMetres : todaysReach, NextPartMetres, ThirdPartMetres);
    }

    /// <summary>Holds the clouds' shadows where they are, for pictures that are to be alike.</summary>
    public bool IsStill { get; set; }

    /// <summary>One frame more: the finest shadows reach as far as what the camera looks at, the cloud's dome goes with it, and the clouds' shadows go on.</summary>
    public void LookFrom(PlaceCamera camera, double delta)
    {
        sky.Follow(camera.Node.Position);
        if (!IsStill)
        {
            (gone.X, gone.Z) = (gone.X + (HighlandWeather.Speed.X * delta), gone.Z + (HighlandWeather.Speed.Z * delta));
        }

        // The silo and the figure are lit by the sun itself: it is as strong as where one looks, and the ground's shaders reckon from there.
        var left = isOn ? HighlandWeather.Left(maps.Field, camera.LooksAt.X, camera.LooksAt.Z, gone, take) : 1;
        var share = SunShare.At(energy, left, 1);
        light.Sun.LightEnergy = share.Energy;
        maps.Cloud(new Vector2((float)gone.X, (float)gone.Z), isOn ? take : 0, share);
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
        sky.ShowTime(hour, light.Sun.Basis.Z.Normalized(), todays.AmbientLightColor);
        (energy, take) = (hour.SunEnergy, CloudsTake * (1 - Night));
    }

    /// <summary>Lets the ground's own hills stand in this sun's way, in the place's own light alone.</summary>
    private void FollowSun() => maps.Follow(light.Sun.Basis.Z.Normalized(), isOn);

    /// <summary>All of the engine's settings that it has changed are the project's again.</summary>
    public void Dispose()
    {
        LightSettings.GiveBack();
        sky.Dispose();
        light.Dispose();
    }
}
