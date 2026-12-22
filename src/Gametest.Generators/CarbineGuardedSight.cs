using System.Numerics;
using static Gametest.Generators.CarbineShapes;

namespace Gametest.Generators;

/// <summary>
/// A plain sight in a cage: a square block with a lens in it on a stout post, and round it two hoops of bent flat bar, one
/// in front and one behind, with a bar along each side between them. The hoops are welded to a foot that is clamped to the rail.
/// </summary>
internal static class CarbineGuardedSight
{
    private const double FootHalfLength = 32;

    /// <summary>The library's entry.</summary>
    public static CarbinePart Part { get; } = CarbinePart.Sight(
        "sight-guarded", "guarded sight", Build, Wears, m => (m.Receiver / 2, m.SightAxis), FootHalfLength);

    // The hoops: how far from the sight's middle, how broad and thick the bar is, and how far out and up it goes.
    private const double Hoop = 26;
    private const double Broad = 10;
    private const double Thick = 5;
    private const double Aside = 21;
    private const double Over = 22;

    private static IEnumerable<TargetPart> Build(CarbineLayout m)
    {
        const double lens = 10.5;
        var (middle, axis, rail) = (m.Receiver / 2, m.SightAxis, m.RailTop);
        var foot = rail + 4;
        yield return new("sight mount", Join([
            Upright(1,
                new(m.Top + 1, middle, FootHalfLength, Aside + 1.5, 3), new(foot - 1.5, middle, FootHalfLength, Aside + 1.5, 3),
                new(foot, middle, FootHalfLength - 1.5, Aside, 3)),
            Upright(1, new(foot - 1, middle - 2, 18, 13, 3), new(axis - 11, middle - 2, 15, 10, 3)),
            // It is drawn together under the rail's teeth by two bolts.
            Bolt((middle - 21, m.Top + 5.6), 4, -Aside - 4.5, Aside + 4.5), Bolt((middle + 21, m.Top + 5.6), 4, -Aside - 4.5, Aside + 4.5),
        ]), Treatment.PhosphatedSteel);

        yield return new("sight block", Raised(Bored(
            lens, (middle - 21, 12.5, 4), (middle - 19, 14, 4), (middle + 15, 14, 4), (middle + 17, 12.5, 4)), axis), Treatment.CastSteel);
        // Its edge is not round, but is inside the block.
        var edge = (lens + 0.2) / Math.Cos(Math.PI / 8);
        yield return new("sight pane", Round(Axis.X, (middle, axis, 0), 8, (-16, edge), (12, edge)), Treatment.Glass);
        yield return new("sight knobs", Round(
            Axis.Z, (middle - 2, axis, 0), 10, (12.5, 5.5), (17.5, 5.5), (18.5, 4.5)), Treatment.TurnedSteel);

        // Each hoop is one flat bar, bent at the shoulders. The bars between them lie in the bends.
        var (side, over, bend) = (Aside - Thick / 2, axis + Over - Thick / 2, 7.0);
        Mesh Bent(double x) => Sweep.Along(
            [
                At(x, foot - 2, side), At(x, over - bend, side), At(x, over, side - bend),
                At(x, over, bend - side), At(x, over - bend, -side), At(x, foot - 2, -side),
            ],
            Rectangle(Broad, Thick), Crease, Vector3.UnitZ);
        Mesh Between(int way) => Along(1, 1, new[] { middle - Hoop, middle + Hoop }.Select(x => new Section(
            x, over - 7.5, over + 0.5, half: 4, radiusTop: 2, radiusBottom: 2, z: way * (side - 4))).ToArray());
        yield return new("sight guard", Join([Bent(middle - Hoop), Bent(middle + Hoop), Between(1), Between(-1)]), Treatment.Painted);

        // Across each hoop's feet, outside.
        Mesh Seam(double x, int way) => Bead(1.7, At(x - Broad / 2 - 0.5, foot + 0.3, way * Aside), At(x + Broad / 2 + 0.5, foot + 0.3, way * Aside));
        yield return new("sight welds", Join([
            Seam(middle - Hoop, 1), Seam(middle - Hoop, -1), Seam(middle + Hoop, 1), Seam(middle + Hoop, -1),
        ]), Treatment.RawSteel);
    }

    private static IEnumerable<WearPlace> Wears(CarbineLayout m)
    {
        var (middle, axis, top) = (m.Receiver / 2, m.SightAxis, m.SightAxis + Over - 1);
        return
        [
            CarbineWear.Knock("sight guard", At(middle + Hoop, top, -16), At(middle + Hoop, top, 16), 16, 0.8),
            CarbineWear.Knock("sight guard", At(middle - Hoop, top, -16), At(middle - Hoop, top, 16), 16, 0.6),
            CarbineWear.Knock("sight guard", At(middle - Hoop, top - 5, 18), At(middle + Hoop, top - 5, 18), 12, 0.6),
            CarbineWear.Knock("sight guard", At(middle - Hoop, top - 5, -18), At(middle + Hoop, top - 5, -18), 12, 0.6),
            CarbineWear.Touch("sight knob", At(middle - 2, axis, 17), At(middle - 2, axis, 19), 12, 0.7),
            CarbineWear.Rub("sight guard", At(middle - Hoop, axis, -Aside), At(middle - Hoop, axis + 12, -Aside), 16, 0.7),
            CarbineWear.Rub("sight guard", At(middle + Hoop, axis, -Aside), At(middle + Hoop, axis + 12, -Aside), 16, 0.7),
            CarbineWear.Dirt("sight foot", At(middle - 26, m.RailTop + 6), At(middle + 26, m.RailTop + 6), 22, 0.8),
            CarbineWear.Dirt("sight pane", At(middle - 20, axis - 9), At(middle + 16, axis - 9), 14, 0.5),
        ];
    }
}
