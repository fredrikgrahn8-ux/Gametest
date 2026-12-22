using System.Numerics;
using static Gametest.Generators.CarbineShapes;

namespace Gametest.Generators;

/// <summary>An open stock, which hangs from the spine: a cheek piece on it, and a hook under it that ends in the butt.</summary>
internal static class CarbineHookStock
{
    /// <summary>The library's entry. The spine is its upper side and ends inside the butt pad.</summary>
    public static CarbinePart Part { get; } = new("hook stock", CarbineSlot.Stock, Build, Wears)
    {
        Spine = m => [new(m.Butt - 1.5, m.Top - 25, m.Top)],
    };

    private static IEnumerable<TargetPart> Build(CarbineLayout m)
    {
        var (top, butt) = (m.Top, m.Butt);
        var toe = -top - 40;

        // The cheek lies on this and not on the spine's metal. It lifts the eye a little towards the sight.
        Section Cheek(double x, double lower) => new(
            x, top - 17 + 0.5 * lower, top + 5 - lower, HalfBottom: 20 - 0.3 * lower, HalfTop: 16.5 - 0.3 * lower,
            RadiusTop: 8, RadiusBottom: 0);
        var length = 0.52 * m.Stock;
        yield return new("cheek piece", Along(3, 0,
            Cheek(butt + 12, 4), Cheek(butt + 19, 0), Cheek(butt + length - 20, 0), Cheek(butt + length, 5.5)), TargetSurface.Polymer);

        // The hook leaves the spine upright and bends softly back to the toe. The other hand holds it when the carbine rests.
        const int bends = 5;
        var reach = 0.37 * m.Stock;
        var (across, down) = (0.62 * reach, 48.0);
        var bend = Enumerable.Range(0, bends + 1).Select(i =>
        {
            var (sin, cos) = Math.SinCos(Math.PI / 2 * i / bends);
            return At(butt + reach - across * (1 - cos), toe + 9 + down * (1 - sin));
        });
        var hook = Sweep.Along(
            [At(butt + reach + 1, top - 14), .. bend, At(butt - 1, toe + 9)],
            Profiles.RoundedRectangle(M(27), M(17), M(6), 2), CoarseCrease, Vector3.UnitX);
        Section Plate(double x) => new(x, toe + 1.5, top - 1.5, half: 17, radiusTop: 0, radiusBottom: 0);
        yield return new("stock hook", Join([hook, Along(0, 0, Plate(butt - 1), Plate(butt + 5))]), TargetSurface.Polymer);

        Section Pad(double x, double less) => new(
            x, toe - 3 + less, top + 2.5 - less, half: 21 - less, radiusTop: 8, radiusBottom: 8);
        yield return new("butt pad", Along(3, 3,
            Pad(-m.Stock, 3.5), Pad(-m.Stock + 4, 0), Pad(butt, 0)), TargetSurface.Rubber);
    }

    private static IEnumerable<WearPlace> Wears(CarbineLayout m)
    {
        var (toe, heel, butt) = (-m.Top - 43, m.Top + 2, m.Butt);
        return
        [
            CarbineWear.Touch("cheek", At(butt + 30, m.Top - 4), At(butt + 0.52 * m.Stock - 30, m.Top - 4), 30, 0.9),
            CarbineWear.Knock("butt toe", At(3 - m.Stock, toe), At(3 - m.Stock, toe), 45, 1),
            CarbineWear.Knock("butt heel", At(3 - m.Stock, heel), At(3 - m.Stock, heel), 35, 0.8),
            CarbineWear.Knock("stock tube", At(butt + 0.52 * m.Stock, m.Top - 12), At(-18, m.Top - 12), 30, 0.6),
            CarbineWear.Rub("left stock", At(butt + 0.5 * m.Stock, m.Top - 10, -18), At(-14, m.Top - 10, -18), 26, 0.9),
            CarbineWear.Rub("butt", At(butt + 4, m.Top - 10), At(butt + 4, -m.Top - 30), 34, 0.6),
            CarbineWear.Dirt("butt plate", At(-m.Stock, m.Top - 10), At(-m.Stock, -m.Top - 40), 26, 0.55),
        ];
    }
}
