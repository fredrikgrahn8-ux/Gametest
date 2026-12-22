using static Gametest.Generators.CarbineShapes;

namespace Gametest.Generators;

/// <summary>
/// A long handguard that touches the barrel nowhere, so that nothing the hand does bends it: eight-sided, slim towards the front, with a row of open slots along each
/// side to cool the barrel. Under it a support is folded: two legs that lie along its lower sides, drawn in, with their feet at the hand's end.
/// </summary>
internal static class CarbineFreeHandguard
{
    // How far ahead of a usual handguard it reaches; half a slot's height; how many bars there are between the slots.
    private const double Ahead = 38;
    private const double Slot = 4.2;
    private const int Bars = 7;

    /// <summary>The library's entry. It does without the spine; the hand lies against its lower half, and the legs beside that.</summary>
    public static CarbinePart Part { get; } = CarbinePart.Handguard("handguard-free", "long free handguard", Build, Wears, heldBy: "handguard");

    private static double Front(CarbineLayout m) => m.GuardFront + Ahead;

    /// <summary>Half its width where it is slim, and half its height at the front end: some air round the barrel, and a wall.</summary>
    private static double Slim(CarbineLayout m) => m.BarrelRadius + 7;

    private static double Half(CarbineLayout m, double x) => Follow(x, (m.GuardBack + 5, 21.5), (m.Receiver + 50, Slim(m) + 1), (Front(m), Slim(m)));

    private static double Under(CarbineLayout m, double x) => Follow(
        x, (m.GuardBack + 5, m.GuardUnderside(m.GuardBack + 5) + 2), (m.Measures.SupportHand.X, -m.BarrelRadius - 20), (Front(m), -Slim(m)));

    // The eight sides: how much is cut off the corners above and below.
    private static double CutAbove(double half) => 0.5 * half;

    private static double CutBelow(double half) => 0.52 * half;

    private static IEnumerable<TargetPart> Build(CarbineLayout m)
    {
        var (back, front, hand, slim) = (m.GuardBack + 5, Front(m), m.Measures.SupportHand.X, Slim(m));
        double Over(double x) => Follow(x, (back, m.Top - 1.5), (m.Receiver + 50, slim + 3), (front, slim));
        Section Upper(double x) => new(x, Slot, Over(x), half: Half(m, x), radiusTop: CutAbove(Half(m, x)), radiusBottom: 0);
        Section Lower(double x) => new(x, Under(m, x), -Slot, half: Half(m, x), radiusTop: 0, radiusBottom: CutBelow(Half(m, x)));
        double[] places = [back, m.Receiver + 26, m.Receiver + 50];
        yield return new("handguard top", Along(1, 0, [.. places.Append((m.Receiver + front) / 2).Append(front - 4).Select(Upper)]), Treatment.Painted);
        yield return new("handguard", Along(0, 1, [.. places.Append(hand).Append((hand + front) / 2).Append(front - 4).Select(Lower)]), Treatment.Painted);
        var (first, last) = (m.Receiver + 24, front - 12);
        yield return new("handguard bars", Join([.. Enumerable.Range(0, Bars).Select(i => first + i * (last - first) / (Bars - 1)).Select(x => Along(0, 0,
            Bar(x - 4), Bar(x + 4)))]), Treatment.Painted);
        Section Bar(double x) => new(x, -Slot - 1, Slot + 1, half: Half(m, x) - 1.2, radiusTop: 0, radiusBottom: 0);

        // The end is a ring with the barrel free in it.
        yield return new("handguard cap", Bored(m.BarrelRadius + 2.6,
            (front - 9, slim + 1.3, 0.56 * slim), (front - 1.5, slim + 1.3, 0.56 * slim), (front, slim - 0.2, 0.56 * slim)), Treatment.BlackAnodisedMetal);

        // The support: a yoke under the front, an axle through it, and on each side a leg that is drawn in, and its foot.
        var (axle, foot) = (front - 24, m.Receiver + 42);
        var hinge = (X: axle, Y: -slim - 1.5, Z: 0.78 * slim);
        var end = (X: foot, Y: Under(m, foot) + 3.5, Z: Half(m, foot) - 1);
        yield return new("support yoke", Along(1, 1, Yoke(axle - 12), Yoke(axle + 10)), Treatment.PhosphatedSteel);
        Section Yoke(double x) => new(x, -slim - 7.5, -slim + 6, half: 0.78 * slim - 4.5, radiusTop: 0.5, radiusBottom: 3);
        (double X, double Y, double Z) Leg(double part, int side) => (
            hinge.X + part * (end.X - hinge.X), hinge.Y + part * (end.Y - hinge.Y), side * (hinge.Z + part * (end.Z - hinge.Z)));
        yield return new("support legs", Join([.. new[] { 1, -1 }.SelectMany(side => new[] { Rod(Leg(-0.03, side), Leg(0.56, side), 5.2), Rod(Leg(0.5, side), Leg(0.93, side), 3.7) })]), Treatment.AnodisedMetal);
        yield return new("support axle", CarbineShapes.Bolt((hinge.X, hinge.Y), 3.4, -hinge.Z - 7, hinge.Z + 7), Treatment.TurnedSteel);
        yield return new("support feet", Join([.. new[] { 1, -1 }.Select(side => Rod(Leg(0.9, side), Leg(1, side), 6.3))]), Treatment.Rubber);
    }

    private static IEnumerable<WearPlace> Wears(CarbineLayout m)
    {
        var (front, slim) = (Front(m), Slim(m));
        return
        [
            .. CarbineWear.SupportHand(m, 20),
            CarbineWear.Knock("handguard cap", At(front - 4, -slim), At(front - 4, slim), 24, 0.8),
            CarbineWear.Rub("left handguard", At(m.Receiver + 30, 8, -Half(m, m.Receiver + 30)), At(front - 20, 8, -slim), 22, 0.7),
            .. CarbineWear.BothSides(CarbineWear.Knock("support legs", At(front - 30, -slim - 5, 0.8 * slim), At((m.Receiver + front) / 2, -slim - 8, slim), 13, 0.7)),
            .. CarbineWear.BothSides(CarbineWear.Dirt("support feet", At(m.Receiver + 40, Under(m, m.Receiver + 42), 20), At(m.Receiver + 60, Under(m, m.Receiver + 60), 20), 14, 0.9)),
            .. CarbineWear.BothSides(CarbineWear.Dirt("handguard slots", At(m.Receiver + 30, 0, 18), At(front - 20, 0, slim), 8, 0.5)),
            CarbineWear.Gas("handguard cap", At(front, 0), At(front + 6, 0), 26, 0.2),
        ];
    }
}
