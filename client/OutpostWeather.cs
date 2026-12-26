using Godot;

namespace Gametest.Client;

/// <summary>
/// Rain over the bench's page of the outpost: a low grey sky, haze between one house and the next, and little of the sun. It is laid over the highland place's own light, and only for the page: in the match the weather is the rules'.
/// </summary>
internal sealed class OutpostWeather : IDisposable
{
    // How much of the sun comes through, and how thick the haze is.
    private const float SunLeft = 0.1f;
    private const float Haze = 0.0042f;

    private static readonly Color GreyDay = new(0.47f, 0.5f, 0.53f);
    private static readonly Color GreyNight = new(0.16f, 0.2f, 0.28f);
    private readonly ProceduralSkyMaterial cover = new() { SunAngleMax = 0, SkyCurve = 0.25f, GroundCurve = 0.05f };
    private readonly Sky low;
    private Sky? high;
    private bool rains;

    /// <summary>The weather, clear.</summary>
    public OutpostWeather() => low = new Sky { SkyMaterial = cover, RadianceSize = Sky.RadianceSizeEnum.Size64 };

    /// <summary>It rains or not; called when the light has been set for its hour.</summary>
    public void Show(bool on, PlaceLight light)
    {
        rains = on;
        var air = light.Air;
        high ??= air.Sky;
        air.Sky = on ? low : high;
        (air.FogDensity, air.FogSkyAffect, air.FogAerialPerspective, air.FogSunScatter) = on ? (Haze, 0.94f, 0.0f, 0.0f) : (0.00022f, 0f, 0.7f, 0.12f);
        if (light.Sun.GetParent()?.GetNodeOrNull<MeshInstance3D>("Clouds") is { } clouds)
        {
            clouds.Visible = !on;
        }

        if (on)
        {
            var tone = GreyDay.Lerp(GreyNight, light.Night);
            (cover.SkyTopColor, cover.SkyHorizonColor, cover.GroundHorizonColor, cover.GroundBottomColor) = (tone.Darkened(0.18f), tone.Lightened(0.12f), tone.Darkened(0.45f), tone.Darkened(0.7f));
            air.FogLightColor = GreyDay.Lerp(GreyNight, light.Night);
            air.AmbientLightColor = GreyDay.Lerp(GreyNight, light.Night);
            air.AmbientLightSkyContribution = 0.75f;
            air.AmbientLightEnergy *= 0.95f;
        }
    }

    /// <summary>One frame more: the sun's strength is set anew in each.</summary>
    public void Follow(PlaceLight light)
    {
        if (rains)
        {
            light.Sun.LightEnergy *= SunLeft;
        }
    }

    public void Dispose()
    {
        low.Dispose();
        cover.Dispose();
    }
}
