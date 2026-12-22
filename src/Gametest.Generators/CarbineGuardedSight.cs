using System.Numerics;
using static Gametest.Generators.CarbineShapes;

namespace Gametest.Generators;

/// <summary>
/// A plain sight in a guard: a square block with a lens in it, and close round it two hoops of bent flat bar, one in front and one
/// behind, with a bar along each side between them. They are welded to a deck, and all that is under it is a solid web on a foot that is
/// clamped to the rail. So only the web is longer where the sight is high, and the guard is always as small.
/// </summary>
internal static class CarbineGuardedSight
{
    private const double FootHalfLength = 32;

    /// <summary>The library's entry.</summary>
    public static CarbinePart Part { get; } = CarbinePart.Sight(
        "sight-guarded", "guarded sight", Build, Wears, FootHalfLength);

    // The hoops: how far from the sight's middle, how broad and thick the bar is, and how far out and up it goes.
    private const double Hoop = 25;
    private const double Broad = 9;
    private const double Thick = 5;
    private const double Aside = 21.5;
    private const double Over = 21.5;

    // How far under the sight line the deck's top is.
    private const double Deck = 17;

    private static IEnumerable<TargetPart> Build(CarbineLayout m)
    {
        const double lens = 10.5;
        var (middle, axis, rail) = (m.Receiver / 2, m.SightAxis, m.RailTop);
        var (foot, deck) = (rail + 3.5, axis - Deck);
        // Two plates and a web between them, set in from both, as in a crane's beam.
        Mesh Plate(double low, double high, double length, double half) => Upright(1,
            new(low, middle, length, half, 3), new(high - 1.2, middle, length, half, 3), new(high, middle, length - 1.2, half - 1.2, 3));
        yield return new("sight mount", Join([
            Plate(m.Top + 1, foot, FootHalfLength, Aside - 1),
            Upright(1, new(foot - 1, middle, 28, 15, 4), new(deck - 1.5, middle, 26, 13.5, 4)),
            // It is drawn together under the rail's teeth by two bolts.
            Bolt((middle - 21, m.Top + 4.9), 4, -Aside - 2, Aside + 2), Bolt((middle + 21, m.Top + 4.9), 4, -Aside - 2, Aside + 2),
        ]), Treatment.PhosphatedSteel);
        yield return new("sight deck", Plate(deck - 4.5, deck, Hoop + Broad / 2 + 1.5, Aside + 1.5), Treatment.PhosphatedSteel);

        yield return new("sight block", Raised(Join([
            Bored(lens, (middle - 24, 13, 4), (middle - 22, 14.5, 4), (middle + 20, 14.5, 4), (middle + 22, 13, 4)),
            Upright(1, new(-Deck - 1, middle - 1, 18, 11, 3), new(-13.5, middle - 1, 18, 11, 3)),
        ]), axis), Treatment.Painted);
        yield return new("sight pane", Lens((middle, axis, 0), lens, -16, 14), Treatment.Glass);
        yield return new("sight knobs", Knob(Axis.Z, (middle - 2, axis, 0), 5.5, 13, 19.5), Treatment.TurnedSteel);

        // Each hoop is one flat bar, bent at the shoulders. The bars between them lie in the bends.
        var (side, over, bend) = (Aside - Thick / 2, axis + Over - Thick / 2, 7.0);
        Mesh Bent(double x) => Sweep.Along(
            [
                At(x, deck - 2, side), At(x, over - bend, side), At(x, over, side - bend),
                At(x, over, bend - side), At(x, over - bend, -side), At(x, deck - 2, -side),
            ],
            Rectangle(Broad, Thick), Crease, Vector3.UnitZ);
        Mesh Between(int way) => Along(1, 1, new[] { middle - Hoop, middle + Hoop }.Select(x => new Section(
            x, over - 7.5, over + 0.5, half: 4, radiusTop: 2.4, radiusBottom: 2.4, z: way * (side - 4))).ToArray());
        yield return new("sight guard", Join([Bent(middle - Hoop), Bent(middle + Hoop), Between(1), Between(-1)]), Treatment.PhosphatedSteel);

        // Across each hoop's feet, outside.
        Mesh Seam(double x, int way) => Bead(1.7, At(x - Broad / 2 - 0.5, deck + 0.3, way * Aside), At(x + Broad / 2 + 0.5, deck + 0.3, way * Aside));
        yield return new("sight welds", Join([
            Seam(middle - Hoop, 1), Seam(middle - Hoop, -1), Seam(middle + Hoop, 1), Seam(middle + Hoop, -1),
        ]), Treatment.RawSteel);
    }

    private static IEnumerable<WearPlace> Wears(CarbineLayout m)
    {
        var (middle, axis, top) = (m.Receiver / 2, m.SightAxis, m.SightAxis + Over - 1);
        return
        [
            CarbineWear.Knock("sight guard", At(middle + Hoop, top, -16), At(middle + Hoop, top, 16), 13, 0.5),
            CarbineWear.Knock("sight guard", At(middle - Hoop, top, -16), At(middle - Hoop, top, 16), 13, 0.3),
            .. CarbineWear.BothSides(CarbineWear.Knock("sight guard", At(middle - Hoop, top - 5, 18), At(middle + Hoop, top - 5, 18), 10, 0.3)),
            CarbineWear.Touch("sight knob", At(middle - 2, axis, 17), At(middle - 2, axis, 19), 12, 0.7),
            CarbineWear.Rub("sight guard", At(middle - Hoop, axis, -Aside), At(middle - Hoop, axis + 12, -Aside), 12, 0.25),
            CarbineWear.Rub("sight guard", At(middle + Hoop, axis, -Aside), At(middle + Hoop, axis + 12, -Aside), 12, 0.25),
            CarbineWear.Dirt("sight foot", At(middle - 26, m.RailTop + 6), At(middle + 26, m.RailTop + 6), 22, 0.8),
            CarbineWear.Dirt("sight deck", At(middle - 24, axis - Deck + 1), At(middle + 24, axis - Deck + 1), 14, 0.7),
        ];
    }
}
