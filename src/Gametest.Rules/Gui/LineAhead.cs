using Gametest.Logic;
using Gametest.Logic.Outposts;

namespace Gametest.Rules.Gui;

/// <summary>
/// The line of listening buoys (<see cref="BuoyLine"/>) as one comes to it: it is said once each time, in good time to begin
/// to creep, and again only after the player has been far from it. Where the buoys stand is the world's, which every client
/// has; whether they notice is the server's word alone. Not thread-safe.
/// </summary>
public sealed class LineAhead
{
    /// <summary>
    /// From how far off it is said, in centimetres: some twenty seconds at a walk before the farthest that a buoy hears a walk with half a silo
    /// and both tools, 58.5 m after sunset. The AI's first figure of 24 December 2026.
    /// </summary>
    public const int SaysWithinCm = 14_000;

    /// <summary>How far off one has to have been for it to be said again. The AI's first figure of 24 December 2026.</summary>
    public const int ForgetsBeyondCm = 25_000;

    /// <summary>So near a buoy one passes the line: half a gap, and as much again as a buoy hears. The AI's first figure of 24 December 2026.</summary>
    public const int PassesWithinCm = 9_000;

    private bool said;

    /// <summary>The buoy of the line that is nearest to a place, and the square of how far off it is, in centimetres.</summary>
    /// <param name="xCm">East position in centimetres.</param>
    /// <param name="zCm">South position in centimetres.</param>
    public static (Sensor Buoy, long SquareCm) Nearest(int xCm, int zCm) => BuoyLine.Buoys
        .Select(b => (Buoy: b, SquareCm: Square((long)b.XCm - xCm) + Square((long)b.ZCm - zCm)))
        .MinBy(b => b.SquareCm);

    /// <summary>Takes where the player is, in a world that has the line.</summary>
    /// <param name="xCm">East position in centimetres.</param>
    /// <param name="zCm">South position in centimetres.</param>
    /// <returns>Whether it is to be said now.</returns>
    public bool Look(int xCm, int zCm)
    {
        var away = Nearest(xCm, zCm).SquareCm;
        var says = !said && away <= Square(SaysWithinCm);
        said = says || (said && away <= Square(ForgetsBeyondCm));
        return says;
    }

    private static long Square(long cm) => cm * cm;
}
