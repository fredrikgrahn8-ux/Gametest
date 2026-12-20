namespace Gametest.Logic;

/// <summary>Whether a sensor notices a body at a distance.</summary>
public static class Sensing
{
    private const int BlockedSoundPercent = 50;
    private const int BlockedVibrationPercent = 70;

    /// <summary>How far a strength is noticed: strength times acuity percent, in centimetres.</summary>
    /// <param name="strength">The channel strength.</param>
    /// <param name="acuityPercent">The acuity in percent.</param>
    /// <returns>The reach in centimetres.</returns>
    public static long ReachCm(int strength, int acuityPercent) => (long)strength * acuityPercent;

    /// <summary>
    /// The channels of the sensor's senses that notice a body over a clear line: strength above 0 and distance within
    /// reach.
    /// </summary>
    /// <param name="sensor">The sensor.</param>
    /// <param name="strengths">The body's strengths.</param>
    /// <param name="distanceCm">The distance in centimetres, 0 or more.</param>
    /// <returns>The set of channels noticed.</returns>
    public static Channels Notices(Sensor sensor, ChannelStrengths strengths, int distanceCm) =>
        Notices(sensor, strengths, distanceCm, true);

    /// <summary>
    /// The channels of the sensor's senses that notice a body: strength above 0 and distance within reach. On a blocked
    /// line heat and light are never noticed, and sound is scaled to 50 percent and vibration to 70 percent, rounded
    /// half away from zero, before the reach.
    /// </summary>
    /// <param name="sensor">The sensor.</param>
    /// <param name="strengths">The body's strengths.</param>
    /// <param name="distanceCm">The distance in centimetres, 0 or more.</param>
    /// <param name="clearLine">Whether the line from the sensor to the body is clear.</param>
    /// <returns>The set of channels noticed.</returns>
    public static Channels Notices(Sensor sensor, ChannelStrengths strengths, int distanceCm, bool clearLine)
    {
        ArgumentNullException.ThrowIfNull(sensor);
        return Notices(sensor.Senses, strengths, distanceCm, clearLine);
    }

    /// <summary>
    /// The channels of a list of senses that notice a body: the same rule as for a sensor. Strength above 0 and
    /// distance within reach; on a blocked line heat and light are never noticed, and sound is scaled to 50 percent and
    /// vibration to 70 percent, rounded half away from zero, before the reach.
    /// </summary>
    /// <param name="senses">The senses.</param>
    /// <param name="strengths">The body's strengths.</param>
    /// <param name="distanceCm">The distance in centimetres, 0 or more.</param>
    /// <param name="clearLine">Whether the line from the senses to the body is clear.</param>
    /// <returns>The set of channels noticed.</returns>
    public static Channels Notices(IReadOnlyList<Sense> senses, ChannelStrengths strengths, int distanceCm, bool clearLine)
    {
        ArgumentNullException.ThrowIfNull(senses);
        ArgumentOutOfRangeException.ThrowIfNegative(distanceCm);
        var noticed = Channels.None;
        foreach (var sense in senses)
        {
            var strength = clearLine ? strengths.Of(sense.Channel) : BlockedStrength(sense.Channel, strengths);
            if (strength > 0 && distanceCm <= ReachCm(strength, sense.AcuityPercent))
            {
                noticed |= sense.Channel;
            }
        }

        return noticed;
    }

    private static int BlockedStrength(Channels channel, ChannelStrengths strengths) => channel switch
    {
        Channels.Sound => ((strengths.Sound * BlockedSoundPercent) + 50) / 100,
        Channels.Vibration => ((strengths.Vibration * BlockedVibrationPercent) + 50) / 100,
        _ => 0,
    };
}
