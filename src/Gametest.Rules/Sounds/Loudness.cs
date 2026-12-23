using Gametest.Logic;

namespace Gametest.Rules.Sounds;

/// <summary>
/// How loud a thing is at the ear, from the rules' own reach (concept 3.1: what is loud is heard far). At the edge of
/// its reach a sound is just heard, at <see cref="EdgeLufs"/>; each time one comes twice as near, or the reach is twice as
/// long, it is 3 dB louder. That is half of what the air does, so that the whole of what the rules span, from a creep to an alarm, fits
/// in what a loudspeaker can give. Beyond the reach it is silent: the rules say that a person hears nothing there. The
/// figures are the AI's first ones.
/// </summary>
public static class Loudness
{
    /// <summary>The loudness at the edge of the reach.</summary>
    public const double EdgeLufs = -46;

    /// <summary>How much of the air's own fall is kept.</summary>
    public const double Share = 0.5;

    /// <summary>Nearer than this nothing gets louder: the ear is this far from the own feet.</summary>
    public const double NearestMetres = 1.6;

    /// <summary>The last share of the reach, over which it dies away.</summary>
    public const double FadeShare = 0.1;

    /// <summary>How much quieter it is at the very end of its reach.</summary>
    public const double FadeDb = 14;

    /// <summary>A person's hearing, in percent, from the rule of perceiving.</summary>
    public static int EarPercent { get; } = Perceiving.Person.First(s => s.Channel == Channels.Sound).AcuityPercent;

    /// <summary>How far a person hears a strength, in metres: the rule itself (<see cref="Sensing"/>), and not a copy of it.</summary>
    /// <param name="strength">The sound strength.</param>
    /// <param name="conditions">The night and the weather.</param>
    /// <param name="clearLine">Whether the line to it is clear; behind a ridge it reaches half as far.</param>
    /// <returns>The reach in metres.</returns>
    public static double ReachMetres(int strength, ChannelPercents conditions, bool clearLine = true)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(strength);
        var heard = clearLine ? strength : (strength + 1) / 2;
        return Sensing.ReachCm(heard, EarPercent, conditions.Sound) / 100.0;
    }

    /// <summary>The loudness at the ear, or null where nothing is heard.</summary>
    /// <param name="reachMetres">How far it is heard.</param>
    /// <param name="metres">How far away it is.</param>
    /// <returns>The loudness in LUFS, or null.</returns>
    public static double? At(double reachMetres, double metres)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(metres);
        if (reachMetres <= 0 || metres > reachMetres)
        {
            return null;
        }

        var near = Math.Min(Math.Max(metres, NearestMetres), reachMetres);
        var fade = Math.Max(0, (metres / reachMetres) - (1 - FadeShare)) / FadeShare;
        return EdgeLufs + (Share * 20 * Math.Log10(reachMetres / near)) - (fade * FadeDb);
    }
}
