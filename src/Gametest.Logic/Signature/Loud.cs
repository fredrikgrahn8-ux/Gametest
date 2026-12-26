using Gametest.Logic.Work;

namespace Gametest.Logic;

/// <summary>A sound that others are told of when it reaches them: what makes it.</summary>
public enum LoudKind : byte
{
    /// <summary>Nothing.</summary>
    None = 0,

    /// <summary>A silo's alarm (<see cref="Disturbances.AlarmSound"/>).</summary>
    Alarm = 1,

    /// <summary>A shot.</summary>
    Shot = 2,
}

/// <summary>What is loud enough to be heard by those who see nothing of it (concept 3.1): how loud, and by whom.</summary>
public static class Loud
{
    /// <summary>
    /// The sound of a shot: it carries 1.5 km over open ground on a clear day, half as far in rain. The AI's first figure of
    /// 23 December 2026; the concept says only that a suppressor lowers it (7.3).
    /// </summary>
    public const int ShotSound = 500;

    /// <summary>The sound strength of a kind; 0 for none.</summary>
    /// <param name="kind">What makes it.</param>
    public static int SoundOf(LoudKind kind) => kind switch
    {
        LoudKind.Alarm => Disturbances.AlarmSound,
        LoudKind.Shot => ShotSound,
        _ => 0,
    };

    /// <summary>Whether a person hears it, by the rule all sound follows (<see cref="Sensing"/>, <see cref="Perceiving.Person"/>).</summary>
    /// <param name="kind">What makes it.</param>
    /// <param name="distanceCm">How far off, on the ground plane.</param>
    /// <param name="clearLine">Whether the line to it is clear.</param>
    /// <param name="conditions">The night and the weather.</param>
    public static bool Hears(LoudKind kind, int distanceCm, bool clearLine, ChannelPercents conditions) =>
        Sensing.Notices(Perceiving.Person, new ChannelStrengths(0, SoundOf(kind), 0, 0), distanceCm, clearLine, conditions) != Channels.None;
}
