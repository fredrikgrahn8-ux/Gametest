namespace Gametest.Logic;

/// <summary>Whether a sensor notices a body at a distance.</summary>
public static class Sensing
{
    /// <summary>How far a strength is noticed: strength times acuity percent, in centimetres.</summary>
    /// <param name="strength">The channel strength.</param>
    /// <param name="acuityPercent">The acuity in percent.</param>
    /// <returns>The reach in centimetres.</returns>
    public static long ReachCm(int strength, int acuityPercent) => (long)strength * acuityPercent;

    /// <summary>The channels of the sensor's senses that notice a body: strength above 0 and distance within reach.</summary>
    /// <param name="sensor">The sensor.</param>
    /// <param name="strengths">The body's strengths.</param>
    /// <param name="distanceCm">The distance in centimetres, 0 or more.</param>
    /// <returns>The set of channels noticed.</returns>
    public static Channels Notices(Sensor sensor, ChannelStrengths strengths, int distanceCm)
    {
        ArgumentNullException.ThrowIfNull(sensor);
        ArgumentOutOfRangeException.ThrowIfNegative(distanceCm);
        var noticed = Channels.None;
        foreach (var sense in sensor.Senses)
        {
            var strength = strengths.Of(sense.Channel);
            if (strength > 0 && distanceCm <= ReachCm(strength, sense.AcuityPercent))
            {
                noticed |= sense.Channel;
            }
        }

        return noticed;
    }
}
