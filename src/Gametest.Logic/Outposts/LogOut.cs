namespace Gametest.Logic.Outposts;

/// <summary>
/// How long a body stands when its player leaves (step E6): the figures, and the three rules on them. The AI's first
/// figures of 26 December 2026, not the owner's; the owner changes them by playing.
/// <list type="table">
/// <listheader><term>Figure</term><description>Value, and why</description></listheader>
/// <item><term>Free land</term><description>30 s: long enough that a fight is not left by a click, short enough to wait out</description></item>
/// <item><term>Town</term><description>0 s: nobody can shoot there</description></item>
/// <item><term>Under threat</term><description>300 s: used from F14</description></item>
/// <item><term>Back without work and shots</term><description>30 s after coming back</description></item>
/// <item><term>A step</term><description>more than 50 cm from where one asked</description></item>
/// <item><term>The key is held</term><description>1 s</description></item>
/// </list>
/// </summary>
public static class LogOut
{
    /// <summary>How long a body stands on free land, in seconds.</summary>
    public const int Seconds = 30;

    /// <summary>How long a body stands under threat, in seconds; used from F14.</summary>
    public const int UnderThreatSeconds = 300;

    /// <summary>How long one who comes back after the body went cannot work or shoot, in seconds.</summary>
    public const int BackSeconds = 30;

    /// <summary>How far from the place of the ask one may be and still stand still, in centimetres.</summary>
    public const int StillCm = 50;

    /// <summary>How long the key is held to log out, in seconds; the client counts it.</summary>
    public const double HoldSeconds = 1;

    /// <summary>How long the body stands.</summary>
    /// <param name="zone">The zone it stands in; null for a world without an outpost, which is free land.</param>
    /// <param name="underThreat">Whether it is under threat. A town is 0 also then: nobody can shoot there.</param>
    /// <returns>The seconds.</returns>
    public static int SecondsFor(Zone? zone, bool underThreat) =>
        zone == Zone.Town ? 0 : underThreat ? UnderThreatSeconds : Seconds;

    /// <summary>Whether somebody still stands where they asked: at most <see cref="StillCm"/>, along the ground.</summary>
    /// <param name="fromXCm">Where they asked, in centimetres.</param>
    /// <param name="fromZCm">Where they asked, in centimetres.</param>
    /// <param name="xCm">Where they are, in centimetres.</param>
    /// <param name="zCm">Where they are, in centimetres.</param>
    /// <returns>True if they have not taken a step.</returns>
    public static bool StandsStill(int fromXCm, int fromZCm, int xCm, int zCm)
    {
        long dx = (long)xCm - fromXCm;
        long dz = (long)zCm - fromZCm;
        // The two guards, one on each axis, also keep the squares from overflowing.
        return Math.Abs(dx) <= StillCm && Math.Abs(dz) <= StillCm && (dx * dx) + (dz * dz) <= (long)StillCm * StillCm;
    }

    /// <summary>A threat that arises while the clock runs: the later of the two turns, never the earlier.</summary>
    /// <param name="leavesAt">The turn at which the clock runs out.</param>
    /// <param name="turn">The turn now.</param>
    /// <param name="seconds">How long the threat makes the body stand.</param>
    /// <param name="turnsPerSecond">How many turns make a second.</param>
    /// <returns>The turn at which the body goes.</returns>
    public static uint Later(uint leavesAt, uint turn, int seconds, int turnsPerSecond) =>
        Math.Max(leavesAt, turn + (uint)(seconds * turnsPerSecond));
}
