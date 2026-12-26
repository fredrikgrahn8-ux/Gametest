using Gametest.Logic;

namespace Gametest.Rules.Sounds;

/// <summary>The own breath: it comes after a while of running or carrying, and goes when one has stood. Only the player hears it.</summary>
public sealed class BreathSounds
{
    /// <summary>From here it is heard at all.</summary>
    public const double HeardFrom = 0.3;

    /// <summary>From here it is hard.</summary>
    public const double HardFrom = 0.65;

    private double _next;

    /// <summary>How spent one is, 0 to 1.</summary>
    public double Spent { get; private set; }

    /// <summary>The breath that begins now, if one does.</summary>
    /// <param name="seen">What the client knows.</param>
    /// <param name="seconds">How long since the last look.</param>
    /// <returns>One breath or nothing.</returns>
    public IEnumerable<SoundLayer> Take(SoundSeen seen, double seconds)
    {
        ArgumentNullException.ThrowIfNull(seen);
        Spent = Math.Clamp(Spent + (Effort(seen) * seconds), 0, 1);
        _next -= seconds;
        if (Spent < HeardFrom || _next > 0)
        {
            yield break;
        }

        var hard = Spent >= HardFrom;
        _next = hard ? 1.35 - (0.3 * Spent) : 3.4 - (1.2 * Spent);
        yield return new SoundLayer(hard ? Sound.BreathHard : Sound.BreathEasy, hard ? -46 + (13 * Spent) : -48 + (12 * Spent), Pitch: 1 + (0.03 * Math.Sin(seen.Seconds * 3)));
    }

    // What this pace under this load does to the breath in a second; standing gives it back.
    private static double Effort(SoundSeen seen)
    {
        var load = Math.Min(seen.LoadKg, 40) / 40.0;
        return Paces.AsSeen((int)Math.Round(Math.Max(0, seen.SpeedMetresPerSecond) * 100), seen.Strolls) switch
        {
            Pace.Run => 0.09 + (0.08 * load),
            Pace.Walk => load > 0.25 ? 0.05 * load : -0.03,
            Pace.Stroll => load > 0.25 ? 0.04 * load : -0.035,
            Pace.Creep => load > 0.5 ? 0.01 : -0.05,
            _ => -0.08,
        };
    }
}
