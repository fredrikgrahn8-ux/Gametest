using Gametest.Logic;

namespace Gametest.Rules.Sounds;

/// <summary>
/// The ear: what the client knows goes in, one look after another, and what is to be heard comes out. The same looks always
/// give the same sounds. The engine only plays them.
/// </summary>
public sealed class Soundscape
{
    /// <summary>A look that comes later than this after the last is a new beginning: nothing that happened in between is made up.</summary>
    public const double LongestStepSeconds = 0.5;

    /// <summary>How much of the rest gives way to the alarm.</summary>
    public const double DuckDb = 7;

    /// <summary>The ear gets used to work and to an alarm that go on: they fall back by this much, over about twenty seconds.</summary>
    public const double UsedToDb = 5;

    private const double UsedToAfterSeconds = 4;
    private const double UsedToInSeconds = 7;

    private readonly Dictionary<string, double> _since = [];
    private readonly StepSounds _own = new();
    private readonly Dictionary<int, StepSounds> _walkers = [];
    private readonly BreathSounds _breath = new();
    private readonly WorkSounds _work = new();
    private readonly PlaceSounds _places = new();
    private SoundSeen? _before;
    private double _nextDrip = 4;
    private int _drips;

    /// <summary>What is to be heard now.</summary>
    /// <param name="seen">What the client knows now.</param>
    /// <returns>The loops that run and the blows that begin.</returns>
    public SoundFrame Hear(SoundSeen seen)
    {
        ArgumentNullException.ThrowIfNull(seen);
        if (seen.IsSilent)
        {
            // It listens all the same, as if it were heard: so nothing that is old by then bursts out when it is again.
            Listen(seen with { OtherHears = false });
            return SoundFrame.Silence;
        }

        return Listen(seen);
    }

    private SoundFrame Listen(SoundSeen seen)
    {
        var before = _before ?? seen;
        var seconds = Math.Clamp(seen.Seconds - before.Seconds, 0, LongestStepSeconds);
        _before = seen;

        IEnumerable<SoundLayer> loops = UsedTo([.. WorkSounds.Loops(seen), .. AlarmSounds.Loops(seen)], seen.Seconds).Concat(FightSounds.Loops(seen));
        List<SoundLayer> blows =
        [
            .. _own.Own(seen, seconds),
            .. _breath.Take(seen, seconds),
            .. _work.Blows(before, seen, seconds),
            .. HandSounds.Blows(before, seen),
            .. OwnShot(before, seen),
            .. FightSounds.Of(before, seen),
        ];
        if (seen.IsHeard && !before.OtherHears)
        {
            // This window played only its own until now, and the other one the rest: what called there has called.
            _places.Blows(before);
        }

        if (!seen.OwnOnly)
        {
            loops = loops.Concat(WeatherSounds.Loops(seen)).Concat(PlaceSounds.Loops(seen));
            blows.AddRange(_places.Blows(seen));
            blows.AddRange(Walkers(seen, seconds));
            blows.AddRange(Drips(seen, seconds));
        }

        return Ducked([.. loops], blows);
    }

    /// <summary>What the land around gives back: a valley when it rises on at least three sides of eight.</summary>
    /// <param name="heightMetres">The ground's height at a place, in metres from the player.</param>
    /// <returns>Open or valley.</returns>
    public static Terrain TerrainOf(Func<double, double, double> heightMetres)
    {
        ArgumentNullException.ThrowIfNull(heightMetres);
        const double away = 260;
        const double rise = 18;
        var here = heightMetres(0, 0);
        var sides = Enumerable.Range(0, 8).Count(i => heightMetres(away * Math.Cos(i * Math.PI / 4), away * Math.Sin(i * Math.PI / 4)) - here > rise);
        return sides >= 3 ? Terrain.Valley : Terrain.Open;
    }

    private static IEnumerable<SoundLayer> OwnShot(SoundSeen before, SoundSeen seen)
    {
        var fresh = seen.Shot.Id > before.Shot.Id && (seen.Shot.Place is null || !seen.OwnOnly);
        return fresh ? ShotSounds.Of(seen.Shot, seen) : [];
    }

    // While the alarm is loud the rest stands back, the interface apart.
    private static SoundFrame Ducked(List<SoundLayer> loops, List<SoundLayer> blows)
    {
        var alarm = loops.Where(l => l.Key == "alarm").Select(l => l.Lufs).DefaultIfEmpty(Loudness.EdgeLufs).Max();
        var down = Math.Clamp((alarm - Loudness.EdgeLufs - 6) / 14, 0, 1) * DuckDb;
        return down <= 0 ? new SoundFrame(loops, blows) : new SoundFrame([.. loops.Select(Lower)], [.. blows.Select(Lower)]);

        SoundLayer Lower(SoundLayer layer) =>
            layer.Sound == Sound.Alarm || SoundBank.Of(layer.Sound).Group == SoundGroup.Interface ? layer : layer with { Lufs = layer.Lufs - down };
    }

    private List<SoundLayer> UsedTo(List<SoundLayer> loops, double now)
    {
        foreach (var gone in _since.Keys.Except(loops.Select(l => l.Key), StringComparer.Ordinal).ToList())
        {
            _since.Remove(gone);
        }

        return loops.ConvertAll(l =>
        {
            _since.TryAdd(l.Key, now);
            var after = Math.Max(0, now - _since[l.Key] - UsedToAfterSeconds);
            return l with { Lufs = l.Lufs - (UsedToDb * (1 - Math.Exp(-after / UsedToInSeconds))) };
        });
    }

    private IEnumerable<SoundLayer> Walkers(SoundSeen seen, double seconds)
    {
        foreach (var gone in _walkers.Keys.Except(seen.Walkers.Select(w => w.Id)).ToList())
        {
            _walkers.Remove(gone);
        }

        foreach (var walker in seen.Walkers)
        {
            if (!_walkers.TryGetValue(walker.Id, out var steps))
            {
                _walkers[walker.Id] = steps = new StepSounds();
            }

            foreach (var layer in steps.Of(walker, seen, seconds))
            {
                yield return layer;
            }
        }
    }

    // In the fog everything else draws back, and now and then a drop falls close by.
    private IEnumerable<SoundLayer> Drips(SoundSeen seen, double seconds)
    {
        if (seen.Weather != Weather.Fog)
        {
            yield break;
        }

        _nextDrip -= seconds;
        if (_nextDrip > 0)
        {
            yield break;
        }

        _drips++;
        _nextDrip = 5 + (4 * Math.Sin(_drips * 2.1)) + 1;
        yield return new SoundLayer(Sound.FogDrip, -43, new SoundPlace(3 * Math.Cos(_drips * 2.4), 3 * Math.Sin(_drips * 2.4)), 1 + (0.12 * Math.Sin(_drips * 1.3)));
    }
}
