using static Gametest.Generators.CarbineShapes;

namespace Gametest.Generators;

/// <summary>
/// The pack of one cell: the same thing in a weapon's socket, in a lamp and in a backpack, and so its form is here, in one place. It stands on its foot with its contacts up. Two caps hold a sleeve of ribbed metal
/// between them, that sheds the heat; a ledge on its front edge is what a latch takes hold of, and under it is a bow to draw it out by.
/// </summary>
internal static class CellPack
{
    /// <summary>How long it is fore and aft, how wide and how high, in millimetres, without its bow.</summary>
    public const double Long = 62;

    /// <inheritdoc cref="Long"/>
    public const double Wide = 34;

    /// <inheritdoc cref="Long"/>
    public const double High = 88;

    /// <summary>How far the bow goes under its foot.</summary>
    public const double Bow = 15;

    /// <summary>How far down from its upper end the ledge is that a latch takes hold of, on its front.</summary>
    public const double Ledge = 24;

    /// <summary>Where its contacts are, down from its upper end: on each broad side two plates, so far fore and aft of its middle.</summary>
    public const double Contact = 13;

    /// <inheritdoc cref="Contact"/>
    public const double ContactAside = 15;

    /// <summary>The names of its bodies, which are all taken out with it.</summary>
    public static IReadOnlyList<string> Bodies { get; } = ["cell caps", "cell sleeve", "cell edges", "cell contacts", "cell bow"];

    /// <summary>The pack with the middle of its upper end here, upright and with its front forward.</summary>
    public static IEnumerable<TargetPart> Build(Vec top)
    {
        Level At(double down, double less, double radius) => new(top.Y - down, top.X, Long / 2 - less, Wide / 2 - less, radius);
        yield return new("cell caps", Join([
            Upright(3, At(0, 2.5, 5), At(2.5, 0, 7), At(Ledge - 3, 0, 7), At(Ledge, 1.6, 6)), Upright(3, At(High - 15, 1.6, 6), At(High - 12.5, 0, 7), At(High - 2, 0, 7), At(High, 2, 5)),
            // The ledge, and its like at the foot, where a hand feels which way it is turned.
            Block(new(top.X + Long / 2 - 3, top.X + Long / 2 + 3, top.Y - Ledge + 2, top.Y - Ledge + 7, 9)), Block(new(top.X + Long / 2 - 3, top.X + Long / 2 + 2, top.Y - High + 4, top.Y - High + 10, 9)),
        ]), Treatment.Moulded);
        // A bright edge round each cap, for the hands and the eye to find it by.
        yield return new("cell edges", Join([
            Upright(2, At(Ledge - 1.4, 0.6, 6), At(Ledge + 2.2, 0.6, 6)), Upright(2, At(High - 17.2, 0.6, 6), At(High - 13.6, 0.6, 6)),
        ]), Treatment.PlatedSteel);

        // Each rib stands along the way that the air rises.
        const int ribs = 6;
        const double pitch = 8.4;
        yield return new("cell sleeve", Join([
            Upright(2, At(Ledge - 2, 3.4, 5), At(High - 13, 3.4, 5)),
            .. Enumerable.Range(0, ribs).Select(i => top.X + (i - (ribs - 1) / 2.0) * pitch).Select(x => Upright(1, new(top.Y - Ledge + 1, x, 2, Wide / 2 - 0.9, 0), new(top.Y - High + 14, x, 2, Wide / 2 - 0.9, 0))),
        ]), Treatment.AnodisedMetal);
        yield return new("cell contacts", Join(
            from side in new[] { -1, 1 }
            from way in new[] { -1, 1 }
            select Block(new(top.X + way * ContactAside - 7, top.X + way * ContactAside + 7, top.Y - Contact - 7, top.Y - Contact + 7, side < 0 ? -Wide / 2 - 0.7 : Wide / 2 - 3, side < 0 ? 3 - Wide / 2 : Wide / 2 + 0.7))),
            Treatment.Brass);
        yield return new("cell bow", Sweep.Along(
            [.. new (double Ahead, double Down)[] { (-20, -4), (-20, 5), (-18.4, 9), (-15, 11.9), (-10, Bow - 2.2), (10, Bow - 2.2), (15, 11.9), (18.4, 9), (20, 5), (20, -4) }.Select(p => CarbineShapes.At(top.X + p.Ahead, top.Y - High - p.Down))],
            Profiles.Ellipse(M(4.4), M(4.4), 8), CoarseCrease, System.Numerics.Vector3.UnitZ), Treatment.PlatedSteel);
    }
}
