using Gametest.Logic;

namespace Gametest.Rules.Sounds;

/// <summary>What stands in the world and is heard: the outpost, what works in the distance, and the buoys.</summary>
public sealed class PlaceSounds
{
    /// <summary>How long a buoy that hears one is quiet between two calls.</summary>
    public const double BuoyEverySeconds = 9;

    // The outpost's own strengths. No rule has them: the AI's first ones, on the rules' scale.
    private const int HumStrength = 40;
    private const int GeneratorStrength = 55;
    private const int FlagStrength = 18;

    // Where the shed with the generator and the mast with the flag line stand from the outpost's middle, in metres: as the outpost's plan has them (OutpostPlan, plots "shed" and "mast").
    private static readonly (double X, double Z) Shed = (-23.5, 5);
    private static readonly (double X, double Z) Mast = (-17.5, 11.2);

    private readonly Dictionary<int, double> _called = [];

    /// <summary>The loops of what stands in the world.</summary>
    /// <param name="seen">What the client knows.</param>
    /// <returns>The loops.</returns>
    public static IEnumerable<SoundLayer> Loops(SoundSeen seen)
    {
        ArgumentNullException.ThrowIfNull(seen);
        var all = seen.Sites.Select(s => Site(s, seen));
        if (seen.Outpost is { } at)
        {
            var wind = WeatherSounds.Wind(seen.Weather, seen.HeightMetres, seen.DayMs, seen.Seconds);
            all = all.Concat(
            [
                Standing(Sound.OutpostHum, at, HumStrength, seen, "outpost-hum"),
                Standing(Sound.Generator, From(at, Shed), GeneratorStrength, seen, "generator"),
                Standing(Sound.FlagLine, From(at, Mast), FlagStrength, seen, "flag-line", (14 * wind) - 8, 0.8 + (0.4 * wind)),
            ]);
        }

        return all.OfType<SoundLayer>();
    }

    /// <summary>The calls of the buoys that begin to hear the player now, or have heard it for a while.</summary>
    /// <param name="seen">What the client knows.</param>
    /// <returns>What begins now.</returns>
    public IReadOnlyList<SoundLayer> Blows(SoundSeen seen)
    {
        ArgumentNullException.ThrowIfNull(seen);
        var calls = new List<SoundLayer>();
        foreach (var buoy in seen.Buoys)
        {
            if (!buoy.Hears)
            {
                _called.Remove(buoy.Id);
                continue;
            }

            if (_called.TryGetValue(buoy.Id, out var last) && seen.Seconds - last < BuoyEverySeconds)
            {
                continue;
            }

            _called[buoy.Id] = seen.Seconds;
            var metres = buoy.Place.Metres;
            if (Loudness.At(SensorText.ShownWithinCm / 100.0, metres) is { } heard)
            {
                calls.Add(new SoundLayer(Sound.BuoyCall, heard - 5, buoy.Place, 1, Air.CutoffHz(metres, seen.Weather), Air.DelayMs(metres)));
            }
        }

        return calls;
    }

    // Of what is far away the server tells that it is heard and roughly where, and not how strong it is: it is played near the
    // edge of hearing, a little weaker the farther it is.
    private static SoundLayer? Site(SiteSeen site, SoundSeen seen)
    {
        var metres = site.Place.Metres;
        var heard = site.Strength > 0
            ? Loudness.At(Loudness.ReachMetres(site.Strength, seen.Conditions), metres)
            : Loudness.EdgeLufs + 5 - (3 * Math.Min(metres / 1000, 2));
        return heard is { } lufs
            ? new SoundLayer(Sound.WorkFar, lufs, site.Place, 1, Air.CutoffHz(metres, seen.Weather), 0, $"site-{site.Id}")
            : null;
    }

    private static SoundPlace From(SoundPlace at, (double X, double Z) there) => new(at.X + there.X, at.Z + there.Z);

    private static SoundLayer? Standing(Sound sound, SoundPlace place, int strength, SoundSeen seen, string key, double db = 0, double pitch = 1) =>
        Loudness.At(Loudness.ReachMetres(strength, seen.Conditions), place.Metres) is { } heard
            ? new SoundLayer(sound, heard + db, place, pitch, Air.CutoffHz(place.Metres, seen.Weather), 0, key)
            : null;
}
