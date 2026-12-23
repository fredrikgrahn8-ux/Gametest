using static Gametest.Generators.CarbineShapes;

namespace Gametest.Generators;

/// <summary>
/// A solid stock built like a crane's beam: the spine on top, a thick plate as the foot, and a web between them that is
/// set in from both. It is slim behind the receiver, where the hand is, and deep at the butt, where a weight that takes up
/// the recoil lies behind a cover, bolted through from side to side.
/// </summary>
internal static class CarbineSolidStock
{
    private const double Web = 12.5;
    private const double Foot = 19;
    private const double FootThick = 7;

    /// <summary>The library's entry. The spine is the beam's upper side and ends in the butt plate.</summary>
    public static CarbinePart Part { get; } = CarbinePart.Stock(
        "stock-solid", "solid stock", Build, Wears, m => [new(m.Butt - 3, m.Top - 25, m.Top)]);

    private static IEnumerable<TargetPart> Build(CarbineLayout m)
    {
        var (top, butt, under) = (m.Top, m.Butt, m.Top - 25);
        var (waist, knee, heel, toe) = Line(m);

        // Every upright joint is inside the spine above and the foot below.
        Section Core(double x, double low) => new(x, low, under + 3, half: Web, radiusTop: 0, radiusBottom: 0);
        yield return new("stock web", Along(0, 0,
            Core(-6, waist), Core(knee, waist), Core(heel, toe), Core(butt - 1, toe)), Treatment.Painted);

        yield return new("stock foot", Sweep.Along(
            [At(-7, waist), At(knee, waist), At(heel, toe), At(butt - 2, toe)],
            Profiles.RoundedRectangle(M(2 * Foot), M(FootThick), M(1.8), 1), Crease), Treatment.Painted);

        // The cover follows the foot's slope and leaves the same strip of web all round.
        const double strip = 9;
        var (front, back) = (heel + strip, butt + 7 + strip);
        var (low, high) = (toe + FootThick / 2 + strip, under - strip + 2);
        var lean = (knee - heel) * (high - low) / (waist - toe);
        // The upper corner in front would be a thin point, and is cut off.
        const double cut = 11;
        var tip = front + lean * (high - cut - low) / (high - low);
        (double, double)[] cover = [(back, low), (front, low), (tip, high - cut), (tip, high), (back, high)];
        yield return new("stock cover", Plate(-Web - 3.5, Web + 3.5, 1.5, cover), Treatment.Painted);
        yield return new("stock bolts", Join(
            [.. new[] { (back + 8, low + 8), (front - 3, low + 8), (tip - 8, high - 8), (back + 8, high - 8) }
                .Select(p => Bolt(p, 4, -Web - 6, Web + 6))]), Treatment.TreatedSteel);

        Mesh Seam(int side, double half, params (double X, double Y)[] path) => Bead(2, [.. path.Select(p => At(p.X, p.Y, side * half))]);
        yield return new("stock welds", Join([.. new[] { -1, 1 }.SelectMany(side => new[]
        {
            Seam(side, Web, (-10, waist + 3.6), (knee - 1.5, waist + 3.6), (heel - 1.5, toe + 3.6), (butt, toe + 3.6)),
            Seam(side, Web + 0.6, (-10, under - 0.4), (butt, under - 0.4)),
        })]), Treatment.RawSteel);

        // The cheek lies on a rubber pad, which is let into a holder of bent plate over the cold spine. It rises softly from it at both ends.
        var (behind, ahead) = (butt + 11, butt + 0.47 * m.Stock);
        Section Holder(double x, double less) => new(
            x, top - 17 + less, top - 3 - less, half: 21 - less, radiusTop: 2, radiusBottom: 2);
        yield return new("cheek holder", Along(1, 1,
            Holder(behind - 2.5, 0), Holder(ahead + 1.5, 0), Holder(ahead + 3, 1.5)), Treatment.Painted);
        Section Cheek(double x, double lift, double less) => new(
            x, top - 12, top + lift, HalfBottom: 19.5 - less, HalfTop: 17.5 - less, RadiusTop: 7, RadiusBottom: 0);
        yield return new("cheek piece", Along(3, 0,
            Cheek(behind, 1, 1.5), Cheek(behind + 5, 4, 0), Cheek(ahead - 26, 7.5, 0), Cheek(ahead - 11, 6, 0), Cheek(ahead, 0.8, 2)), Treatment.Rubber);

        Section Rear(double x, double less) => new(
            x, toe - 6 + less, top + 2 - less, half: 21.5 - less, radiusTop: 5, radiusBottom: 5);
        yield return new("butt plate", Along(1, 1, Rear(butt - 2, 0), Rear(butt + 5.5, 0), Rear(butt + 7, 1.5)), Treatment.RawSteel);
        Section Pad(double x, double less) => new(
            x, toe - 5 + less, top + 1 - less, half: 20.5 - less, radiusTop: 6, radiusBottom: 6);
        yield return new("butt pad", Along(2, 2, Pad(-m.Stock, 3), Pad(-m.Stock + 4, 0), Pad(butt, 0)), Treatment.Rubber);
    }

    /// <summary>
    /// The foot's middle line: its height at the waist, where it leaves that forward and where it comes down again, and its
    /// height at the butt. The waist is inside the band on the receiver, and well over the hand on the grip.
    /// </summary>
    private static (double Waist, double Knee, double Heel, double Toe) Line(CarbineLayout m) =>
        (-0.37 * m.Height + 2.5, -0.36 * m.Stock, -0.58 * m.Stock, -m.Top - 36);

    private static IEnumerable<WearPlace> Wears(CarbineLayout m)
    {
        var (waist, knee, heel, toe) = Line(m);
        var butt = m.Butt;
        return
        [
            CarbineWear.Touch("cheek", At(butt + 30, m.Top - 2), At(butt + 0.42 * m.Stock - 10, m.Top), 30, 0.9),
            .. CarbineWear.Butt(m, toe - 5, m.Top + 1),
            CarbineWear.Knock("stock foot", At(knee, waist - 3), At(heel, toe - 3), 30, 0.8),
            CarbineWear.Knock("stock foot", At(heel, toe - 3), At(butt + 10, toe - 3), 30, 1),
            CarbineWear.Rub("left stock", At(butt + 0.5 * m.Stock, m.Top - 10, -18), At(-14, m.Top - 10, -18), 26, 0.9),
            CarbineWear.Rub("stock cover", At(butt + 25, -8, -16), At(heel + 10, -8, -16), 34, 0.7),
            .. CarbineWear.BothSides(CarbineWear.Dirt("stock foot", At(-20, waist + 4, 14), At(knee, waist + 4, 14), 12, 0.8)),
            .. CarbineWear.BothSides(CarbineWear.Dirt("stock foot", At(heel, toe + 4, 14), At(butt + 8, toe + 4, 14), 14, 0.9)),
        ];
    }
}
