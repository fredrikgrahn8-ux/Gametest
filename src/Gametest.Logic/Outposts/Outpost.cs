namespace Gametest.Logic.Outposts;

/// <summary>
/// The outpost on the western rise of the silo's valley: a town in the security gradient's sense (concept 14.7), and
/// what stands in it. The AI's first figures of 23 December 2026, not the owner's; the owner changes them by playing.
/// <list type="table">
/// <listheader><term>Figure</term><description>Value</description></listheader>
/// <item><term>The town</term><description>a circle of 60 m round -1850 m, 330 m; its edge is town</description></item>
/// <item><term>The board, the counter, the locker, the gate, the bank</term><description>-1820, 315 / -1855, 345 / -1865, 310 / -1796, 306 / -1840, 358 m, east and then z as everywhere (on screen -z is north)</description></item>
/// <item><term>The reach of each</term><description>3 m from its middle to the feet</description></item>
/// </list>
/// The five may be moved within the town by whoever builds it, as long as none reaches another; the circle is a rule.
/// </summary>
public static class Outpost
{
    /// <summary>The middle of the town, in centimetres east.</summary>
    public const int XCm = -185_000;

    /// <summary>The middle of the town, in centimetres north.</summary>
    public const int ZCm = 33_000;

    /// <summary>The town's radius in centimetres.</summary>
    public const int RadiusCm = 6_000;

    /// <summary>How far from the middle of a place the feet reach it, in centimetres.</summary>
    public const int ReachCm = 300;

    /// <summary>The five places, in the order of <see cref="OutpostPlace"/>.</summary>
    public static IReadOnlyList<OutpostSpot> Spots { get; } =
    [
        new(OutpostPlace.Board, -182_000, 31_500),
        new(OutpostPlace.Counter, -185_500, 34_500),
        new(OutpostPlace.Locker, -186_500, 31_000),
        new(OutpostPlace.Gate, -179_600, 30_600),
        new(OutpostPlace.Bank, -184_000, 35_800),
    ];

    /// <summary>The zone of a point: town within the circle, its edge included, else free land.</summary>
    /// <param name="xCm">East position in centimetres.</param>
    /// <param name="zCm">North position in centimetres.</param>
    /// <returns>The zone.</returns>
    public static Zone ZoneAt(int xCm, int zCm) => Within(xCm, zCm, XCm, ZCm, RadiusCm) ? Zone.Town : Zone.FreeLand;

    /// <summary>Where a place stands.</summary>
    /// <param name="place">One of the five.</param>
    /// <returns>Its spot.</returns>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="place"/> is none, or not a place.</exception>
    public static OutpostSpot Of(OutpostPlace place)
    {
        foreach (var spot in Spots)
        {
            if (spot.Place == place)
            {
                return spot;
            }
        }

        throw new ArgumentOutOfRangeException(nameof(place), place, "not a place at the outpost");
    }

    /// <summary>Whether the feet reach a place.</summary>
    /// <param name="place">One of the five.</param>
    /// <param name="xCm">East position of the feet in centimetres.</param>
    /// <param name="zCm">North position of the feet in centimetres.</param>
    /// <returns>True within <see cref="ReachCm"/>.</returns>
    public static bool InReach(OutpostPlace place, int xCm, int zCm)
    {
        var spot = Of(place);
        return Within(xCm, zCm, spot.XCm, spot.ZCm, ReachCm);
    }

    /// <summary>The place a hand acts on from here: the one in reach, and none when none is. The gate is never one.</summary>
    /// <param name="xCm">East position of the feet in centimetres.</param>
    /// <param name="zCm">North position of the feet in centimetres.</param>
    /// <returns>The board, the counter, the locker, the bank or none.</returns>
    public static OutpostPlace Nearest(int xCm, int zCm)
    {
        foreach (var spot in Spots)
        {
            if (spot.Place != OutpostPlace.Gate && Within(xCm, zCm, spot.XCm, spot.ZCm, ReachCm))
            {
                return spot.Place;
            }
        }

        return OutpostPlace.None;
    }

    private static bool Within(int xCm, int zCm, int middleXCm, int middleZCm, int radiusCm)
    {
        var dx = (long)xCm - middleXCm;
        var dz = (long)zCm - middleZCm;
        return Math.Abs(dx) <= radiusCm && Math.Abs(dz) <= radiusCm && (dx * dx) + (dz * dz) <= (long)radiusCm * radiusCm;
    }
}
