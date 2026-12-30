using System.Numerics;
using Gametest.Logic.Outposts;

namespace Gametest.Rules.Gui;

/// <summary>
/// The outpost's places as they are drawn in the highland's look. A place in the rules is a spot for the feet (<see cref="Outpost.Spots"/>), and what one points at is what stands there: the board from post to post, the counter with
/// the hatch over it, the one locker of the ten that stands open, and the bank's mouth with its bell. The gate has none. The figures are read off the houses' forms, 29 December 2026.
/// </summary>
public static class PointedTown
{
    // From the town's middle in metres: the least and the most of x, of the height over the ground and of z.
    private static readonly (OutpostPlace Place, float West, float East, float Low, float High, float North, float South)[] Drawn =
    [
        (OutpostPlace.Board, 31.5f, 32.1f, 0, 2.26f, -17.32f, -12.68f),
        (OutpostPlace.Counter, -6.9f, -3.1f, 0, 1.08f, 15.85f, 16.6f),
        (OutpostPlace.Counter, -4.37f, -3.63f, 1.08f, 1.7f, 16.28f, 16.6f),
        (OutpostPlace.Counter, -6.95f, -3.05f, 1.02f, 2.52f, 16.55f, 17f),
        (OutpostPlace.Locker, -18f, -17.6f, 0.1f, 2.16f, -20f, -19.08f),
        (OutpostPlace.Locker, -17.6f, -16.8f, 0, 2.15f, -19.95f, -19.65f),
        (OutpostPlace.Bank, 8.95f, 11.05f, 0, 2.5f, 28.97f, 31f),
        (OutpostPlace.Bank, 8.3f, 11.7f, 0, 3.4f, 30.5f, 33.9f),
    ];

    /// <summary>The boxes round them.</summary>
    /// <param name="onGround">The place on the drawn ground, by centimetres east and south in the world.</param>
    public static IReadOnlyList<PointedBox> Boxes(Func<int, int, Vector3> onGround)
    {
        ArgumentNullException.ThrowIfNull(onGround);
        return [.. Drawn.Select(d => new PointedBox(
            new(PointedKind.Place, (int)d.Place),
            onGround(Outpost.XCm + Cm(d.West + d.East), Outpost.ZCm + Cm(d.North + d.South)) + (d.Low * Vector3.UnitY),
            d.East - d.West,
            d.High - d.Low,
            d.South - d.North))];
    }

    // Of twice the middle.
    private static int Cm(float twice) => (int)Math.Round(twice * 50);
}
