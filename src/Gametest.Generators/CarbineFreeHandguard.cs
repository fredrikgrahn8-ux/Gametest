using static Gametest.Generators.CarbineShapes;

namespace Gametest.Generators;

/// <summary>
/// A long handguard of the kind that is held at the receiver only and leaves the barrel free, with a ring of air round it in front, so that nothing the hand does bends it: eight-sided, slim towards the front, with a row of open slots along each
/// side to cool the barrel. Under it a support is folded: two legs that hang from an axle in front and lie
/// along its lower corners, clear of them, drawn in, with their feet at the hand's end.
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
    private static double CutAbove(double half) => 0.44 * half;

    private static double CutBelow(double half) => 0.6 * half;

    private static IEnumerable<TargetPart> Build(CarbineLayout m)
    {
        var (back, front, hand, slim) = (m.GuardBack + 5, Front(m), m.Measures.SupportHand.X, Slim(m));
        double Over(double x) => Follow(x, (back, m.Top - 1.5), (m.Receiver + 50, slim + 3), (front, slim));
        Section Lower(double x) => new(x, Under(m, x), -Slot, half: Half(m, x), radiusTop: 0, radiusBottom: CutBelow(Half(m, x)));
        double[] places = [back, m.Receiver + 26, m.Receiver + 50];
        // The corners between its eight sides are broken once more, so that the paint has no sharp edge there to go from.
        Frame Roof(double x)
        {
            var (half, top) = (Half(m, x), Over(x));
            var cut = CutAbove(half);
            const double broken = 1.8;
            (double Z, double Y)[] right =
                [(half, Slot), (half, top - cut - broken), (half - 0.7 * broken, top - cut + 0.7 * broken), (half - cut + 0.7 * broken, top - 0.7 * broken), (half - cut - broken, top)];
            return new(At(x, 0), System.Numerics.Vector3.UnitZ, System.Numerics.Vector3.UnitY, [.. right.Concat(right.Reverse().Select(p => (Z: -p.Z, p.Y))).Select(p => (M(p.Z), M(p.Y)))]);
        }

        yield return new("handguard top", Loft.Between(
            [.. places.Append((m.Receiver + front) / 2).Append(front - 4).Select(Roof)], Crease, capsFromMiddle: true), Treatment.Painted);
        yield return new("handguard", Along(0, 1, [.. places.Append(hand).Append((hand + front) / 2).Append(front - 4).Select(Lower)]), Treatment.Painted);
        var (first, last) = (m.Receiver + 24, front - 12);
        yield return new("handguard bars", Join([.. Enumerable.Range(0, Bars).Select(i => first + i * (last - first) / (Bars - 1)).Select(x => Along(0, 0,
            Bar(x - 4), Bar(x + 4)))]), Treatment.Painted);
        Section Bar(double x) => new(x, -Slot - 1, Slot + 1, half: Half(m, x) - 1.2, radiusTop: 0, radiusBottom: 0);

        // The end is a ring with the barrel free in it.
        yield return new("handguard cap", Bored(m.BarrelRadius + 2.6,
            (front - 9, slim + 1.3, CutAbove(slim)), (front - 1.5, slim + 1.3, CutAbove(slim)), (front, slim - 0.2, CutAbove(slim))), Treatment.BlackAnodisedMetal);

        // The support: a yoke under the front, an axle through it, and on each side a leg that is drawn in, and its foot.
        var (hinge, end) = Folded(m);
        (double X, double Y, double Z) Leg(double part, int side) => (
            hinge.X + part * (end.X - hinge.X), hinge.Y + part * (end.Y - hinge.Y), side * (hinge.Z + part * (end.Z - hinge.Z)));
        Section Yoke(double x) => new(x, hinge.Y - 5, -slim + 6, HalfBottom: hinge.Z - Leg1 - 3.5, HalfTop: hinge.Z - Leg1 - 0.6, RadiusTop: 0, RadiusBottom: 0);
        yield return new("support yoke", Along(0, 0, Yoke(hinge.X - 9), Yoke(hinge.X + 9)), Treatment.PhosphatedSteel);
        yield return new("support legs", Join([.. new[] { 1, -1 }.SelectMany(side => new[] { Rod(Leg(-0.02, side), Leg(0.56, side), Leg1), Rod(Leg(0.5, side), Leg(0.94, side), Leg2) })]), Treatment.AnodisedMetal);
        yield return new("support axle", CarbineShapes.Bolt((hinge.X, hinge.Y), 3.2, -hinge.Z - 7, hinge.Z + 7), Treatment.TurnedSteel);
        yield return new("support feet", Join([.. new[] { 1, -1 }.Select(side => Rod(Leg(0.91, side), Leg(1, side), Foot))]), Treatment.Rubber);
    }

    // The leg's radius, that of what is drawn into it, and the foot's; and the air between them and the handguard.
    private const double Leg1 = 5;
    private const double Leg2 = 3.7;
    private const double Foot = 6;
    private const double Clear = 0.6;

    /// <summary>
    /// The line that the right leg lies on when it is folded, from its hinge to its foot. It is straight, and the handguard's lower corner is not: so it is moved out, away from the corner's flat side,
    /// until it is clear of it all along.
    /// </summary>
    private static ((double X, double Y, double Z) Hinge, (double X, double Y, double Z) Foot) Folded(CarbineLayout m)
    {
        var (from, to) = (Front(m) - 22, m.Receiver + 40);
        // Out from the corner's flat side is out and down alike: there it is so far, and along it so high.
        double Side(double x) => Half(m, x) - Under(m, x) - CutBelow(Half(m, x));
        double Needed(double x, double radius) => Side(x) + Math.Sqrt(2) * (radius + Clear);
        // Up along it, so that nothing hangs too far under the hand: more on a thin barrel, whose handguard is small.
        double Height(double x) => Half(m, x) + Under(m, x) + 6 + 0.6 * (13 - m.BarrelRadius);
        var (first, last) = (Needed(from, Leg1), Needed(to, Foot));
        var more = Enumerable.Range(0, 41).Max(i =>
        {
            var part = i / 40.0;
            return Needed(from + part * (to - from), part > 0.88 ? Foot : Leg1) - (first + part * (last - first));
        });
        (double, double, double) At(double x, double aside) => (x, (Height(x) - aside) / 2, (Height(x) + aside) / 2);
        return (At(from, first + more), At(to, last + more));
    }

    private static IEnumerable<WearPlace> Wears(CarbineLayout m)
    {
        var (front, slim) = (Front(m), Slim(m));
        var (hinge, foot) = Folded(m);
        return
        [
            .. CarbineWear.SupportHand(m, 20),
            CarbineWear.Knock("handguard cap", At(front - 4, -slim), At(front - 4, slim), 24, 0.8),
            CarbineWear.Rub("left handguard", At(m.Receiver + 30, 8, -Half(m, m.Receiver + 30)), At(front - 20, 8, -slim), 22, 0.7),
            .. CarbineWear.BothSides(CarbineWear.Knock("support legs", At(hinge.X, hinge.Y - 4, hinge.Z), At((hinge.X + foot.X) / 2, (hinge.Y + foot.Y) / 2 - 4, (hinge.Z + foot.Z) / 2), 12, 0.7)),
            .. CarbineWear.BothSides(CarbineWear.Dirt("support feet", At(foot.X, foot.Y, foot.Z), At(foot.X + 18, foot.Y, foot.Z), 14, 0.9)),
            .. CarbineWear.BothSides(CarbineWear.Dirt("handguard slots", At(m.Receiver + 30, 0, 18), At(front - 20, 0, slim), 8, 0.5)),
        ];
    }
}
