using Gametest.Generators;
using Gametest.Rules;
using Godot;

namespace Gametest.Client;

/// <summary>
/// The match's sun, sky and air in the highland's look, at the hour and in the weather that the rules have. The match sets its own first, in every frame, and what is changed here is changed after that; so when this is
/// switched off all is as it was.
/// </summary>
internal sealed class LandLight : IDisposable
{
    // The shadows of clouds take so much of the sun at the most.
    private const float CloudsTake = 0.5f;

    // Shadows as pale as this are not drawn: nobody would see them, and they cost as much as dark ones.
    private const float NoShade = 0.01f;

    // The first part of the sun's shadow map covers what the camera is near; and where the next two begin.
    private const float BehindMetres = 1.6f;
    private const float NextPartMetres = 15;
    private const float ThirdPartMetres = 50;

    // The sky is worked out anew when the sun has gone a tenth of a degree, and the ground's own hills' shadows somewhat more seldom.
    private const uint SkyEveryMs = 4_000;
    private const uint HillsEveryMs = 6_000;
    private const float SkyEveryShare = 0.02f;

    // Haze that has come before its clouds gives so much less light.
    private const float EarlyHazePales = 0.28f;

    // The camera sees as far as the mountains stand.
    private const float FarMetres = 9_500;

    // The giant's light: the sun's, off clouds and ice.
    private static readonly Color GiantColour = new(1f, 0.93f, 0.82f);

    // By its gloss the ground's shader tells the sun from the light that the land gives back, so it has always a little: nobody sees so little.
    private const float LeastShine = 0.001f;

    // So much of the night's colour is taken away.
    private const float NightPales = 0.25f;

    // Light from the open land comes from the side that is turned from the sun, so high over the horizon: with the sun low it is the sky's there, and with the sun high the ground's.
    private const float FillDegrees = 9;
    private static readonly Color SkyFills = new(0.8f, 0.87f, 1);
    private static readonly Color GroundFills = new(1, 0.92f, 0.78f);

    /// <summary>
    /// The engine's layer that people and things are drawn on, as everything is that says nothing else; and the one for the land and what grows on it, which gets none of the light that it throws back itself; but for the ground that Terrain3D draws, which takes a little of it all the same.
    /// </summary>
    public const uint ThingsLayer = 1;

    /// <summary>See <see cref="ThingsLayer"/>.</summary>
    public const uint LandLayer = 2;

    private readonly WorldEnvironment world;
    private readonly DirectionalLight3D sun;
    private readonly Camera3D camera;
    private readonly PlaceMaps maps;
    private readonly SunLeft left;
    private readonly HighlandSky sky;
    private readonly DirectionalLight3D fill = new() { Name = "Fill", ShadowEnabled = false, LightSpecular = 0, LightCullMask = ThingsLayer, SkyMode = DirectionalLight3D.SkyModeEnum.LightOnly, Visible = false };
    private readonly Godot.Environment old;
    private readonly (float Far, float Reach, float Split1, float Split2, float Split3, float Bias, float NormalBias, float Blur, float Fade, float Dark, float Shine, bool Blend, DirectionalLight3D.ShadowMode Mode, DirectionalLight3D.SkyModeEnum Sky) before;
    private (double X, double Z) gone = (280, 500);
    private Vector2 gusts;
    private LandWeather? weather;
    private (uint Day, LandWeather Weather)? shownSky;
    private (uint Day, bool IsGiant)? shownHills;
    private float energy;
    private float take;

    /// <summary>The light of a match; nothing is changed before <see cref="Show"/>.</summary>
    public LandLight(Node parent, WorldEnvironment world, DirectionalLight3D sun, Camera3D camera, PlaceMaps maps, LandHorizon horizon)
    {
        (this.world, this.sun, this.camera, this.maps, left, old) = (world, sun, camera, maps, new SunLeft(horizon), world.Environment);
        before = (camera.Far, sun.DirectionalShadowMaxDistance, sun.DirectionalShadowSplit1, sun.DirectionalShadowSplit2, sun.DirectionalShadowSplit3, sun.ShadowBias, sun.ShadowNormalBias, sun.ShadowBlur,
            sun.DirectionalShadowFadeStart, sun.ShadowOpacity, sun.LightSpecular, sun.DirectionalShadowBlendSplits, sun.DirectionalShadowMode, sun.SkyMode);
        sky = new HighlandSky(parent, maps);
        sky.ShowClouds(false);
        parent.AddChild(fill);
    }

    /// <summary>Whether it is the highland's light that is shown.</summary>
    public bool IsOn { get; private set; }

    /// <summary>How low the sun is: 0 by day, 1 when it touches the horizon.</summary>
    public float Low => sky.Low;

    /// <summary>How far into the night it is.</summary>
    public float Night => sky.Night;

