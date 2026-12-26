using Gametest.Logic;

namespace Gametest.Rules.Sounds;

/// <summary>Wind, rain, fog and night: what is always there, and leaves room for the rest. The figures are the AI's first ones.</summary>
public static class WeatherSounds
{
    private const double CalmestLufs = -52;
    private const double SilentUnder = 0.02;
    private const double MetalHeardMetres = 30;

    /// <summary>
    /// How hard it blows, 0 to 1: little in fog, much in rain, more the higher one stands, a little less at night, and
    /// always in gusts that come and go over a quarter of a minute.
    /// </summary>
    /// <param name="weather">The weather.</param>
    /// <param name="heightMetres">The height over the sea.</param>
    /// <param name="dayMs">The time of day.</param>
    /// <param name="seconds">The time, for the gusts.</param>
    /// <returns>The strength of the wind.</returns>
    public static double Wind(Weather weather, double heightMetres, uint dayMs, double seconds)
    {
        var strong = weather switch
        {
            Weather.Fog => 0.12,
            Weather.Rain => 0.55,
            _ => 0.32,
        };
        strong += Math.Clamp((heightMetres - 60) / 140, 0, 1) * (weather == Weather.Fog ? 0.1 : 0.35);
        strong *= DayClock.IsNight(dayMs) ? 0.8 : 1;
        var gust = (Math.Sin(seconds * 2 * Math.PI / 17) + (0.6 * Math.Sin((seconds * 2 * Math.PI / 7.3) + 1)) + (0.4 * Math.Sin((seconds * 2 * Math.PI / 29) + 2))) / 2;
        return Math.Clamp(strong * (1 + (0.35 * gust)), 0, 1);
    }

    /// <summary>The loops of the weather now.</summary>
    /// <param name="seen">What the client knows.</param>
    /// <returns>The loops.</returns>
    public static IEnumerable<SoundLayer> Loops(SoundSeen seen)
    {
        ArgumentNullException.ThrowIfNull(seen);
        var wind = Wind(seen.Weather, seen.HeightMetres, seen.DayMs, seen.Seconds);
        var all = WindLoops(seen, wind);
        if (seen.Weather == Weather.Rain)
        {
            all = all.Concat(RainLoops(seen));
        }
        else if (DayClock.IsNight(seen.DayMs))
        {
            all = all.Append(new SoundLayer(Sound.NightAir, -50, Key: "night"));
        }

        return all;
    }

    private static IEnumerable<SoundLayer> WindLoops(SoundSeen seen, double wind)
    {
        // The low wind is there in every weather; the edge comes over a third, and the hood shakes over a half.
        yield return new SoundLayer(Sound.WindLow, CalmestLufs + (18 * wind), Pitch: 0.92 + (0.16 * wind), CutoffHz: seen.Weather == Weather.Fog ? 900 : Air.OpenHz, Key: "wind-low");
        var edge = (wind - 0.3) / 0.7;
        if (edge > SilentUnder)
        {
            yield return new SoundLayer(Sound.WindHigh, -56 + (24 * edge), Pitch: 0.9 + (0.25 * wind), Key: "wind-high");
        }

        var hood = (wind - 0.45) / 0.55;
        if (hood > SilentUnder)
        {
            yield return new SoundLayer(Sound.WindHood, -54 + (18 * hood), Key: "wind-hood");
        }

        // Steel and walls sing when one is close to them.
        var walls = Nearest(seen.Work?.Place, seen.Outpost);
        if (walls is { } place && wind > 0.25 && Loudness.At(45, place.Metres) is { } near)
        {
            yield return new SoundLayer(Sound.WindWalls, near - 14 + (14 * wind), place, 0.85 + (0.2 * wind), Air.CutoffHz(place.Metres, seen.Weather), Key: "wind-walls");
        }
    }

    private static IEnumerable<SoundLayer> RainLoops(SoundSeen seen)
    {
        yield return new SoundLayer(Sound.RainHood, -39, Key: "rain-hood");
        var stone = seen.Surface is Underfoot.Rock or Underfoot.Gravel;
        yield return new SoundLayer(Sound.RainGround, stone ? -40 : -36, CutoffHz: 9000, Key: "rain-ground");
        if (stone)
        {
            yield return new SoundLayer(Sound.RainStone, -40, Key: "rain-stone");
        }

        if (Nearest(seen.Work?.Place, seen.Outpost) is { } metal && Loudness.At(MetalHeardMetres, metal.Metres) is { } heard)
        {
            yield return new SoundLayer(Sound.RainMetal, heard, metal, Key: "rain-metal");
        }
    }

    private static SoundPlace? Nearest(SoundPlace? a, SoundPlace? b) => (a, b) switch
    {
        ({ } one, { } other) => one.Metres <= other.Metres ? one : other,
        _ => a ?? b,
    };
}
