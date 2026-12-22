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
/// The crate: an industrial field case, to be gripped at both ends and stacked. A shell of pressed panels, one framed recess in each
/// long side and a pocket with a grip across it in each end; a lid that is a shallow cap, held by low, flat latches; and a cast
/// piece at each corner. It is built from the same recipe as <see cref="CrateMeasures"/> and fills exactly the recipe's box.
/// The origin is the middle of its underside; x runs along the recipe's width, y up and z along its depth.
/// </summary>
/// <remarks>
/// The corner pieces alone reach the box's sides, its top and the ground. So a crate stands on its four corners, and on
/// the four corners of one of the same size, each of which has a socket for the foot above. The ends with the pockets are
/// those of the longer way. The wall in the recipe says how stout the shell is, and from <see cref="HeavyWallMm"/> on the crate
/// has uprights on its long sides that carry what is stacked on it.
/// </remarks>
public static partial class CrateForm
{
    /// <summary>The most triangles that a crate may have.</summary>
    public const int MostTriangles = 900;

    /// <summary>From this wall on, in millimetres, a crate is a heavy one.</summary>
    public const int HeavyWallMm = 20;

    /// <summary>Builds the bodies.</summary>
    public static IReadOnlyList<ThingPart> Build(CrateRecipe recipe)
    {
        var m = new Layout(recipe);
        return
        [
            new("body", Body(m), ThingTreatment.PaintedCrate),
            new("shell", Shell(m), ThingTreatment.PaintedCrate),
            new("lid", Lid(m), ThingTreatment.PaintedCrate),
            new("pockets", Pockets(m), ThingTreatment.PaintedCrate),
            new("corners", Corners(m), ThingTreatment.CastMetal),
            new("grips", CarbineShapes.Join(m.Ends.Select(e => Grip(m, e))), ThingTreatment.PaintedForHands),
            new("latches", Latches(m), ThingTreatment.Galvanised),
            .. m.Heavy ? new[] { new ThingPart("uprights", Uprights(m), ThingTreatment.CastMetal) } : [],
        ];
    }

    /// <summary>The two handles.</summary>
    public static IReadOnlyList<CrateGrip> Grips(CrateRecipe recipe)
    {
        var m = new Layout(recipe);
        return [.. m.Ends.Select(e => new CrateGrip(
            Metres(e.At(-m.HoleHalf, m.GripUp, -Layout.GripIn)), Metres(e.At(m.HoleHalf, m.GripUp, -Layout.GripIn)), e.Out.ToVector3()))];
    }

    /// <summary>What is behind the shell: the floors of the recesses, stiffened by upright ribs. Its ends are the pockets' floors.</summary>
    private static Mesh Body(Layout m)
    {
        var l = m.HalfLength - Layout.PocketDepth;
        // A hair inside the ends' sheets, which go on from it.
        var b = m.HalfBreadth - Layout.Sunk - 0.3;
        return CarbineShapes.Join(m.Fronts.SelectMany(f => m.Ribs.Select(u =>
        {
            var rib = Rectangle(u - 19, u + 19, Layout.Clear + 4, m.Seam - 5);
            return Stack(f, (-Layout.Sunk - 1, rib), (-Layout.WallIn - 2, Inside(rib, 8)));
        })).Prepend(Plate(m.Ground, Layout.Clear + 3, m.Seam + 5, 0, Rectangle(-l, l, -b, b))));
    }

    /// <summary>The long sides' frames, each round its recess, and between them and the ends the upright corners.</summary>
    private static Mesh Shell(Layout m) => CarbineShapes.Join(m.Fronts.Select(f =>
    {
        var half = m.HalfLength - m.Cut - 7;
        var frame = Rectangle(-half, half, Layout.Clear, m.Seam - 2);
        var recess = Inside(frame, m.Rim);
        return Band(f.On(frame, -Layout.WallIn), f.On(recess, -Layout.WallIn), f.On(Inside(recess, 5), -Layout.Sunk - 1), f.On(frame, -Layout.Sunk - 1));
    }).Concat(Layout.CornerSigns.Select(c =>
    {
        var corner = m.Corner(c.X, c.Z, m.Edge + 8, Layout.WallIn + 1.5, m.Cut);
        return Stack(m.Ground, (Layout.Clear + 1, corner), (m.Seam - 3, corner));
    })));

