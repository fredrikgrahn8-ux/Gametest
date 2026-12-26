namespace Gametest.Logic.Outposts;

/// <summary>
/// The distress signal: one who is down calls for help, and wakes in the outpost. The AI's first figures of 24 December 2026,
/// not the owner's, but for the three minutes, which are the concept's (7.6); the owner changes them by playing.
/// <list type="table">
/// <listheader><term>Figure</term><description>Value, and why</description></listheader>
/// <item><term>The key is held</term><description>2 s: nobody calls by mistake, and leaves the backpack by it</description></item>
/// <item><term>Help is there</term><description>20 s after the call: long enough to be asked "are you coming?", short enough to wait out</description></item>
/// <item><term>Without a call</term><description>180 s after the fall</description></item>
/// <item><term>Who saw the fall sees on</term><description>5 s: long enough to see that they fell and lie still, at any distance</description></item>
/// <item><term>Where one wakes</term><description>before the lockers, five places 1.2 m apart, within reach of the locker: what one needs next lies there</description></item>
/// </list>
/// </summary>
public static class DistressSignal
{
    /// <summary>How long the key is held to call, in seconds; the client counts it.</summary>
    public const int HoldSeconds = 2;

    /// <summary>How long after the call one wakes, in seconds.</summary>
    public const int HelpSeconds = 20;

    /// <summary>How long after the fall one wakes who has not called, in seconds.</summary>
    public const int AloneSeconds = 180;

    /// <summary>How long after the fall whoever had the fallen in sight as they fell still sees them lie there, in seconds.</summary>
    public const int SeenToFallSeconds = 5;

    /// <summary>The way one looks who wakes: out from the lockers over the yard, in hundredths of a degree.</summary>
    public const int HeadingCentiDegrees = 9_000;

    private const int Places = 5;
    private const int BesideCm = 120;

    /// <summary>Where a player wakes, in centimetres. Two who wake at once with numbers that follow each other do not wake in the same place.</summary>
    /// <param name="player">The player, 1 or more.</param>
    /// <returns>The place on the ground.</returns>
    public static (int XCm, int ZCm) WakesAt(int player)
    {
        ArgumentOutOfRangeException.ThrowIfLessThan(player, 1);
        var locker = Outpost.Of(OutpostPlace.Locker);
        return (locker.XCm - 50, locker.ZCm + (((player % Places) - (Places / 2)) * BesideCm));
    }
}
