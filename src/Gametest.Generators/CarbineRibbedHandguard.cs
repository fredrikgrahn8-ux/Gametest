using static Gametest.Generators.CarbineShapes;

namespace Gametest.Generators;

/// <summary>
/// A closed handguard: a steel jacket round the barrel with upright cooling ribs, a plastic tray under it for the hand, and
/// a thick plate in front that holds it all together and stops the hand.
/// </summary>
internal static class CarbineRibbedHandguard
{
    private const double PlateThick = 13;
    private const double GasBlock = 22;

    // Between tray and jacket: a little under the bore.
    private const double Parting = -3;

    /// <summary>The library's entry. It does without the spine.</summary>
    public static CarbinePart Part { get; } = CarbinePart.Handguard("handguard-ribbed", "ribbed handguard", Build, Wears);

    private static IEnumerable<TargetPart> Build(CarbineLayout m)
    {
        const int ribs = 9;
        var (d, back, front) = (m.BarrelRadius, m.GuardBack + 5, m.GuardFront);
        var inside = front - PlateThick;

        Section Tray(double x) => new(x, m.GuardUnderside(x), Parting, HalfBottom: 19, HalfTop: 22, RadiusTop: 0, RadiusBottom: 7);
        yield return new("handguard tray", Along(0, 2, Tray(back), Tray(inside + 3)), Treatment.Moulded);

        Section Jacket(double x) => new(x, Parting - 4, m.SpineTop(x) - 7, HalfBottom: 18.5, HalfTop: 17, RadiusTop: 5, RadiusBottom: 0);
        var (first, last) = (m.GuardBack + 28, inside - 10);
        var pitch = (last - first) / (ribs - 1);
        var thick = Math.Min(0.3 * pitch, 5.5);
        Section Rib(double x, double middle) => new(x, Parting - 2, m.SpineTop(middle) - 1, half: 23, radiusTop: 7, radiusBottom: 0);
        yield return new("handguard", Join([
            Along(1, 0, Jacket(back), Jacket(inside + 3)),
            .. Enumerable.Range(0, ribs).Select(i => first + i * pitch).Select(x => Along(1, 0, Rib(x - thick / 2, x), Rib(x + thick / 2, x))),
        ]), Treatment.Painted);

        // The bead goes up over the jacket where it meets the plate.
        var seam = Jacket(inside);
        var (foot, shoulder, head) = (seam.HalfBottom, seam.HalfTop, seam.Top);
        yield return new("handguard welds", Bead(2.2,
            At(inside, Parting - 3, foot), At(inside, head - 5, shoulder + 0.4), At(inside, head, shoulder - 4.6),
            At(inside, head, 4.6 - shoulder), At(inside, head - 5, -shoulder - 0.4), At(inside, Parting - 3, -foot)), Treatment.RawSteel);

        Section End(double x, double less) => new(
            x, m.GuardUnderside(front) - 5 + less, m.SpineTop(front) + 2 - less, half: 25 - less, radiusTop: 7, radiusBottom: 7);
        yield return new("handguard plate", Along(1, 1, End(inside, 0), End(front - 1.8, 0), End(front, 1.8)), Treatment.Painted);

        // Four bolts draw the plate back against the jacket.
        var (low, high) = (m.GuardUnderside(front) + 4, m.SpineTop(front) - 7);
        yield return new("handguard bolts", Join(
            [.. new[] { (17.5, low), (17.5, high), (-17.5, low), (-17.5, high) }.Select(p => Bar(
                (front - 3, Hexagon(p)), (front + 4, Hexagon(p))))]), Treatment.TreatedSteel);

        Section Block(double x, double less) => new(
            x, -d - 4 + less, d + 5 - less, half: d + 3.5 - less, radiusTop: 4, radiusBottom: 4);
        yield return new("gas block", Along(1, 1,
            Block(front - 1, 0), Block(front + GasBlock - 2, 0), Block(front + GasBlock, 2)), Treatment.CastSteel);
    }

    private static (double, double)[] Hexagon((double Z, double Y) middle) =>
        [.. Profiles.Ellipse(8, 8, 6).Select(p => (middle.Z + p.U, middle.Y + p.V))];

    private static IEnumerable<WearPlace> Wears(CarbineLayout m)
    {
        var (back, front) = (m.GuardBack + 24, m.GuardFront);
        double Edge(double x) => m.SpineTop(x) - 5;
        return
        [
            .. CarbineWear.SupportHand(m, 20),
            CarbineWear.Knock("handguard plate", At(front - 6, m.GuardUnderside(front)), At(front - 6, m.SpineFront), 42, 1),
            CarbineWear.Knock("ribs", At(back, Edge(back), 20), At(front - 20, Edge(front), 20), 15, 0.8),
            CarbineWear.Knock("ribs", At(back, Edge(back), -20), At(front - 20, Edge(front), -20), 15, 0.8),
            CarbineWear.Rub("left handguard", At(m.GuardBack, m.Top - 12, -23), At(front, m.SpineFront - 10, -23), 24, 0.8),
            CarbineWear.Dirt("between the ribs", At(back, 6, 18), At(front - 16, 6, 18), 20, 0.9),
            CarbineWear.Dirt("between the ribs", At(back, 6, -18), At(front - 16, 6, -18), 20, 0.9),
            CarbineWear.Gas("gas block", At(front + 4, 0), At(front + 18, 0), 40, 0.6),
        ];
    }
}
