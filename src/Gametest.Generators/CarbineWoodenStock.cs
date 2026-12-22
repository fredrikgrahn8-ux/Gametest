using static Gametest.Generators.CarbineShapes;

namespace Gametest.Generators;

/// <summary>
/// A stock carved from one piece of wood after the body: a waist behind the receiver, where it is slim, a comb with a swell on
/// the left for the cheek, and a belly down to the toe. A steel plate guards the butt, held by two screws, and two bolts go
/// through the wood where it meets the receiver.
/// </summary>
internal static class CarbineWoodenStock
{
    private const double Plate = 6;

    // Where the wood's sections are between its ends, as parts of the stock's length: closest where it turns the most.
    private static readonly double[] Sections = [0.1, 0.19, 0.27, 0.35, 0.43, 0.52, 0.62, 0.74, 0.88];

    /// <summary>The library's entry. It does without the spine.</summary>
    public static CarbinePart Part { get; } = CarbinePart.Stock("stock-wooden", "wooden stock", Build, Wears);

    private static IEnumerable<TargetPart> Build(CarbineLayout m)
    {
        var (s, end) = (m.Stock, Plate - m.Stock);
        yield return new("wooden stock", Carved(4,
            [Hew(m, -9), .. Sections.Select(t => Hew(m, -t * s)), Hew(m, end)]), Treatment.Wood);

        // It follows the wood, a little outside, and is flat behind but for its rounded edge.
        Hewn Behind(double x, double more)
        {
            var wood = Hew(m, end);
            return wood with { X = x, Bottom = wood.Bottom - more, Top = wood.Top + more, Right = wood.Right + more, Left = wood.Left + more };
        }

        yield return new("butt plate", Join([
            Carved(4, Behind(1.6 - s, -2.2), Behind(3.2 - s, 0.8), Behind(end + 1, 0.8)),
            // The shoulder rests against a raised field between the two screws.
            Along(1, 1, Field(m, -s, 1.2), Field(m, 1.2 - s, 0), Field(m, 3 - s, 0)),
        ]), Treatment.RawSteel);
        var (low, high) = Screws(m);
        yield return new("butt screws", Join([Screw(low), Screw(high)]), Treatment.TurnedSteel);
        Mesh Screw(double y) => Round(Axis.X, (0, y, 0), 10, (0.4 - s, 4.2), (3 - s, 4.2));

        // The bolts' heads stand a hair out of the wood on both sides.
        Mesh Bolt(double x)
        {
            var wood = Hew(m, x);
            return Round(Axis.Z, (x, wood.Widest, 0), 8, (-wood.Left - 1.2, 4.2), (wood.Right + 1.2, 4.2));
        }

        yield return new("stock bolts", Join([Bolt(-28), Bolt(-46)]), Treatment.TurnedSteel);
    }

    private static Section Field(CarbineLayout m, double x, double less)
    {
        var (low, high) = Screws(m);
        return new(x, low + 9 + less, high - 9 - less, half: 11 - less, radiusTop: 4, radiusBottom: 4);
    }

    private static (double Low, double High) Screws(CarbineLayout m) => (-m.Top - 24, m.Top - 11);

    /// <summary>The wood's section at x.</summary>
    private static Hewn Hew(CarbineLayout m, double x)
    {
        var (s, h, top, t) = (m.Stock, m.Height, m.Top, -x / m.Stock);
        var comb = Follow(t, (12 / s, top - 0.4), (0.19, top - 0.11 * h), (0.3, top - 0.08 * h), (0.42, top + 3), (0.72, top + 5), (1, top + 1));
        var belly = Follow(t, (12 / s, -0.37 * h + 0.2), (0.2, -0.24 * h), (0.36, -0.29 * h), (0.68, -top - 14), (0.9, -top - 34), (1, -top - 37));
        var half = Follow(t, (12 / s, 20.5), (0.19, 16), (0.3, 16.5), (0.6, 18.5), (1, 19.5));
        // The cheek's swell comes and goes softly.
        var swell = 5.5 * Follow(t, (0.4, 0), (0.62, 1), (0.74, 1), (0.95, 0));
        var widest = belly + (comb - belly) * Follow(t, (0.2, 0.5), (0.6, 0.62), (1, 0.55));
        return new(x, belly, comb, widest, half, half + swell, Follow(t, (12 / s, 3), (0.2, 2.2), (0.6, 2.3), (1, 2.7)));
    }

    private static IEnumerable<WearPlace> Wears(CarbineLayout m)
    {
        var (s, top) = (m.Stock, m.Top);
        var (waist, toe) = (Hew(m, -0.2 * s), Hew(m, Plate - s));
        return
        [
            CarbineWear.Touch("cheek", At(-0.84 * s, top, -8), At(-0.55 * s, top, -8), 30, 0.9),
            CarbineWear.Touch("stock waist", At(-0.26 * s, waist.Top), At(-0.13 * s, waist.Top), 24, 0.6),
            CarbineWear.Knock("butt toe", At(3 - s, toe.Bottom), At(3 - s, toe.Bottom), 40, 1),
            CarbineWear.Knock("butt heel", At(3 - s, toe.Top), At(3 - s, toe.Top), 32, 0.8),
            CarbineWear.Knock("stock belly", At(-0.7 * s, Hew(m, -0.7 * s).Bottom), At(-0.93 * s, Hew(m, -0.93 * s).Bottom), 22, 0.7),
            CarbineWear.Rub("left stock", At(-0.8 * s, -4, -18), At(-0.45 * s, 2, -18), 30, 0.7),
            CarbineWear.Dirt("stock bolts", At(-46, waist.Widest, 17), At(-28, waist.Widest, 17), 12, 0.5),
            CarbineWear.Dirt("stock bolts", At(-46, waist.Widest, -17), At(-28, waist.Widest, -17), 12, 0.5),
            CarbineWear.Dirt("butt plate", At(1 - s, top - 10), At(1 - s, toe.Bottom + 8), 24, 0.5),
        ];
    }
}
