using static Gametest.Generators.CarbineShapes;

namespace Gametest.Generators;

/// <content>What the parts in the slots are fastened to: the spine, the barrel, the rail and the receiver's two bands.</content>
public static partial class CarbineTarget
{
    // Where the spine stops, inside the bands on the receiver, when no part lengthens it.
    private const double SpineBack = -8;

    /// <summary>
    /// The spine carries everything. On the receiver it is raised over the shoulders. What it does inside the receiver is
    /// not seen, and so it goes straight there from the one depth to the other. A stock may lengthen it rearward and a
    /// handguard forward, and it is then one piece with no joint; else it stops inside the bands.
    /// </summary>
    private static TargetPart Spine(CarbineLayout m, CarbineParts parts) =>
        Spine(m, parts, new(SpineBack, m.Top - 25, m.Top), new(m.Receiver, m.BarrelClear, m.Top));

    /// <summary>A spine that passes these sections on the receiver, and goes on where the parts lengthen it.</summary>
    internal static TargetPart Spine(CarbineLayout m, CarbineParts parts, params SpineSection[] own)
    {
        var sections = own.Concat(parts.All.SelectMany(p => p.Spine(m))).OrderBy(s => s.X).Select(s => new Section(
            s.X, s.Bottom, s.Top, HalfBottom: 15.5, HalfTop: 13, RadiusTop: 5, RadiusBottom: 0));
        return new("spine", Along(3, 0, [.. sections]), Treatment.PaintedDark);
    }

    private static TargetPart Barrel(CarbineLayout m, CarbineParts parts)
    {
        var (r, d) = (m.Receiver, m.BarrelRadius);
        // DRILL 18: the barrel drawn a fifth longer than the weapon's own measure of it.
        return new("barrel", Round(Axis.X, default, 18,
            (r - 6, d + 2.2), (r + 40, d + 3), (r + 48, d), (m.Muzzle + 0.2 * m.Barrel - parts[CarbineSlot.Muzzle].BarrelBehindMuzzle, d)), Treatment.BluedSteel);
    }

    /// <summary>The bands round the receiver's two ends. A stock and a handguard begin inside them.</summary>
    /// <param name="m">The layout.</param>
    /// <param name="treatment">What they are made of.</param>
    /// <param name="broken">How much lower they are at their ends than in their middle, and how long the slope is; the handguard's band only ahead of the receiver.</param>
    internal static IEnumerable<TargetPart> Bands(CarbineLayout m, Treatment treatment, (double Less, double Long)? broken = null)
    {
        var (less, slope) = broken ?? (2, 2);
        Section Clamp(double x, double less) => new(
            x, -0.37 * m.Height - CarbineLayout.BandProud + less, m.Top + CarbineLayout.BandProud - 1 - less,
            half: CarbineLayout.ReceiverHalf + CarbineLayout.BandProud - less, radiusTop: 9, radiusBottom: 8);
        yield return new("stock band", Along(2, 2,
            Clamp(-16, less), Clamp(-16 + slope, 0), Clamp(2.5 - slope, 0), Clamp(2.5, less)), treatment);
        yield return new("handguard band", GuardBand(m, m.GuardBack, m.GuardBack + 18, less, slope), treatment);
    }

    /// <summary>
    /// A band round barrel and spine, from one x to another: the one on the receiver's front, and any like it further on. In front it may slope more than a
    /// broken edge does.
    /// </summary>
    internal static Mesh GuardBand(CarbineLayout m, double from, double to, double broken = 2, double slope = 2)
    {
        Section Edge(double x, double less) => new(
            x, m.GuardUnderside(x) - CarbineLayout.BandProud + less, m.SpineTop(x) + CarbineLayout.BandProud - 1 - less,
            half: m.GuardHalf(x) + CarbineLayout.BandProud - less, radiusTop: 10, radiusBottom: 10);
        return Along(2, 2, Edge(from, 2), Edge(from + 2, 0), Edge(to - slope, 0), Edge(to, broken));
    }

    internal static TargetPart Rail(CarbineLayout m, CarbineParts parts)
    {
        const int places = 12;
        const double length = 7;
        var (top, back, front) = (m.Top, 14.0, m.Receiver - 9);
        // The last tooth ends with the rail.
        var pitch = (front - back - length) / (places - 1);
        Section Base(double x) => new(x, top - 1.5, top + 2.6, half: 8, radiusTop: 0, radiusBottom: 0);
        (double, double)[] tooth = [(10.6, top + 1.6), (9.2, m.RailTop), (-9.2, m.RailTop), (-10.6, top + 1.6)];
        // The teeth are left out under the sight's mount, where they would not be seen.
        var (middle, bare) = (m.Receiver / 2, parts[CarbineSlot.Sight].BareRail);
        var teeth = Enumerable.Range(0, places)
            .Select(i => back + i * pitch)
            .Where(x => bare <= 0 || x + length < middle - bare || x > middle + bare)
            .Select(x => Bar((x, tooth), (x + length, tooth)));
        return new("rail", Join([Along(0, 0, Base(back - 1), Base(front + 1)), .. teeth]), Treatment.PhosphatedSteel);
    }
}