    /// <summary>
    /// How high the light stands that the ground casts shadows from, in degrees. By night it is straight up, for then the ground casts none: the giant's light is weak, its hills are shaded by a map of their own, and to draw
    /// all the ground once more took a tenth of a frame. People, stones and what is built cast theirs.
    /// </summary>
    public float ShinesFrom { get; private set; } = 90;

    /// <summary>The weather as it is just now, on its way from one to another.</summary>
    public LandWeather Weather => weather ?? LandWeather.Of(0);

    /// <summary>How thick mist lies in the hollows: the weather's, and the evening's own.</summary>
    public float Misty { get; private set; }

    /// <summary>The colour of the haze, as the light sees it.</summary>
    public Vector3 Haze { get; private set; }

    /// <summary>The air, for trials.</summary>
    internal Godot.Environment Air => sky.Air;

    /// <summary>Holds clouds and wind where they are, for pictures that are to be alike.</summary>
    public bool IsStill { get; set; }

    /// <summary>What weather it is next is all there at once, and nothing drifts: for pictures.</summary>
    internal void Hurry()
    {
        (IsStill, weather, shownSky, shownHills) = (true, null, null, null);
        left.Forget();
    }

    /// <summary>The highland's light, as this quality has it; or with null the match's own again.</summary>
    public void Show(LandQuality? quality)
    {
        IsOn = quality is not null;
        world.Environment = IsOn ? sky.Air : old;
        sky.ShowClouds(IsOn);
        fill.Visible = false;
        (shownSky, shownHills) = (null, null);
        left.Forget();
        if (quality is null)
        {
            LightSettings.GiveBack();
            LightSettings.GiveBack(camera.GetViewport());
            camera.Far = before.Far;
            (sun.DirectionalShadowMaxDistance, sun.DirectionalShadowSplit1, sun.DirectionalShadowSplit2, sun.DirectionalShadowSplit3) = (before.Reach, before.Split1, before.Split2, before.Split3);
            (sun.ShadowBias, sun.ShadowNormalBias, sun.ShadowBlur, sun.DirectionalShadowFadeStart) = (before.Bias, before.NormalBias, before.Blur, before.Fade);
            (sun.ShadowOpacity, sun.LightSpecular) = (before.Dark, before.Shine);
            (sun.DirectionalShadowBlendSplits, sun.DirectionalShadowMode, sun.SkyMode) = (before.Blend, before.Mode, before.Sky);
            return;
        }

        LightSettings.Use(camera.GetViewport(), sky.Air, quality.Air);
        LightSettings.Reach(sun, quality.Shadows, NextPartMetres, ThirdPartMetres, quality.FourShadows);
        (sky.Air.GlowEnabled, sky.Air.GlowIntensity, sky.Air.GlowStrength, sky.Air.GlowBloom) = (quality.Glows, 0.5f, 0.9f, 0);
        (sky.Air.GlowHdrThreshold, sky.Air.GlowHdrScale, sky.Air.GlowBlendMode) = (1.15f, 1.6f, Godot.Environment.GlowBlendModeEnum.Softlight);
        sun.SkyMode = DirectionalLight3D.SkyModeEnum.LightOnly;
        camera.Far = FarMetres;
    }

    /// <summary>The light of this hour in this weather. The sun has the place that the match has just given it.</summary>
    public void Light(uint dayMs, byte rulesWeather, double delta)
    {
        if (!IsOn)
        {
            return;
        }

        var to = LandWeather.Of(rulesWeather);
        var now = weather?.Towards(to, delta) ?? to;
        weather = now;
        var hour = DayLight.At(dayMs);
        // At night the giant is what shines: the one light of the scene comes from there then. The match turns it back to the sun in every frame.
        var giant = RingedGiant.NightLight(hour);
        var toSun = giant > 0 ? new Vector3(hour.ToSun.X, hour.ToSun.Y, hour.ToSun.Z) : sun.Basis.Z.Normalized();
        if (giant > 0)
        {
            sun.Basis = Basis.LookingAt(-HighlandSky.Giant, Vector3.Up);
            sun.LightColor = Under(GiantColour, now);
        }
        else
        {
            // The match has just given it its hour's own.
            sun.LightColor = Under(new Color(hour.Sun.Red * HighlandSky.Star.R, hour.Sun.Green * HighlandSky.Star.G, hour.Sun.Blue * HighlandSky.Star.B), now);
        }

        if (shownSky is not { } last || Off(dayMs, last.Day) >= SkyEveryMs || Changed(last.Weather, now))
        {
            shownSky = (dayMs, now);
            ShowSky(hour, toSun, now);
        }

        if (shownHills is not { } hills || hills.IsGiant != (giant > 0) || (giant <= 0 && Off(dayMs, hills.Day) >= HillsEveryMs))
        {
            shownHills = (dayMs, giant > 0);
            maps.Follow(giant > 0 ? HighlandSky.Giant : toSun, true);
        }

        ShowFill(hour, toSun, now);
        sky.Air.FogDensity = now.FogDensity;
        (energy, take) = ((giant > 0 ? giant : hour.SunEnergy) * now.Sun, CloudsTake * (1 - sky.Night) * (1 - now.Overcast));
        sun.ShadowEnabled = (hour.SunShines || giant > 0) && now.Shade > NoShade;
        // Under a closed sky the light comes from all of it: nothing casts an outline on the ground, and what is wet shines of the sky and not of a sun.
        (sun.ShadowOpacity, sun.ShadowBlur) = (now.Shade, 1 + (4 * now.Overcast));
        ShinesFrom = giant > 0 ? 90 : hour.ElevationDegrees;
        sun.LightSpecular = Math.Max(before.Shine * (1 - now.Overcast), LeastShine);
    }

