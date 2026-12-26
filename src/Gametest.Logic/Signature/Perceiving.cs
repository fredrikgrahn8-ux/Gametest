namespace Gametest.Logic;

/// <summary>How a person perceives another person: by the same rule as a buoy, with a person's own senses.</summary>
public static class Perceiving
{
    /// <summary>Within this distance, in centimetres, another is always perceived: 10 m.</summary>
    public const int NearCm = 1000;

    /// <summary>
    /// A person's senses. These are the AI's first figures, to be tuned by play: heat 400 percent, sound 300 percent,
    /// vibration 100 percent, light 100 percent.
    /// </summary>
    public static readonly IReadOnlyList<Sense> Person =
    [
        new Sense(Channels.Heat, 400),
        new Sense(Channels.Sound, 300),
        new Sense(Channels.Vibration, 100),
        new Sense(Channels.Light, 100),
    ];

    /// <summary>
    /// The channels by which a person perceives another. Within <see cref="NearCm"/> the other is perceived whatever
    /// its strengths and the line, and <see cref="Channels.Heat"/> is returned as a token meaning "perceived". Beyond
    /// it the result is <see cref="Sensing.Notices(IReadOnlyList{Sense}, ChannelStrengths, int, bool)"/> with
    /// <see cref="Person"/>.
    /// </summary>
    /// <param name="other">The other's strengths.</param>
    /// <param name="distanceCm">The distance on the ground plane in centimetres, 0 or more.</param>
    /// <param name="clearLine">Whether the line to the other is clear.</param>
    /// <returns>The channels noticed; not <see cref="Channels.None"/> when perceived.</returns>
    public static Channels Perceives(ChannelStrengths other, int distanceCm, bool clearLine) =>
        Perceives(other, distanceCm, clearLine, ChannelPercents.Neutral);

    /// <summary>
    /// The channels by which a person perceives another under the night and the weather. Within
    /// <see cref="NearCm"/> the other is perceived whatever the conditions; beyond it each reach is scaled by its
    /// channel's percent.
    /// </summary>
    /// <param name="other">The other's strengths.</param>
    /// <param name="distanceCm">The distance on the ground plane in centimetres, 0 or more.</param>
    /// <param name="clearLine">Whether the line to the other is clear.</param>
    /// <param name="conditions">The percents of the night and the weather.</param>
    /// <returns>The channels noticed; not <see cref="Channels.None"/> when perceived.</returns>
    public static Channels Perceives(
        ChannelStrengths other, int distanceCm, bool clearLine, ChannelPercents conditions)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(distanceCm);
        return distanceCm <= NearCm
            ? Channels.Heat
            : Sensing.Notices(Person, other, distanceCm, clearLine, conditions);
    }

    /// <summary>
    /// What a person notices of another behind a solid thing: what is loud enough to be heard or felt round it, as with a
    /// blocked line, and nothing for being near (<see cref="NearCm"/>).
    /// </summary>
    /// <param name="other">What the other gives off.</param>
    /// <param name="distanceCm">The distance on the ground plane.</param>
    /// <param name="conditions">How far each channel carries now.</param>
    public static Channels Heard(ChannelStrengths other, int distanceCm, ChannelPercents conditions) =>
        Sensing.Notices(Person, other, distanceCm, false, conditions);
}
