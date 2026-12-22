using static Gametest.Generators.CarbineShapes;

namespace Gametest.Generators;

/// <summary>
/// A closed handguard of two shells that meet along the side at the height of the receiver's seam. Between them is a long narrow slit that
/// opens and closes softly, where the barrel's heat goes out. In front a nose in one piece draws together round the barrel and holds the
/// shells' ends.
/// </summary>
internal static class CarbineSmoothHandguard
{
    // Half the seam, and how much the slit's upper edge is over that.
    private const double Seam = 0.7;
    private const double Slit = 4.5;

    // How far ahead of a usual handguard it reaches, and how long its nose is.
    private const double Ahead = 34;
    private const double Nose = 46;

    /// <summary>The library's entry. It does without the spine.</summary>
    public static CarbinePart Part { get; } = CarbinePart.Handguard("handguard-smooth", "smooth handguard", Build, Wears);

    private static IEnumerable<TargetPart> Build(CarbineLayout m)
    {
        var (back, front) = (m.GuardBack + 5, m.GuardFront + Ahead);
        var nose = front - Nose;

        // The slit begins ahead of the band and ends well behind the nose.
        var (from, to) = (m.GuardBack + 40, nose - 16);
        const double soft = 26;
        Section Upper(double x, double seam = Seam, double raised = 0) => new(
            x, m.Seam + seam + raised, Deck(m, x), HalfBottom: Half(m, x) - 0.1 * raised, HalfTop: 0.66 * Half(m, x), RadiusTop: 7, RadiusBottom: 0);
        double Raised(double x) => Slit * Follow(x, (from, 0), (from + soft, 1), (to - soft, 1), (to, 0));
        double[] opens = [0, 0.35, 0.65, 1];
        yield return new("handguard shell", Along(3, 0,
            [Upper(back), .. opens.Select(t => from + t * soft).Concat(opens.Select(t => to - soft + t * soft)).Select(x => Upper(x, raised: Raised(x))), Upper(nose - Seam)]), Treatment.Painted);

        Section Lower(double x, double seam = Seam)
        {
            var (low, high) = (Underside(m, x), m.Seam - seam);
            return new(
                x, low, high, HalfBottom: 0.7 * Half(m, x), HalfTop: Half(m, x), RadiusTop: 0, RadiusBottom: Math.Min(8, 0.5 * (high - low)));
        }

        yield return new("handguard", Along(0, 3, Lower(back), Lower((back + nose) / 2), Lower(nose - Seam)), Treatment.Painted);

        // It reaches back into the shells, so that the seam round it is a groove.
        Section Within(Section s, double x, double by) => s with
        {
            X = x, HalfBottom = s.HalfBottom - by, HalfTop = s.HalfTop - by, Bottom = s.Bottom + (s.RadiusBottom > 0 ? by : 0), Top = s.Top - (s.RadiusTop > 0 ? by : 0),
        };
        var (below, above) = (Lower(nose, 0), Upper(nose, 0));
        yield return new("handguard nose", AlongHalves(
        [
            (Within(below, nose - 3, 1.7), Within(above, nose - 3, 1.7)), (Within(below, nose + Seam - 0.1, 1.7), Within(above, nose + Seam - 0.1, 1.7)),
            .. new[] { 0, 0.4, 0.66, 0.86, 1 }.Select(t => nose + Seam + t * (Nose - Seam)).Select(x => (Lower(x, 0), Upper(x, 0))),
        ]), Treatment.Painted);

        Section Core(double x, double less) => new(x, m.Seam - 3, m.Seam + Slit + 3, half: Half(m, x) - less, radiusTop: 0, radiusBottom: 0);
        yield return new("handguard core", Along(0, 0, Core(back + 1, 4), Core(nose + 2, 4)), Treatment.Moulded);

        // The barrel comes out through a collar in the nose.
        yield return new("handguard collar", Round(
            Axis.X, default, 16, (front - 4, m.BarrelRadius + 3), (front + 1.6, m.BarrelRadius + 3), (front + 2.8, m.BarrelRadius + 1.8)), Treatment.Moulded);
    }

    // How far the nose has drawn together at x, from 0 to 1: more and more, as round a ball.
    private static double Drawn(CarbineLayout m, double x) => Bow((x - m.GuardFront - Ahead + Nose) / Nose, 0.9);

    private static double Deck(CarbineLayout m, double x)
    {
        var top = m.Top - 0.7 + (m.SpineFront - m.Top) * Math.Clamp((x - m.GuardBack) / (m.GuardFront - m.GuardBack), 0, 1.1);
        return top + (m.BarrelRadius + 7 - top) * Drawn(m, x);
    }

    private static double Underside(CarbineLayout m, double x)
    {
        var low = m.GuardUnderside(x);
        return low + (Math.Min(-m.BarrelRadius - 7, m.Seam - 8) - low) * Drawn(m, x);
    }

    private static double Half(CarbineLayout m, double x)
    {
        var half = 23.3 - 2.3 * (x - m.GuardBack) / (m.GuardFront - m.GuardBack);
        return half + (m.BarrelRadius + 6 - half) * Drawn(m, x);
    }

    private static IEnumerable<WearPlace> Wears(CarbineLayout m)
    {
        var front = m.GuardFront + Ahead;
        return
        [
            .. CarbineWear.SupportHand(m, 21.5),
            CarbineWear.Knock("handguard nose", At(front - 12, -m.BarrelRadius - 6), At(front - 12, m.BarrelRadius + 6), 32, 0.8),
            CarbineWear.Rub("left handguard", At(m.GuardBack + 20, 8, -21), At(front - 40, 8, -20), 24, 0.6),
            .. CarbineWear.BothSides(CarbineWear.Dirt("handguard slit", At(m.GuardBack + 50, m.Seam + 2, 21), At(front - Nose - 8, m.Seam + 2, 20), 8, 0.35)),
            CarbineWear.Gas("handguard nose", At(front, 0), At(front + 8, 0), 30, 0.3),
        ];
    }
}
