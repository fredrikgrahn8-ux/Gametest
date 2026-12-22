using System.Numerics;
using Gametest.Logic.Things;
using static Gametest.Generators.ThingShapes;

namespace Gametest.Generators;

/// <summary>A crate's handle, in metres: the middle of the grip's two ends, and the way out of the crate there.</summary>
/// <param name="From">The grip's one end.</param>
/// <param name="To">Its other end.</param>
/// <param name="Out">The way out of the crate, of length 1.</param>
public sealed record CrateGrip(Vector3 From, Vector3 To, Vector3 Out);

/// <summary>
/// The crate: pressed panels on a frame of edges with a cast fitting at each corner, a lid with latches, and at each end
/// a pocket with a grip across it. It is built from the same recipe as <see cref="CrateMeasures"/> and fills exactly the
/// recipe's box. The origin is the middle of its underside; x runs along the recipe's width, y up and z along its depth.
/// </summary>
/// <remarks>
/// The corner fittings alone reach the box's sides, its top and the ground. So a crate stands on its four corners, and on
/// the four corners of one of the same size: what lies between them is a little lower than the top and higher than
/// the ground. The ends with the pockets are those of the longer way. The wall in the recipe says how stout the edges
/// are, and from <see cref="StrappedWallMm"/> on the crate has straps round it.
/// </remarks>
public static partial class CrateForm
{
    /// <summary>The most triangles that a crate may have.</summary>
    public const int MostTriangles = 900;

    /// <summary>From this wall on, in millimetres, a crate is a heavy one.</summary>
    public const int StrappedWallMm = 20;

    /// <summary>Builds the bodies.</summary>
    public static IReadOnlyList<ThingPart> Build(CrateRecipe recipe)
    {
        var m = new Layout(recipe);
        return
        [
            new("body", Body(m), ThingTreatment.PaintedCrate),
            new("lid", Lid(m), ThingTreatment.PaintedCrate),
            new("frame", Frame(m), ThingTreatment.Galvanised),
            new("corners", Corners(m), ThingTreatment.CastMetal),
            new("pockets", Pockets(m), ThingTreatment.PaintedCrate),
            new("grips", Join(m.Ends.Select(e => Grip(m, e))), ThingTreatment.Rubber),
            new("latches", Latches(m), ThingTreatment.DarkSteel),
            new("hinges", Hinges(m), ThingTreatment.DarkSteel),
            .. m.Strapped ? new[] { new ThingPart("straps", Straps(m), ThingTreatment.Galvanised) } : [],
        ];
    }

    /// <summary>The two handles.</summary>
    public static IReadOnlyList<CrateGrip> Grips(CrateRecipe recipe)
    {
        var m = new Layout(recipe);
        return [.. m.Ends.Select(e => new CrateGrip(
            Metres(e.At(-m.HoleHalf, m.GripUp, -Layout.GripIn)), Metres(e.At(m.HoleHalf, m.GripUp, -Layout.GripIn)), e.Out.ToVector3()))];
    }

    /// <summary>The sheet behind the edges, and the beads pressed out of its two long sides. Its ends are the pockets' floors.</summary>
    private static Mesh Body(Layout m)
    {
        var l = m.HalfLength - Layout.PocketDepth;
        // A hair inside the ends' sheets, which go on from it.
        var b = m.HalfBreadth - Layout.Sunk - 0.3;
        var pieces = new List<Mesh> { Plate(m.Ground, Layout.Clear + 4, m.Height - m.LidDeep + 6, 0, Rectangle(-l, l, -b, b)) };
        var side = m.HalfLength - m.Edge - 9;
        foreach (var (low, high) in m.Beads(m.PanelLow + 4, m.PanelHigh - 2))
        {
            pieces.AddRange(m.Fronts.Select(f => Stack(
                f, (-Layout.Sunk - 1, Rectangle(-side, side, low, high)), (-3.5, Inside(Rectangle(-side, side, low, high), 6)))));
        }

        return Join(pieces);
    }

    /// <summary>The lid's top with two long fields pressed up, still under the corners' tops.</summary>
    private static Mesh Lid(Layout m)
    {
        var (l, b) = (m.HalfLength - 0.5 * m.Edge, m.HalfBreadth - 0.5 * m.Edge);
        var deck = m.Height - 13;
        var (end, side) = (m.HalfLength - m.Edge - 10, m.HalfBreadth - m.Edge - 8);
        return Join(new[] { -side, 7 }.Select(low => Rectangle(-end, end, low, low + side - 7))
            .Select(field => Stack(m.Ground, (deck - 1, field), (m.Height - 4, Inside(field, 9))))
            .Prepend(Plate(m.Ground, m.Height - m.LidDeep + 9, deck, 0, Rectangle(-l, l, -b, b))));
    }

