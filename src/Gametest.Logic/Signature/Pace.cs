namespace Gametest.Logic;

/// <summary>How fast a person on foot goes, which decides how strong the channels they give off are.</summary>
public enum Pace
{
    /// <summary>Standing still, or a jump too fast to be movement.</summary>
    Still,

    /// <summary>Creeping, 50 to 250 cm/s; one who is judged by <see cref="Paces.Of"/> creeps at 175 at most.</summary>
    Creep,

    /// <summary>The ordinary pace, 251 to 650 cm/s. It is drawn as a jog, and the word at the key is "jog".</summary>
    Walk,

    /// <summary>Running, 651 to 2000 cm/s.</summary>
    Run,

    /// <summary>
    /// The calm, upright walk, between the creep and <see cref="Walk"/> in what it gives off; the screen's own word for it is
    /// "walk". It is as slow as a creep, so no speed tells it: whoever strolls says so (<see cref="Paces.Of"/>). It stands last
    /// because the paces go between the servers as bytes.
    /// </summary>
    Stroll,
}

/// <summary>The pace rule.</summary>
public static class Paces
{
    /// <summary>
    /// The fastest that is still taken for a creep, in centimetres a second. A creep goes 150. Its places are told in whole
    /// centimetres fifteen times a second, so the speed of one turn can be read as up to 171, and of two turns or more, as when
    /// a state is lost, as less. The least that is over it, and safe from every honest creep, is therefore some 175.
    /// </summary>
    public const int CreepAtMostCmPerSecond = 175;

    /// <summary>
    /// The pace from a speed in centimetres per second: under 50 still, 50 to 250 creep, 251 to 650 walk, 651 to 2000
    /// run, and over 2000 (a jump, not movement) still. A negative speed is refused.
    /// </summary>
    public static Pace FromSpeed(int cmPerSecond)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(cmPerSecond);
        return cmPerSecond switch
        {
            > Signature.MaxPlausibleSpeedCmPerSecond => Pace.Still,
            > 650 => Pace.Run,
            > 250 => Pace.Walk,
            >= 50 => Pace.Creep,
            _ => Pace.Still,
        };
    }

    /// <summary>
    /// The pace of one who may have said that they stroll. It is believed of a creep alone, and makes it the stroll, which gives
    /// off more on every channel that a creep gives off anything on: nobody is quieter for having said it. One who does not say
    /// it is judged by the speed, and is a stroller too where they go faster than anybody creeps
    /// (<see cref="CreepAtMostCmPerSecond"/>).
    /// </summary>
    /// <param name="cmPerSecond">The speed in centimetres per second, 0 or more.</param>
    /// <param name="strolls">Whether they say that they stroll.</param>
    /// <returns>The pace.</returns>
    public static Pace Of(int cmPerSecond, bool strolls) =>
        AsSeen(cmPerSecond, strolls || cmPerSecond > CreepAtMostCmPerSecond);

    /// <summary>
    /// The pace of one whose speed is read off where they are drawn, for the ear: their word alone makes a creep a stroll. When their
    /// states come unevenly a creeper is drawn faster than they go for a moment, so <see cref="CreepAtMostCmPerSecond"/> is no
    /// limit here.
    /// </summary>
    /// <param name="cmPerSecond">The speed in centimetres per second, 0 or more.</param>
    /// <param name="strolls">Whether they say that they stroll.</param>
    /// <returns>The pace.</returns>
    public static Pace AsSeen(int cmPerSecond, bool strolls) => FromSpeed(cmPerSecond) switch
    {
        Pace.Creep when strolls => Pace.Stroll,
        var pace => pace,
    };
}