    /// <summary>One frame more: the finest shadows reach as far as what the camera looks at, and clouds and gusts go on with the wind.</summary>
    /// <param name="looksAt">What the camera looks at.</param>
    /// <param name="delta">The time since the last frame.</param>
    public void Follow(Vector3 looksAt, double delta)
    {
        sky.Follow(camera.GlobalPosition);
        if (!IsStill)
        {
            (gone.X, gone.Z) = (gone.X + (HighlandWeather.Speed.X * delta), gone.Z + (HighlandWeather.Speed.Z * delta));
            gusts += new Vector2(0.92f, 0.39f) * (float)(delta * 4.2 * Math.Sqrt(Weather.Wind));
        }

        // What the sun itself lights, as people and the silo, is lit as much as where one looks: with that everything goes into the evening that does not know the ground's own hills. The ground's shaders reckon from there.
        var toSun = sun.Basis.Z.Normalized();
        var hills = left.Follow(looksAt.X, looksAt.Z, (toSun.X, toSun.Y, toSun.Z), ShinesFrom, delta);
        var share = SunShare.At(energy, HighlandWeather.Left(maps.Field, looksAt.X, looksAt.Z, gone, take), hills);
        sun.LightEnergy = share.Energy;
        maps.Cloud(new Vector2((float)gone.X, (float)gone.Z), take, share);
        maps.TellAll(Names.GustsGone, gusts);
        var part = Math.Clamp(camera.GlobalPosition.DistanceTo(looksAt) + BehindMetres, 2, NextPartMetres - 1) / sun.DirectionalShadowMaxDistance;
        if (!Mathf.IsEqualApprox(part, sun.DirectionalShadowSplit1))
        {
            sun.DirectionalShadowSplit1 = part;
        }
    }

    public void Dispose()
    {
        if (IsOn)
        {
            LightSettings.GiveBack();
            LightSettings.GiveBack(camera.GetViewport());
        }

        fill.QueueFree();
        sky.Dispose();
    }

    /// <summary>A light's colour under this weather's sky: see <see cref="LandWeather.Hue"/>.</summary>
    private Color Under(Color light, LandWeather now)
    {
        if (now.Overcast <= 0)
        {
            return light;
        }

        var own = light.SrgbToLinear();
        var (red, green, blue) = now.Hue((own.R, own.G, own.B), sky.Low * (1 - sky.Night));
        return new Color(red, green, blue).LinearToSrgb();
    }

    private static uint Off(uint one, uint other) => one > other ? one - other : other - one;

    private static bool Changed(LandWeather one, LandWeather other) =>
        Math.Abs(one.Overcast - other.Overcast) > SkyEveryShare || Math.Abs(one.Wet - other.Wet) > SkyEveryShare || Math.Abs(one.Mist - other.Mist) > SkyEveryShare
        || Math.Abs(one.Rain - other.Rain) > SkyEveryShare || Math.Abs(one.Wind - other.Wind) > SkyEveryShare || Math.Abs(one.FogDensity - other.FogDensity) > 1e-6f;

    /// <summary>The light that the open land gives back to who stands on it.</summary>
    private void ShowFill(SkyLight hour, Vector3 toSun, LandWeather now)
    {
        fill.LightEnergy = now.Fill(hour.ElevationDegrees);
        fill.Visible = fill.LightEnergy > 0;
        if (!fill.Visible)
        {
            return;
        }

        fill.LightColor = Under(SkyFills.Lerp(GroundFills, Math.Clamp(hour.ElevationDegrees / 40, 0, 1)), now);
        var away = new Vector2(toSun.X, toSun.Z).Normalized() * Mathf.Cos(Mathf.DegToRad(FillDegrees));
        fill.Basis = Basis.LookingAt(new Vector3(away.X, -Mathf.Sin(Mathf.DegToRad(FillDegrees)), away.Y), Vector3.Up);
    }

