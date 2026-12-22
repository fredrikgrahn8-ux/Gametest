using Gametest.Logic;

namespace Gametest.Generators;

/// <summary>
/// The carbine's grammar: its seven parts, built from a recipe and placed by the frozen measures. The origin is the
/// rear face of the receiver on the bore axis; x runs forward, y up, z to the carbine's right. Nothing is welded: each part is
/// its own closed mesh, and the carbine is their list.
/// </summary>
public static class CarbineForm
{
    private const float MmToM = 0.001f;
    private const int BarrelSegments = 16;
    private const int SightSegments = 16;

    // The sight post runs this far into the receiver and into the sight, so that they overlap where they meet (and
    // so that the post keeps a height when the sight sits right on the receiver).
    private const float PostOverlapMm = 5f;

    /// <summary>Builds the parts: receiver, barrel, stock, grip, magazine, sight and sight post, in that order.</summary>
    public static IReadOnlyList<Part> Build(CarbineRecipe r) => Build(r, CarbineStyle.Chosen);

    /// <summary>Builds the parts in a shape option; the form without one is <see cref="CarbineStyle.Chosen"/>.</summary>
    /// <param name="r">The recipe.</param>
    /// <param name="style">The shape option.</param>
    /// <param name="rim">
    /// How wide a band along the edges of each extruded part is shaded as softened, in metres; 0 is none. It moves no
    /// point, and a part too thin for it goes without.
    /// </param>
    public static IReadOnlyList<Part> Build(CarbineRecipe r, CarbineStyle style, float rim = 0f)
    {
        ArgumentNullException.ThrowIfNull(r);
        ArgumentNullException.ThrowIfNull(style);
        ArgumentOutOfRangeException.ThrowIfNegative(rim);
        float rec = r.ReceiverMm;
        float h = r.ReceiverHeightMm;
        float s = r.StockMm;
        float d = r.BarrelDiameterTenthMm / 10f;
        float theta = r.GripAngleTenthDeg / 10f * MathF.PI / 180f;
        float sightHeight = r.SightHeightMm;
        var top = h / 2;
        var underside = top + sightHeight - 30;

        var receiver = Prism(ReceiverOutline(style.Receiver, rec, top), 15, rim);

        var barrel = Lathe.Turn(
            [(rec * MmToM, d / 2 * MmToM), ((rec + r.BarrelMm) * MmToM, d / 2 * MmToM)],
            BarrelSegments,
            0.4f * d / 2 * MmToM);

        var stock = Prism(StockOutline(style.Stock, s, top), 20, rim);

        // The grip hangs from y = -H/2, its top edge 30 mm wide centred on x = 0.25 R; it is 100 mm long, leaning back.
        var gripX = 0.25f * rec;
        var lean = 100 * MathF.Sin(theta);
        var drop = 100 * MathF.Cos(theta);
        var grip = Prism(
            [(gripX - 15, -top), (gripX + 15, -top), (gripX + 15 - lean, -top - drop), (gripX - 15 - lean, -top - drop)],
            14,
            rim);

        var front = 0.85f * rec;
        var shift = style.MagazineRake * r.MagazineMm;
        var magazine = Prism(
            [(front - 70, -top), (front, -top), (front + shift, -top - r.MagazineMm), (front - 70 + shift, -top - r.MagazineMm)],
            12,
            rim);

        // The sight: a cylinder along the bore, 15 mm in radius, its underside 30 mm below the sight height.
        var sight = Translate(
            Lathe.Turn([(0.35f * rec * MmToM, 15 * MmToM), (0.65f * rec * MmToM, 15 * MmToM)], SightSegments),
            (top + sightHeight - 15) * MmToM);

        var post = Prism(
            [(0.5f * rec - 10, top - PostOverlapMm), (0.5f * rec + 10, top - PostOverlapMm),
             (0.5f * rec + 10, underside + PostOverlapMm), (0.5f * rec - 10, underside + PostOverlapMm)],
            6,
            rim);

        return
        [
            new Part("receiver", receiver),
            new Part("barrel", barrel),
            new Part("stock", stock),
            new Part("grip", grip),
            new Part("magazine", magazine),
            new Part("sight", sight),
            new Part("sight post", post),
        ];
    }

    private static (float X, float Y)[] ReceiverOutline(ReceiverProfile profile, float rec, float top) => profile switch
    {
        ReceiverProfile.Chamfered =>
            [(0, -top), (rec, -top), (rec, top - 12), (rec - 12, top), (12, top), (0, top - 12)],
        ReceiverProfile.Bevelled =>
            [(6, -top), (rec - 6, -top), (rec, -top + 6), (rec, top - 6), (rec - 6, top), (6, top), (0, top - 6), (0, -top + 6)],
        _ => [(0, -top), (rec, -top), (rec, top), (0, top)],
    };

    private static (float X, float Y)[] StockOutline(StockShape shape, float s, float top) => shape switch
    {
        StockShape.Straight => [(-s, -top), (-s, top), (0, top), (0, -top)],
        StockShape.Tapered => [(-s, -top - 50), (-s, top + 10), (0, top), (0, -top)],
        _ => [(-s, -top - 50), (-s, top), (0, top), (0, -top)],
    };

    /// <summary>One mesh of all the parts, their indices offset to follow each other.</summary>
    public static Mesh Combined(IReadOnlyList<Part> parts)
    {
        ArgumentNullException.ThrowIfNull(parts);
        var positions = new List<float>();
        var normals = new List<float>();
        var indices = new List<int>();
        foreach (var part in parts)
        {
            var offset = positions.Count / 3;
            positions.AddRange(part.Mesh.Positions);
            normals.AddRange(part.Mesh.Normals);
            indices.AddRange(part.Mesh.Indices.Select(i => i + offset));
        }

        return new Mesh([.. positions], [.. normals], [.. indices]);
    }

    /// <summary>
    /// A prism from an outline in millimetres and a half-width in millimetres, as a mesh in metres; with a rim (in
    /// metres) where there is one and the part has room for it.
    /// </summary>
    private static Mesh Prism(IReadOnlyList<(float X, float Y)> outlineMm, float halfWidthMm, float rim)
    {
        var outline = outlineMm.Select(p => (p.X * MmToM, p.Y * MmToM)).ToArray();
        var halfWidth = halfWidthMm * MmToM;
        return rim > 0 && Extrude.RimFits(outline, halfWidth, rim)
            ? Extrude.RimmedPrism(outline, halfWidth, rim)
            : Extrude.Prism(outline, halfWidth);
    }

    private static Mesh Translate(Mesh mesh, float dy)
    {
        var moved = (float[])mesh.Positions.Clone();
        for (var i = 0; i < moved.Length; i += 3)
        {
            moved[i + 1] += dy;
        }

        return mesh with { Positions = moved };
    }
}
