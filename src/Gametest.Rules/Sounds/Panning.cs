namespace Gametest.Rules.Sounds;

/// <summary>From which side a sound comes, with two loudspeakers or a pair of headphones.</summary>
public static class Panning
{
    /// <summary>The most a sound goes to one side: the other ear is never quite deaf.</summary>
    public const double Most = 0.8;

    private const double AllAroundMetres = 3;
    private const double BehindKeeps = 0.6;

    /// <summary>How far to the side, from -1 (left) to 1 (right). What is close by is in the middle, whichever way one turns.</summary>
    /// <param name="place">Where it is; null in the own head.</param>
    /// <param name="facingDegrees">Which way one looks, as the game's headings are: 0 faces -z, 90 faces +x.</param>
    /// <returns>The side.</returns>
    public static double Of(SoundPlace? place, double facingDegrees)
    {
        if (place is not { } at || at.Metres < 0.01)
        {
            return 0;
        }

        var facing = facingDegrees * Math.PI / 180;
        var right = ((at.X * Math.Cos(facing)) + (at.Z * Math.Sin(facing))) / at.Metres;
        return Most * right * Math.Min(1, at.Metres / AllAroundMetres);
    }

    /// <summary>What to turn a sound down by at a side, for it to be as loud as in the middle.</summary>
    /// <param name="pan">The side.</param>
    /// <returns>The change in dB, 0 or less.</returns>
    public static double EvenDb(double pan) => -10 * Math.Log10(1 + (pan * pan));

    /// <summary>What comes from behind is a little duller.</summary>
    /// <param name="cutoffHz">What the air has left.</param>
    /// <param name="place">Where it is.</param>
    /// <param name="facingDegrees">Which way one looks.</param>
    /// <returns>The highest frequency that is left.</returns>
    public static double CutoffHz(double cutoffHz, SoundPlace? place, double facingDegrees)
    {
        if (place is not { } at || at.Metres < 0.01)
        {
            return cutoffHz;
        }

        var facing = facingDegrees * Math.PI / 180;
        var ahead = ((at.X * Math.Sin(facing)) - (at.Z * Math.Cos(facing))) / at.Metres;
        return cutoffHz * (1 - ((1 - BehindKeeps) * Math.Max(0, -ahead) * Math.Min(1, at.Metres / AllAroundMetres)));
    }
}
