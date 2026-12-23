using static Gametest.Generators.CarbineShapes;

namespace Gametest.Generators;

/// <summary>
/// A box half as long as the weapon's own magazine, of pressed plate with a field in each side that stiffens it. A flange stops it at the well's mouth, and its sole goes on in front as a
/// ribbed toe, that two gloved fingers draw it down by. It is low, and catches on nothing.
/// </summary>
internal static class CarbineShortBox
{
    // Half as thick as this it holds two rows.
    private const double Wide = 22.5;

    /// <summary>The library's entry.</summary>
    public static CarbinePart Part { get; } = CarbinePart.Feed("feed-short", "short box", Build, Wears, new CarbineFeed(FeedWay.Below)
    {
        Moves = ["short magazine", "short magazine sole"],
        Removal = m => new(At(m.Places.FeedX, Foot(m) + 8) * 1000, [new(0, -m.Places.Well.Deep - 14, 0)]),
    });

    /// <summary>As far under the well as a hand needs to take hold of it, and more or less by how long a magazine is asked for.</summary>
    private static double Foot(CarbineLayout m) => -m.Top - m.Places.Well.Deep - 12 - 28 * m.Places.Length;

    private static IEnumerable<TargetPart> Build(CarbineLayout m)
    {
        var (x, top, foot, half) = (m.Places.FeedX, -m.Top, Foot(m), m.Places.Well.Long / 2);
        var mouth = top - m.Places.Well.Deep;
        Level Body(double y) => new(y, x, half, Wide / 2, 5);
        yield return new("short magazine", Join([
            Upright(3, Body(top + 4), Body(foot + 4)),
            // The flange, and the pressed fields: raised on the one side of the plate, as they are sunk on the other.
            Upright(2, new(mouth - 0.6, x, half + 0.6, Wide / 2 + 0.6, 5), new(mouth - 1.4, x, half + 1.6, Wide / 2 + 1.6, 6), new(mouth - 4.4, x, half + 1.6, Wide / 2 + 1.6, 6), new(mouth - 5.2, x, half + 0.6, Wide / 2 + 0.6, 5)),
            Plate(-Wide / 2 - 1.3, Wide / 2 + 1.3, 1.1, Field(x - half + 9, x - 3, foot + 13, mouth - 9)),
            Plate(-Wide / 2 - 1.3, Wide / 2 + 1.3, 1.1, Field(x + 3, x + half - 9, foot + 13, mouth - 9)),
        ]), Treatment.MouldedInHalves) { Finished = FinishedAs.Magazine };

        // Seen from the side it curls up under the fingers.
        var (rear, front) = (x - half - 2, x + half + 2);
        yield return new("short magazine sole", Join([
            Plate(-14, 14, 1.8, (rear, foot + 8), (rear, foot + 1.5), (rear + 3, foot - 1.5), (front + 4, foot - 1.5), (front + 14, foot + 3), (front + 15.5, foot + 7.5), (front + 1, foot + 8)),
            .. Enumerable.Range(0, 2).Select(i => Bar((front + 4.5 + 6 * i, [(11, foot + 6), (11, foot + 9.4), (-11, foot + 9.4), (-11, foot + 6)]), (front + 7.5 + 6 * i, [(11, foot + 6), (11, foot + 9), (-11, foot + 9), (-11, foot + 6)]))),
        ]), Treatment.Moulded) { Finished = FinishedAs.MagazineBase };
    }

    private static (double, double)[] Field(double from, double to, double low, double high) =>
        [(from, high), (from, low + 3), (from + 3, low), (to - 3, low), (to, low + 3), (to, high)];

    private static IEnumerable<WearPlace> Wears(CarbineLayout m)
    {
        var (x, foot, half) = (m.Places.FeedX, Foot(m), m.Places.Well.Long / 2);
        var mouth = -m.Top - m.Places.Well.Deep;
        return
        [
            CarbineWear.Touch("magazine toe", At(x + half + 8, foot + 7, -10), At(x + half + 8, foot + 7, 10), 17, 1),
            CarbineWear.Touch("magazine sides", At(x, foot + 14, -14), At(x, foot + 14, 14), 22, 0.5),
            CarbineWear.Slide("magazine flange", At(x - half, mouth - 3), At(x + half, mouth - 3), 15, 0.6, System.Numerics.Vector3.UnitY),
            CarbineWear.Knock("magazine sole", At(x - half, foot), At(x + half + 14, foot + 1), 24, 1),
            CarbineWear.Dirt("magazine sole", At(x - half, foot + 9), At(x + half + 4, foot + 9), 14, 0.8),
        ];
    }
}
