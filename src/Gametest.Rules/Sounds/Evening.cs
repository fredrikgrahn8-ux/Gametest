using Gametest.Logic;
using Gametest.Logic.Things;
using Gametest.Logic.Work;

namespace Gametest.Rules.Sounds;

/// <summary>One part of <see cref="Evening"/>, with the name that is shown while it plays.</summary>
/// <param name="FromSeconds">When it begins.</param>
/// <param name="Name">Its name.</param>
public readonly record struct EveningPart(double FromSeconds, string Name);

/// <summary>
/// The evening in one minute, for the bench: the outpost, the walk in wind, fog and rain, the silo with its torch and its lock,
/// the alarm over the valley, the way home under the load. It is what a client would know, so it goes through the same ear as the match.
/// </summary>
public static class Evening
{
    /// <summary>How long it is.</summary>
    public const double Seconds = 66;

    private const uint DuskMs = DayClock.SunsetMs + 60_000;
    private static readonly SoundPlace Silo = new(1.6, -1.6);

    /// <summary>The parts in order.</summary>
    public static IReadOnlyList<EveningPart> Parts { get; } =
    [
        new(0, "Outpost: hum, generator, flag line; a tool is picked up"),
        new(5, "Out on gravel, the outpost falls behind"),
        new(11, "Grass, and the wind as one climbs"),
        new(17, "Running over rock, out of breath"),
        new(22, "Fog; a slow creep; the buoy hears you"),
        new(28, "Rain and mud"),
        new(33, "The torch is lit, burns and binds; the hatch"),
        new(39, "The lock is worked, and counts"),
        new(43.5, "The alarm, close by"),
        new(47, "The alarm, from farther and farther away"),
        new(52, "A shot over the valley"),
        new(54, "Bolts, and the tank comes loose"),
        new(57, "The lift, and it is set down"),
        new(60, "Home in the dusk under a heavy load"),
    ];

    /// <summary>What the client knows at a time of the evening.</summary>
    /// <param name="seconds">The time, from 0 to <see cref="Seconds"/>.</param>
    /// <returns>What it knows.</returns>
    public static SoundSeen At(double seconds) => seconds switch
    {
        < 17 => Outward(seconds),
        < 33 => InWeather(seconds),
        < 43.5 => AtTheSilo(seconds),
        < 54 => TheAlarm(seconds),
        _ => Homeward(seconds),
    };

    /// <summary>The part that plays at a time.</summary>
    /// <param name="seconds">The time.</param>
    /// <returns>Its name.</returns>
    public static string PartAt(double seconds) => Parts.Last(p => p.FromSeconds <= Math.Max(0, seconds)).Name;

    private static readonly ThingHeld Torch = new(1, ThingKind.Torch);

    private static SoundSeen Outward(double t) => new()
    {
        Seconds = t,
        Weather = Weather.Clear,
        HeightMetres = 60 + (12 * Math.Max(0, t - 8)),
        Ground = t < 11 ? GroundKind.Firm : GroundKind.Soft,
        Surface = t < 11 ? Underfoot.Gravel : Underfoot.Grass,
        SpeedMetresPerSecond = t < 5 ? 0 : 5,
        LoadKg = 4,
        Things = t < 2.5 ? [] : [Torch],
        Outpost = new SoundPlace(6, -8 - (Math.Max(0, t - 5) * 18)),
    };

    private static SoundSeen InWeather(double t)
    {
        var weather = t < 22 ? Weather.Clear : t < 28 ? Weather.Fog : Weather.Rain;
        var speed = t < 22 ? 8 : t < 28 ? 1.5 : 5;
        return new SoundSeen
        {
            Seconds = t,
            Weather = weather,
            HeightMetres = t < 22 ? 170 : 110,
            Ground = t < 22 ? GroundKind.Rock : GroundKind.Soft,
            Surface = t < 22 ? Underfoot.Rock : t < 28 ? Underfoot.Grass : Underfoot.Mud,
            SpeedMetresPerSecond = speed,
            LoadKg = t < 22 ? 24 : 4,
            Things = [Torch],
            Buoys = t is >= 22 and < 28 ? [new BuoySeen(1, new SoundPlace(-35, -20), t > 24)] : [],
        };
    }

    private static SoundSeen AtTheSilo(double t)
    {
        var casing = t < 38;
        return new SoundSeen
        {
            Seconds = t,
            Weather = Weather.Rain,
            HeightMetres = 80,
            Terrain = Terrain.Valley,
            Ground = GroundKind.Firm,
            Surface = Underfoot.Gravel,
            LoadKg = 4,
            Things = [Torch],
            Work = new SiloHeard
            {
                Place = Silo,
                Step = casing ? 0 : 1,
                Way = casing ? WorkWay.Safe : WorkWay.Fast,
                Working = t > 33.3 && t is < 37.4 or > 39,
                Done = casing ? 0 : 1,
                Binds = t is > 35.4 and < 36.6,

                // The ten seconds of the count in three.
                LockSeconds = t > 40.4 ? (43.5 - t) * 10 / 3.1 : null,
            },
        };
    }

    private static SoundSeen TheAlarm(double t)
    {
        var away = Math.Max(0, t - 45) * 45;
        return new SoundSeen
        {
            Seconds = t,
            Weather = Weather.Clear,
            HeightMetres = 80,
            Terrain = Terrain.Valley,
            Ground = GroundKind.Firm,
            Surface = Underfoot.Gravel,
            SpeedMetresPerSecond = t is > 45 and < 51 ? 8 : 0,
            LoadKg = 4,
            Things = [Torch],
            Work = new SiloHeard { Place = new SoundPlace(Silo.X, Silo.Z - away), Step = 1, Done = 1, Alarm = t < 51.5 },
            Shot = t < 52.4 ? default : new ShotSeen(1, ShotWeapon.Carbine, 400, ShotMuzzle.Plain),
        };
    }

    private static SoundSeen Homeward(double t)
    {
        var bolts = t < 57;
        var walks = t > 60.6 && t < 64.5;
        return new SoundSeen
        {
            Seconds = t,
            Weather = Weather.Clear,
            DayMs = DuskMs,
            HeightMetres = 80,
            Terrain = Terrain.Valley,
            Ground = GroundKind.Firm,
            Surface = Underfoot.Gravel,
            SpeedMetresPerSecond = walks ? 5 : 0,
            LoadKg = t < 60 ? 4 : 38,
            Things = [Torch],
            Shot = new ShotSeen(1, ShotWeapon.Carbine, 400, ShotMuzzle.Plain),
            Work = t < 60.6
                ? new SiloHeard
                {
                    Place = Silo,
                    Step = bolts ? 2 : 3,
                    Way = bolts ? WorkWay.Fast : WorkWay.Safe,
                    Working = t > 54.3 && t < 59.6,
                    Done = bolts ? 3 : t < 59.8 ? 7 : 15,
                }
                : null,
            Outpost = t < 60.6 ? null : new SoundPlace(-10, -120 + ((t - 60.6) * 16)),
        };
    }
}
