using static Gametest.Generators.CarbineShapes;

namespace Gametest.Generators;

/// <summary>
/// A closed stock of two shells, one from above and one from below, that meet along the side in a narrow seam at the height of
/// the receiver's own. The upper is the comb. The lower is level for long and then goes down to the toe in one bow, as a fin. Nothing that
/// holds them together is seen.
/// </summary>
internal static class CarbineSmoothStock
{
    // Half the seam, and half the width of the shells where they meet, which is where they are widest.
    private const double Seam = 0.7;
    private const double Widest = 21.5;

    // How much of the butt is the pad.
    private const double Pad = 9;

    /// <summary>The library's entry. It does without the spine.</summary>
    public static CarbinePart Part { get; } = CarbinePart.Stock("stock-smooth", "smooth stock", Build, Wears, joinsGrip: true);

    private static IEnumerable<TargetPart> Build(CarbineLayout m)
    {
        var (end, s) = (Pad - m.Stock, m.Stock);
        Section Upper(double x) => new(
            x, m.Seam + Seam, Comb(m, x), HalfBottom: Widest, HalfTop: 15.5, RadiusTop: 9, RadiusBottom: 0);
        yield return new("stock shell", Along(3, 0,
            Upper(-11), Upper(-0.2 * s), Upper(-0.35 * s), Upper(-0.5 * s), Upper(-0.7 * s), Upper(-0.86 * s), Upper(end)), Treatment.Painted);

        Section Lower(double x)
        {
            var (low, high) = (Keel(m, x), m.Seam - Seam);
            return new(
                x, low, high, HalfBottom: Widest - 0.17 * (high - low), HalfTop: Widest, RadiusTop: 0, RadiusBottom: Math.Min(9, 0.6 * (high - low)));
        }

        // Closer together the steeper it is.
        yield return new("stock keel", Along(0, 3,
            [Lower(-11), .. new[] { 0, 0.25, 0.45, 0.6, 0.72, 0.82, 0.9, 0.96, 1 }.Select(t => Lower(Level(m) + t * (Toe(m) - Level(m)))), Lower(end)]), Treatment.Painted);

        // What the shells close round is seen in the seam only.
        Section Core(double x) => new(x, m.Seam - 3, m.Seam + 3, half: Widest - 2, radiusTop: 0, radiusBottom: 0);
        yield return new("stock core", Along(0, 0, Core(-10), Core(end + 1)), Treatment.Moulded);

        // A soft cover for the cheek lies over the comb, a little proud of it. Its lower edge comes down from the comb in front and then follows
        // the seam, so that the side is not one large plain face. Behind it goes on to the shells' end.
        Section Cover(double t, double down, double proud = 1.1)
        {
            var (x, shell) = (-t * s, Upper(-t * s));
            var low = shell.Top - down;
            double Aside(double y) => Widest + (shell.HalfTop - Widest) * (y - shell.Bottom) / (shell.Top - shell.Bottom) + proud;
            return new(x, low, shell.Top + proud, HalfBottom: Aside(low), HalfTop: Aside(shell.Top + proud), RadiusTop: 9, RadiusBottom: 0);
        }

        yield return new("cheek cover", Along(3, 0,
            Cover((s - Pad - 1) / s, 25), Cover(0.7, 25), Cover(0.5, 25), Cover(0.45, 22.5), Cover(0.4, 17), Cover(0.37, 11.5, 0.6)), Treatment.Moulded);

        // The pad is set into the shells' end, so that they frame it.
        Section Rear(double x, double less) => new(
            x, Keel(m, end) + 2.5 + less, Comb(m, end) - 2.5 - less, HalfBottom: 13 - less, HalfTop: 16 - less, RadiusTop: 8, RadiusBottom: 8);
        yield return new("butt pad", Along(3, 3,
            Rear(-s, 4), Rear(1.4 - s, 1.4), Rear(4 - s, 0), Rear(end + 2, 0)), Treatment.Rubber);
    }

    /// <summary>The top: it rises evenly to where the cheek lies and falls a little to the butt.</summary>
    private static double Comb(CarbineLayout m, double x) =>
        m.Top + Follow(-x, (12, 0.4), (0.2 * m.Stock, 1.2), (0.7 * m.Stock, 7), (m.Stock, 5));

    /// <summary>Where the underside begins to go down.</summary>
    private static double Level(CarbineLayout m) => -0.4 * m.Stock;

    /// <summary>Where it is down, a little ahead of the butt, so that the toe is no thin point.</summary>
    private static double Toe(CarbineLayout m) => Pad + 9 - m.Stock;

    /// <summary>
    /// The underside: level over the hand on the grip and well behind it, and then down to the toe in one bow, ever steeper.
    /// </summary>
    private static double Keel(CarbineLayout m, double x)
    {
        var (waist, toe) = (-0.37 * m.Height + 1, -m.Top - 40);
        return waist + (toe - waist) * Bow((x - Level(m)) / (Toe(m) - Level(m)), 0.94);
    }

    private static IEnumerable<WearPlace> Wears(CarbineLayout m)
    {
        var (s, end) = (m.Stock, Pad - m.Stock);
        return
        [
            CarbineWear.Touch("cheek", At(-0.85 * s, m.Top + 2), At(-0.55 * s, m.Top + 2), 30, 0.9),
            .. CarbineWear.Butt(m, Keel(m, end) + 1, m.Top + 4),
            CarbineWear.Knock("stock keel", At(-0.5 * s, Keel(m, -0.5 * s)), At(end, Keel(m, end)), 20, 0.5),
            CarbineWear.Rub("left stock", At(-0.75 * s, 6, -20), At(-0.2 * s, 6, -20), 30, 0.7),
            .. CarbineWear.BothSides(CarbineWear.Dirt("stock seam", At(end + 6, m.Seam, 21), At(-20, m.Seam, 21), 7, 0.5)),
        ];
    }
}
