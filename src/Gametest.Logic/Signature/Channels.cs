namespace Gametest.Logic;

/// <summary>The channels a body gives off and a sensor can take in. One flag is a single channel; several are a set.</summary>
[Flags]
public enum Channels
{
    /// <summary>No channel.</summary>
    None = 0,

    /// <summary>Heat.</summary>
    Heat = 1,

    /// <summary>Sound.</summary>
    Sound = 2,

    /// <summary>Vibration through the ground.</summary>
    Vibration = 4,

    /// <summary>Light.</summary>
    Light = 8,
}

/// <summary>How strong each channel of a body is; a strength of 0 is never noticed.</summary>
/// <param name="Heat">The heat strength.</param>
/// <param name="Sound">The sound strength.</param>
/// <param name="Vibration">The vibration strength.</param>
/// <param name="Light">The light strength.</param>
public readonly record struct ChannelStrengths(int Heat, int Sound, int Vibration, int Light)
{
    /// <summary>The strength of one channel.</summary>
    /// <param name="channel">Exactly one channel, not <see cref="Channels.None"/> and not a combination.</param>
    /// <returns>The strength of that channel.</returns>
    /// <exception cref="ArgumentOutOfRangeException">The argument is not exactly one channel.</exception>
    public int Of(Channels channel) => channel switch
    {
        Channels.Heat => Heat,
        Channels.Sound => Sound,
        Channels.Vibration => Vibration,
        Channels.Light => Light,
        _ => throw new ArgumentOutOfRangeException(nameof(channel), channel, "not exactly one channel"),
    };
}
