using Gametest.Logic.Things;

namespace Gametest.Generators;

/// <content>Where a crate is carried, dropped, stacked and stood in the mud. The form does not depend on it.</content>
public static partial class CrateForm
{
    /// <summary>All the places. Each is named for the body it is on.</summary>
    public static IReadOnlyList<WearPlace> WearPlaces(CrateRecipe recipe)
    {
        var m = new Layout(recipe);
        return [.. Handled(m), .. Knocked(m), .. Dirtied(m)];
    }

    /// <summary>The grips, the latches that a thumb works, and the lid's front edge where it is lifted.</summary>
    private static IEnumerable<WearPlace> Handled(Layout m)
    {
        var seam = m.Height - m.LidDeep;
        foreach (var end in m.Ends)
        {
            yield return ThingWear.Touch("grips", end.At(-m.HoleHalf, m.GripUp, -Layout.GripIn), end.At(m.HoleHalf, m.GripUp, -Layout.GripIn), 34, 1);
            yield return ThingWear.Touch("pockets", end.At(-0.7 * m.HoleHalf, m.HoleHigh, -20), end.At(0.7 * m.HoleHalf, m.HoleHigh, -20), 34, 0.6);
        }

        foreach (var u in m.Fastened)
        {
            yield return ThingWear.Touch("latches", m.Fronts[0].At(u, seam - 40), m.Fronts[0].At(u, seam), 26, 0.9);
            yield return ThingWear.Slide("latches", m.Fronts[0].At(u, seam), m.Fronts[0].At(u, seam + 12), 16, 0.8, ThingShapes.Up);
        }

        yield return ThingWear.Touch("frame", m.Fronts[0].At(-0.3 * m.HalfLength, seam + 4), m.Fronts[0].At(0.3 * m.HalfLength, seam + 4), 22, 0.5);
    }

    /// <summary>
    /// The corners take the knocks, and the lower ones most. The lower edges are dragged. The sides rub against other
    /// crates, and what is stood on the lid scrapes it.
    /// </summary>
    private static IEnumerable<WearPlace> Knocked(Layout m)
    {
        foreach (var (x, z) in Layout.CornerSigns)
        {
            var (u, v) = (x * (m.HalfLength - 6), z * (m.HalfBreadth - 6));
            yield return ThingWear.Knock("corners", m.Ground.At(u, v, 4), m.Ground.At(u, v, 0.6 * m.Fitting), 1.5 * m.Fitting, 1);
            yield return ThingWear.Knock("corners", m.Ground.At(u, v, m.Height - 4), m.Ground.At(u, v, m.Height - 0.5 * m.Fitting), 1.4 * m.Fitting, 0.8);
        }

        foreach (var (face, half) in m.Sides)
        {
            var side = half - m.Fitting;
            yield return ThingWear.Knock("frame", face.At(-side, Layout.Clear), face.At(side, Layout.Clear), 1.2 * m.Edge, 0.6);
            yield return ThingWear.Knock("frame", face.At(-side, m.Height - 8), face.At(side, m.Height - 8), 0.9 * m.Edge, 0.4);
        }

        var middle = (m.PanelLow + m.PanelHigh) / 2;
        foreach (var face in m.Fronts)
        {
            yield return ThingWear.Scuff("body", face.At(-0.6 * m.HalfLength, middle), face.At(0.6 * m.HalfLength, middle), 0.4 * (m.PanelHigh - m.PanelLow) + 20, 0.8);
        }

        yield return ThingWear.Scuff("lid", m.Ground.At(-0.6 * m.HalfLength, 0, m.Height), m.Ground.At(0.6 * m.HalfLength, 0, m.Height), 0.9 * m.HalfBreadth, 1);
    }

    /// <summary>Mud along the foot of every side, and what the rain leaves in the pockets and round the lid's fields.</summary>
    private static IEnumerable<WearPlace> Dirtied(Layout m)
    {
        foreach (var (face, half) in m.Sides)
        {
            yield return ThingWear.Dirt("frame", face.At(-half, 0), face.At(half, 0), 40 + 0.2 * m.Height, 0.9);
        }

        foreach (var end in m.Ends)
        {
            yield return ThingWear.Dirt("pockets", end.At(-m.HoleHalf, m.HoleLow, -50), end.At(m.HoleHalf, m.HoleLow, -50), 34, 0.9);
        }

        yield return ThingWear.Dirt("lid", m.Ground.At(-0.8 * m.HalfLength, 0, m.Height - 12), m.Ground.At(0.8 * m.HalfLength, 0, m.Height - 12), 24, 0.6);
    }
}