    /// <summary>The upright edges, the lower ones, and the lid's.</summary>
    private static Mesh Frame(Layout m)
    {
        var pieces = new List<Mesh>();
        foreach (var (x, z) in Layout.CornerSigns)
        {
            pieces.Add(Stack(m.Ground, (m.Fitting - 4, m.Corner(x, z, m.Edge, 3)), (m.Height - m.LidDeep - 1.5, m.Corner(x, z, m.Edge, 3))));
        }

        foreach (var (face, half) in m.Sides)
        {
            // Into the fittings at both ends.
            var side = half - m.Fitting + 4;
            pieces.Add(Plate(face, -m.Edge, -2, 3, Rectangle(-side, side, Layout.Clear, m.PanelLow)));
            pieces.Add(Plate(face, -m.Edge, -2, 3, Rectangle(-side, side, m.Height - m.LidDeep + 1.5, m.Height - 6)));
        }

        return Join(pieces);
    }

    /// <summary>The eight fittings: the crate's feet, and on the lid what the next crate stands on.</summary>
    private static Mesh Corners(Layout m) => Join(Layout.CornerSigns.SelectMany(c =>
    {
        var (whole, top) = (m.Corner(c.X, c.Z, m.Fitting, 0), m.Corner(c.X, c.Z, m.Fitting, 3));
        return new[]
        {
            Stack(m.Ground, (0, top), (m.Fitting, whole)),
            Stack(m.Ground, (m.Height - m.LidDeep + 1, whole), (m.Height - 3, whole), (m.Height, top)),
        };
    }));

    /// <summary>The ends: a sheet with a hole in it, whose edge goes in to the pocket's floor.</summary>
    private static Mesh Pockets(Layout m) => Join(m.Ends.SelectMany(e =>
    {
        var half = m.HalfBreadth - Layout.Sunk;
        // Up behind the lid's edge and down behind the lower one, where its cut corners are not seen.
        var outer = CutRectangle(-half, half, m.PanelLow - 6, m.Height - m.LidDeep + 5, 3);
        var hole = CutRectangle(-m.HoleHalf, m.HoleHalf, m.HoleLow, m.HoleHigh, 8);
        Vec[] On((double U, double V)[] points, double @out) => [.. points.Select(p => e.At(p.U, p.V, @out))];
        var sheet = Band(On(outer, -Layout.Sunk), On(hole, -Layout.Sunk), On(Inside(hole, 3), -Layout.PocketDepth - 4), On(outer, -Layout.PocketDepth - 4));
        // Under the pocket one bead more, where there is room; a heavy crate has its straps instead.
        var (low, high) = (m.PanelLow + 14, m.HoleLow - 20);
        var bead = Rectangle(9 + m.Edge - m.HalfBreadth, m.HalfBreadth - m.Edge - 9, (low + high) / 2 - 15, (low + high) / 2 + 15);
        return high - low > 40 && !m.Strapped
            ? [sheet, Stack(e, (-Layout.Sunk - 1, bead), (-3.5, Inside(bead, 6)))]
            : new[] { sheet };
    }));

    /// <summary>A grip in a rubber sleeve across the pocket, held at its ends by the pocket's sides.</summary>
    private static Mesh Grip(Layout m, Side end)
    {
        var length = 2 * m.HoleHalf + 6;
        return Round(end.At(-length / 2, m.GripUp, -Layout.GripIn), end.Right, 8, (0, Layout.GripRadius), (length, Layout.GripRadius));
    }

    /// <summary>On the front: a plate with a lever on the body, and the hook on the lid that it draws down.</summary>
    private static Mesh Latches(Layout m)
    {
        var seam = m.Height - m.LidDeep;
        return Join(m.Fastened.SelectMany(u => new[]
        {
            Plate(m.Fronts[0], -Layout.Sunk - 2, -4, 0, Rectangle(u - 19, u + 19, seam - 58, seam - 1)),
            Plate(m.Fronts[0], -5, -0.5, 2, Rectangle(u - 12, u + 12, seam - 52, seam + 5)),
            Plate(m.Fronts[0], -6, -0.8, 0, Rectangle(u - 17, u + 17, seam + 4, seam + 15)),
        }));
    }

    /// <summary>At the back: a leaf on the body and the knuckle in the seam.</summary>
    private static Mesh Hinges(Layout m)
    {
        var seam = m.Height - m.LidDeep;
        return Join(m.Fastened.SelectMany(u => new[]
        {
            Plate(m.Fronts[1], -Layout.Sunk - 2, -4.2, 0, Rectangle(u - 26, u + 26, seam - 30, seam - 1)),
            Round(m.Fronts[1].At(u - 30, seam, -5), m.Fronts[1].Right, 6, (0, 5), (60, 5)),
        }));
    }

    /// <summary>A heavy crate's straps: up the front, over the lid and down the back.</summary>
    private static Mesh Straps(Layout m) => Join(new[] { -1, 1 }.SelectMany(way => m.Fronts.Select(f =>
        Plate(f, -Layout.Sunk - 2, -0.5, 0, Rectangle(way * m.StrapAt - m.StrapHalf, way * m.StrapAt + m.StrapHalf, 3, m.Height - 1.5)))
        .Append(Plate(m.Ground, m.Height - 14, m.Height - 1, 0, Rectangle(way * m.StrapAt - m.StrapHalf + 0.5, way * m.StrapAt + m.StrapHalf - 0.5, 1 - m.HalfBreadth, m.HalfBreadth - 1)))));
}
