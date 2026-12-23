using Gametest.Logic.Things;

namespace Gametest.Generators;

/// <content>Where a crate is carried, dropped, stacked and stood on bare ground. The form does not depend on it.</content>
public static partial class CrateForm
{
    /// <summary>All the places. Each is named for the body it is on.</summary>
    public static IReadOnlyList<WearPlace> WearPlaces(CrateRecipe recipe)
    {
        var m = new Layout(recipe);
        return [.. Handled(m), .. Knocked(m), .. Dirtied(m)];
    }

    /// <summary>The grips with the pocket's upper edge, the latches that fingers work, and the lid's edge where it is lifted.</summary>
    private static IEnumerable<WearPlace> Handled(Layout m)
    {
        foreach (var end in m.Ends)
        {
            yield return ThingWear.Touch("grips", end.At(-m.HoleHalf, m.GripUp, -Layout.GripIn), end.At(m.HoleHalf, m.GripUp, -Layout.GripIn), 34, 1);
            yield return ThingWear.Touch("pockets", end.At(-0.7 * m.HoleHalf, m.HoleHigh, -12), end.At(0.7 * m.HoleHalf, m.HoleHigh, -12), 34, 0.6);
        }

        foreach (var face in m.Fronts)
        {
            foreach (var u in m.Latches)
            {
                yield return ThingWear.Touch("latches", face.At(u - 0.4 * m.LatchHalf, m.Seam - 30), face.At(u + 0.4 * m.LatchHalf, m.Seam - 30), 26, 0.9);
                yield return ThingWear.Slide("latches", face.At(u - 0.5 * m.LatchHalf, m.Seam + 5), face.At(u + 0.5 * m.LatchHalf, m.Seam + 5), 14, 0.8, ThingShapes.Up);
                yield return ThingWear.Touch("lid", face.At(u - 0.8 * m.LatchHalf, m.Height - 8, -4), face.At(u + 0.8 * m.LatchHalf, m.Height - 8, -4), 24, 0.5);
            }
        }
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
            yield return ThingWear.Knock("corners", m.Ground.At(u, v, m.Height - 4), m.Ground.At(u, v, m.Height - 0.5 * m.LidDeep), 1.4 * m.Fitting, 0.8);
        }

        foreach (var (face, half) in m.Sides)
        {
            var side = half - m.Fitting;
            var name = half < m.HalfLength ? "pockets" : "shell";
            yield return ThingWear.Knock(name, face.At(-side, Layout.Clear, -Layout.WallIn), face.At(side, Layout.Clear, -Layout.WallIn), 1.2 * m.Edge, 0.6);
            yield return ThingWear.Knock("lid", face.At(-side, m.Height - 11, -4), face.At(side, m.Height - 11, -4), 0.9 * m.Edge, 0.5);
        }

        foreach (var face in m.Fronts)
        {
            // The rims stand out and take the rubbing; the recess is spared.
            var (low, high) = (Layout.Clear + 0.5 * m.Rim, m.Seam - 0.5 * m.Rim);
            yield return ThingWear.Scuff("shell", face.At(-0.8 * m.HalfLength, low, -Layout.WallIn), face.At(0.8 * m.HalfLength, low, -Layout.WallIn), 1.1 * m.Rim, 1);
            yield return ThingWear.Scuff("shell", face.At(-0.8 * m.HalfLength, high, -Layout.WallIn), face.At(0.8 * m.HalfLength, high, -Layout.WallIn), 1.1 * m.Rim, 0.8);
        }

        yield return ThingWear.Scuff("lid", m.Ground.At(-0.6 * m.HalfLength, 0, m.Height - 4), m.Ground.At(0.6 * m.HalfLength, 0, m.Height - 4), 0.9 * m.HalfBreadth, 1);
    }

    /// <summary>Dry dirt along the foot of every side, and what stays on the recesses' and the pockets' lower edges and round the lid's field.</summary>
    private static IEnumerable<WearPlace> Dirtied(Layout m)
    {
        foreach (var (face, half) in m.Sides)
        {
            var name = half < m.HalfLength ? "pockets" : "shell";
            yield return ThingWear.Dirt(name, face.At(-half, 0, -Layout.WallIn), face.At(half, 0, -Layout.WallIn), 40 + 0.2 * m.Height, 0.9);
        }

        foreach (var face in m.Fronts)
        {
            var side = m.HalfLength - m.Cut - m.Rim - 8;
            yield return ThingWear.Dirt("body", face.At(-side, Layout.Clear + m.Rim + 4, -Layout.Sunk), face.At(side, Layout.Clear + m.Rim + 4, -Layout.Sunk), 24, 0.9);
        }

        foreach (var end in m.Ends)
        {
            yield return ThingWear.Dirt("pockets", end.At(-m.HoleHalf, m.HoleLow, -50), end.At(m.HoleHalf, m.HoleLow, -50), 34, 0.9);
        }

        foreach (var (x, z) in Layout.CornerSigns)
        {
            var socket = m.Ground.At(x * (m.HalfLength - 0.52 * m.Fitting), z * (m.HalfBreadth - 0.52 * m.Fitting), m.Height - 11);
            yield return ThingWear.Dirt("corners", socket, socket, 0.4 * m.Fitting, 1);
        }
    }
}