    private void ShowSky(SkyLight hour, Vector3 toSun, LandWeather now)
    {
        sky.ShowTime(hour, toSun, old.AmbientLightColor);
        var air = sky.Air;
        // Under a grey sky the light comes from all of it, and the haze is as grey.
        var grey = new Color(0.63f, 0.66f, 0.69f).Lerp(new Color(0.3f, 0.36f, 0.5f), Math.Min(2 * sky.Night, 1));
        air.FogLightColor = air.FogLightColor.Lerp(grey, now.Overcast);
        // At noon the ground throws back so much that the eye closes a little.
        air.TonemapExposure *= Mathf.Lerp(1, 0.7f, Math.Clamp((hour.ElevationDegrees - 24) / 34, 0, 1) * (1 - now.Overcast));
        // The night's blue is taken down some: grey stones would be violet beside the grass. Just as much light is left.
        var ambient = air.AmbientLightColor.SrgbToLinear();
        var pale = ambient.Luminance;
        air.AmbientLightColor = ambient.Lerp(new Color(pale, pale, pale), NightPales * sky.Night).LinearToSrgb();
        // The rules' haze is there at once, before the clouds have closed. Until they have, it is darker than they are: else the horizon would be the brightest there is, under a sky that is closing.
        var early = (1 - Math.Min(WeatherLook.Of(0).FogDensity / now.FogDensity, 1)) * (1 - now.Overcast);
        air.FogLightEnergy *= 1 - (EarlyHazePales * early);
        // Towards a low sun the air itself glows; nothing more of what is in it is hidden by that.
        // Where one stands in the shade the sun is weak in the scene, and this glow with it. It is not to be made up for here: the haze scatters every light there is, and the one from the other side has lost nothing.
        air.FogSunScatter = (0.12f + (0.2f * sky.Low * (1 - sky.Night))) * (1 - now.Overcast) * (1 - early);
        // In thick fog the sky itself is gone, and what is over the haze is the overcast's own doing; until that is there the fog hides the sky.
        air.FogSkyAffect = now.FogDensity > 0.01f ? 1 - now.Overcast : 0;
        air.FogAerialPerspective = 0.7f * (1 - now.Overcast);
        sky.Tell(Names.Overcast, now.Overcast);
        // Rain's cloud is so thick that less light comes down through it.
        air.FogLightEnergy *= 1 - (0.42f * now.Rain * (1 - sky.Night));
        air.AmbientLightEnergy *= 1 + (((0.5f * sky.Night) - 0.12f) * now.Rain);
        var haze = air.FogLightColor.SrgbToLinear() * air.FogLightEnergy;
        sky.Tell(Names.OvercastColour, new Vector3(haze.R, haze.G, haze.B));
        maps.TellAll(Names.Wet, now.Wet);
        maps.TellAll(Names.Raining, now.Rain);
        // In the evening some of it comes up out of the valley by itself, and stays for the night.
        Misty = Math.Max(now.Mist, 0.34f * Math.Clamp((2 * sky.Low) - 1, 0, 1));
        Haze = new Vector3(haze.R, haze.G, haze.B);
        maps.TellAll(Names.Haze, new Vector4(haze.R, haze.G, haze.B, now.FogDensity));
        maps.TellAll(Names.HazeGlows, (hour.SunEnergy * air.FogSunScatter * new Vector3(hour.Sun.Red, hour.Sun.Green * HighlandSky.Star.G, hour.Sun.Blue * HighlandSky.Star.B)));
        maps.TellAll(Names.ToSun, toSun);
        maps.TellAll(Names.ClosedSky, now.Overcast);
        maps.TellAll(Names.Misty, Misty);
        // What the evening brings lies in the sheet alone: spread over the far ground it would shine there like water.
        maps.TellAll(Names.MistyAfar, now.Mist);
        // Low down the light is less than up in the air that one looks through.
        maps.TellAll(Names.MistColour, Haze * (1 - (0.4f * sky.Low * (1 - now.Overcast))));
        maps.TellAll(Names.Windy, now.Wind);
    }

    // The shaders' names, kept: a text given instead would make a name each time.
    private static class Names
    {
        public static readonly StringName Overcast = "overcast";
        public static readonly StringName OvercastColour = "overcast_colour";
        public static readonly StringName Wet = "wet";
        public static readonly StringName Raining = "raining";
        public static readonly StringName Haze = "haze";
        public static readonly StringName HazeGlows = "haze_glows";
        public static readonly StringName ToSun = "to_sun";
        public static readonly StringName ClosedSky = "closed_sky";
        public static readonly StringName Misty = "misty";
        public static readonly StringName MistyAfar = "misty_afar";
        public static readonly StringName MistColour = "mist_colour";
        public static readonly StringName Windy = "windy";
        public static readonly StringName GustsGone = "gusts_gone";
    }
}
