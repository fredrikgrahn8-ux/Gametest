namespace Gametest.Logic.Things;

/// <summary>
/// What carried weight does to a walker, in one table. These are the AI's first figures of 20 December 2026; the
/// owner changes them by playing.
/// <list type="table">
/// <listheader><term>Figure</term><description>Value, and where it acts</description></listheader>
/// <item><term>Sound and vibration per kilogram carried</term><description>+2 % (batch 12's figure, moved here unchanged); <c>FootSignature</c>.</description></item>
/// <item><term>Top speed per kilogram carried</term><description>-0.5 % (5 per mille); every pace (creep, stroll, walk, run), on the server and on the client.</description></item>
/// <item><term>Top speed never below</term><description>85 % (850 per mille); the floor of the line above.</description></item>
/// </list>
/// </summary>
public static class CarriedLoad
{
    /// <summary>The percent added to sound and vibration for each kilogram carried.</summary>
    public const int SignaturePercentPerKilogram = 2;

    /// <summary>The per mille taken off the top speed for each kilogram carried.</summary>
    public const int SpeedPermillePerKilogram = 5;

    /// <summary>The least the speed falls to, in per mille of the empty speed.</summary>
    public const int SlowestSpeedPermille = 850;

    /// <summary>The kilograms that count: grams over 1000 rounded half away from zero. A negative weight is refused.</summary>
    /// <param name="carriedG">The weight carried, in grams, 0 or more.</param>
    /// <returns>The whole kilograms.</returns>
    public static int Kilograms(int carriedG)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(carriedG);
        return (int)(((long)carriedG + 500) / 1000);
    }

    /// <summary>The share of the empty speed kept, in per mille: 1000 minus 5 per kilogram, and never below 850.</summary>
    /// <param name="carriedG">The weight carried, in grams, 0 or more.</param>
    /// <returns>The per mille, 850 to 1000.</returns>
    public static int SpeedPermille(int carriedG) =>
        Math.Max(SlowestSpeedPermille, 1000 - (SpeedPermillePerKilogram * Kilograms(carriedG)));

    /// <summary>An empty speed slowed by the load: the speed times the per mille over 1000, floored. A negative speed or weight is refused.</summary>
    /// <param name="emptyCmPerSecond">The speed with nothing carried, in centimetres a second, 0 or more.</param>
    /// <param name="carriedG">The weight carried, in grams, 0 or more.</param>
    /// <returns>The slowed speed in centimetres a second.</returns>
    public static int SpeedCmPerSecond(int emptyCmPerSecond, int carriedG)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(emptyCmPerSecond);
        return (int)((long)emptyCmPerSecond * SpeedPermille(carriedG) / 1000);
    }
}