    /// <summary>
    /// The lid: a shallow cap over the shell. Its middle is pressed up, still under the corners' tops, and goes round them, so that
    /// nothing is in their sockets.
    /// </summary>
    private static Mesh Lid(Layout m)
    {
        var (l, b) = (m.HalfLength - 4, m.HalfBreadth - 4);
        var deck = m.Height - 16;
        var field = CutRectangle(3 - l, l - 3, 3 - b, b - 3, 1.85 * m.Fitting - 14);
        return CarbineShapes.Join(
        [
            Plate(m.Ground, m.Seam + 2, deck, 0, CutRectangle(-l, l, -b, b, m.Cut)),
            Stack(m.Ground, (deck - 1, field), (m.Height - 4, Inside(field, 11))),
        ]);
    }

    /// <summary>
    /// The eight corner pieces: the crate's feet, and on the lid those that the next crate stands on, each with a socket of the
    /// foot's own shape.
    /// </summary>
    private static Mesh Corners(Layout m) => CarbineShapes.Join(Layout.CornerSigns.SelectMany(c =>
    {
        var cut = 0.3 * m.Fitting;
        var (whole, top) = (m.Corner(c.X, c.Z, m.Fitting, 0, cut), m.Corner(c.X, c.Z, m.Fitting, 3, cut));
        var socket = m.Smaller(top, c.X, c.Z, 0.62);
        return new[]
        {
            Stack(m.Ground, (0, top), (m.Fitting, whole)),
            Band(
                m.Ground.On(whole, m.Seam + 1), m.Ground.On(whole, m.Height - 3), m.Ground.On(top, m.Height), m.Ground.On(socket, m.Height),
                m.Ground.On(m.Smaller(top, c.X, c.Z, 0.46), m.Height - 14), m.Ground.On(m.Smaller(top, c.X, c.Z, 0.02), m.Height - 14.5)),
        };
    }));

    /// <summary>
    /// The ends: a sheet with a hole in it, whose edge goes in to the pocket's floor. Further in the sheet is wider, and is the floor of the
    /// long sides' recesses there. Under the pocket a field is pressed out, where there is room for one.
    /// </summary>
    private static Mesh Pockets(Layout m) => CarbineShapes.Join(m.Ends.SelectMany(e =>
    {
        var (half, wide) = (m.HalfBreadth - m.Cut - 7, m.HalfBreadth - Layout.Sunk);
        var outer = CutRectangle(-half, half, Layout.Clear, m.Seam - 2, 3);
        var behind = CutRectangle(-wide, wide, Layout.Clear + 2, m.Seam + 3, 3);
        var hole = CutRectangle(-m.HoleHalf, m.HoleHalf, m.HoleLow, m.HoleHigh, 8);
        var sheet = Band(
            e.On(behind, -Layout.Sunk - 1), e.On(outer, -Layout.WallIn), e.On(hole, -Layout.WallIn),
            e.On(Inside(hole, 3), -Layout.PocketDepth - 4), e.On(behind, -Layout.PocketDepth - 4));
        var (low, high) = (Layout.Clear + 20, m.HoleLow - 16);
        var field = Rectangle(-half + 16, half - 16, low, high);
        return high - low > 40 && !m.Heavy && !m.Long
            ? [sheet, Stack(e, (-Layout.WallIn - 1, field), (-2, Inside(field, 7)))]
            : new[] { sheet };
    }));

    /// <summary>A grip across the pocket, held at its ends by the pocket's sides.</summary>
    private static Mesh Grip(Layout m, Side end)
    {
        var length = 2 * m.HoleHalf + 6;
        return Round(end.At(-length / 2, m.GripUp, -Layout.GripIn), end.Right, 8, (0, Layout.GripRadius), (length, Layout.GripRadius));
    }

    /// <summary>On both long sides: a broad plate over the seam, no higher than the corners, with a lever that lies flat in it.</summary>
    private static Mesh Latches(Layout m) => CarbineShapes.Join(m.Fronts.SelectMany(f => m.Latches.SelectMany(u => new[]
    {
        Plate(f, -Layout.WallIn - 2, -2.4, 0, Rectangle(u - m.LatchHalf, u + m.LatchHalf, m.Seam - 44, m.Seam + 0.55 * m.LidDeep)),
        Plate(f, -3, -0.4, 2, Rectangle(u - m.LatchHalf + 9, u + m.LatchHalf - 9, m.Seam - 37, m.Seam + 5)),
    })));

    /// <summary>A heavy crate's uprights: from the shell's lower rim to its upper one, across the recess, in place of the common one's ribs.</summary>
    private static Mesh Uprights(Layout m) => CarbineShapes.Join(new[] { -1, 1 }.SelectMany(way => m.Fronts.Select(f =>
        Plate(f, -Layout.Sunk - 2, -1.5, 0, Rectangle(way * m.UprightAt - 17, way * m.UprightAt + 17, Layout.Clear + 1, m.Seam - 3)))));
}
