namespace Gametest.Logic;

/// <summary>One thing a sensor can take in: a single channel, with an acuity in percent.</summary>
public readonly record struct Sense
{
    /// <summary>Creates a sense.</summary>
    /// <param name="channel">Exactly one channel.</param>
    /// <param name="acuityPercent">The acuity in percent, above 0.</param>
    /// <exception cref="ArgumentOutOfRangeException">The channel is not exactly one, or the acuity is 0 or less.</exception>
    public Sense(Channels channel, int acuityPercent)
    {
        if (channel is not (Channels.Heat or Channels.Sound or Channels.Vibration or Channels.Light))
        {
            throw new ArgumentOutOfRangeException(nameof(channel), channel, "not exactly one channel");
        }

        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(acuityPercent);
        Channel = channel;
        AcuityPercent = acuityPercent;
    }

    /// <summary>The one channel this sense takes in.</summary>
    public Channels Channel { get; }

    /// <summary>The acuity in percent.</summary>
    public int AcuityPercent { get; }
}

/// <summary>A sensor in the world: an id, a place and its senses.</summary>
/// <param name="Id">The sensor's id.</param>
/// <param name="XCm">East-west place in centimetres.</param>
/// <param name="ZCm">North-south place in centimetres.</param>
/// <param name="Senses">What the sensor can take in.</param>
public sealed record Sensor(byte Id, int XCm, int ZCm, IReadOnlyList<Sense> Senses);
