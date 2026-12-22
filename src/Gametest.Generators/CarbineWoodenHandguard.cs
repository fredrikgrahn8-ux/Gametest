using static Gametest.Generators.CarbineShapes;

namespace Gametest.Generators;

/// <summary>
/// A handguard of two pieces of wood, one under the barrel, with a swell for the hand, and a slim one over it. Between them the
/// barrel is seen, and its heat goes out. A steel band clasps them in front, drawn together by a screw under it, and a steel cap guards their ends.
/// </summary>
internal static class CarbineWoodenHandguard
{
    // The gap between the two, over the bore and under it.
    private const double Over = 2.6;
    private const double Under = -2;

    /// <summary>The library's entry. It does without the spine.</summary>
    public static CarbinePart Part { get; } = CarbinePart.Handguard("handguard-wooden", "wooden handguard", Build, Wears);

    private static double Front(CarbineLayout m) => m.GuardFront - 8;

    private static IEnumerable<TargetPart> Build(CarbineLayout m)
    {
        var (back, front, hand) = (m.GuardBack + 5, Front(m), m.Measures.SupportHand.X);
        var band = front - 34;
        double[] places = [back, back + 26, (back + 26 + hand) / 2, hand, hand + 0.3 * (band - hand), hand + 0.6 * (band - hand), hand + 0.85 * (band - hand), band + 13, front];
        yield return new("handguard", Carved(4, [.. places.Select(x => Lower(m, x))]), Treatment.Wood);
        yield return new("handguard top", Carved(4, [.. places.Select(x => Upper(m, x))]), Treatment.Wood);

        // Round both, as they are there.
        Hewn Clasp(double x, double more)
        {
            var (low, high) = (Lower(m, x), Upper(m, x));
            return new(x, low.Bottom - more, high.Top + more, 0, low.Right + more, low.Left + more, 2.5);
        }

        yield return new("handguard clasp", Carved(4, Clasp(band, 1.5), Clasp(band + 12, 1.5)), Treatment.RawSteel);
        yield return new("handguard cap", Carved(4, Clasp(front - 7, 1), Clasp(front, 1), Clasp(front + 3, -2.5)), Treatment.RawSteel);

        // The band's ends come together under the wood.
        var ear = Clasp(band + 6, 1.5).Bottom;
        yield return new("handguard screw", Join([
            Along(0, 1, Ear(band + 1.5, 0), Ear(band + 10.5, 0)),
            Round(Axis.Z, (band + 6, ear - 3, 0), 10, (-8, 3), (7, 3), (8, 2)),
        ]), Treatment.TurnedSteel);
        Section Ear(double x, double less) => new(x, ear - 7 + less, ear + 4, half: 5, radiusTop: 0, radiusBottom: 2.5);
    }

    private static Hewn Lower(CarbineLayout m, double x)
    {
        var (back, front, hand, d) = (m.GuardBack + 5, Front(m), m.Measures.SupportHand.X, m.BarrelRadius);
        var usual = m.GuardUnderside(back);
        var low = Follow(x, (back, usual + 1.5), (back + 26, Math.Max(usual + 3, 3 - d - 20)), (hand, -d - 20), (front - 30, -d - 11), (front, -d - 8.5));
        var half = Follow(x, (back, 22), (back + 26, 19.5), (hand, 23), (front - 30, Math.Max(17.5, d + 5.5)), (front, Math.Max(16, d + 5)));
        return new(x, low, Under, Under, half, half, 2.5);
    }

    private static Hewn Upper(CarbineLayout m, double x)
    {
        var (back, front, d) = (m.GuardBack + 5, Front(m), m.BarrelRadius);
        var high = Follow(x, (back, m.Top - 0.5), (back + 26, m.Top - 4), ((back + front) / 2, (m.Top - 5 + d + 13) / 2), (front, d + 8.5));
        var half = Lower(m, x).Right - Follow(x, (back, 1), (m.Measures.SupportHand.X, 4), (front, 1));
        return new(x, Over, high, Over, half, half, 2.4);
    }

    private static IEnumerable<WearPlace> Wears(CarbineLayout m)
    {
        var (front, d) = (Front(m), m.BarrelRadius);
        return
        [
            .. CarbineWear.SupportHand(m, 22),
            CarbineWear.Knock("handguard cap", At(front - 2, -d - 8), At(front - 2, d + 8), 30, 1),
            CarbineWear.Knock("handguard band", At(front - 28, -d - 16), At(front - 28, -d - 12), 20, 0.8),
            CarbineWear.Rub("left handguard", At(m.GuardBack + 20, 6, -20), At(front - 20, 6, -18), 22, 0.7),
            CarbineWear.Dirt("handguard gap", At(m.GuardBack + 22, 0, 19), At(front - 40, 0, 17), 11, 0.4),
            CarbineWear.Dirt("handguard gap", At(m.GuardBack + 22, 0, -19), At(front - 40, 0, -17), 11, 0.4),
            CarbineWear.Gas("handguard cap", At(front + 3, 0), At(front + 10, 0), 30, 0.3),
        ];
    }
}
