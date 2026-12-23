using System.Numerics;
using static Gametest.Generators.CarbineShapes;

namespace Gametest.Generators;

/// <summary>
/// A socket for the pack of one cell, <see cref="CellPack"/>, in the well's place. Two cheeks hold the pack's upper end; between them it is open, and there two springs on each side press on its contacts. A thick cable goes from the socket
/// up into the receiver. The weapon shoots no cartridges, and so it has neither port nor charging handle: the receiver is smooth there.
/// </summary>
internal static class CarbineCell
{
    /// <summary>The library's entry.</summary>
    public static CarbinePart Part { get; } = CarbinePart.Feed("feed-cell", "cell socket", Build, Wears, new CarbineFeed(FeedWay.Socket)
    {
        Well = FeedWell.Feeds,
        HasPort = false,
        Cases = CaseWay.None,
        KeepsItsLength = true,
        Moves = CellPack.Bodies,
        Removal = m => new(new((float)m.Places.FeedX, (float)(Top(m) - CellPack.High - 8), 0), [new(0, -Grips - 10, 0)]),
    });

    // Between the receiver's underside and the pack; and how far down on the pack the cheeks go.
    private const double Roof = 12;
    private const double Grips = 34;

    private static double Top(CarbineLayout m) => -m.Top - Roof;

    private static IEnumerable<TargetPart> Build(CarbineLayout m)
    {
        var (x, under, top) = (m.Places.FeedX, -m.Top, Top(m));
        const double half = CellPack.Long / 2;
        const double wide = CellPack.Wide / 2;
        // The roof has the pack's own width and spreads up to the receiver; the cheeks go down from it in front and behind.
        yield return new("magazine well", Join([
            Upright(2, new(under + 7, x, half + 1.5, m.Places.UnderHalf + 0.9, 4), new(under - 2, x, half + 1.5, m.Places.UnderHalf + 0.9, 4), new(top + 3, x, half + 4.7, wide + 3.3, 5.4), new(top - 1.4, x, half + 4.7, wide + 3.3, 5.4)),
            Cheek(-1), Cheek(1),
        ]), Treatment.Painted);
        // Each cheek is a post on both sides of the pack and a wall behind them, so that the pack goes down between them.
        Mesh Cheek(int way) => Join([
            Block(new(Math.Min(x + way * (half + 0.6), x + way * (half + 4.4)), Math.Max(x + way * (half + 0.6), x + way * (half + 4.4)), top - (way > 0 ? 14 : Grips), top + 1.6, wide + 2.2)),
            .. new[] { -1, 1 }.Select(side => Block(new(
                Math.Min(x + way * (half - 7), x + way * (half + 4)), Math.Max(x + way * (half - 7), x + way * (half + 4)), top - Grips + 0.6, top + 0.7,
                side < 0 ? -wide - 2.7 : wide + 0.5, side < 0 ? -wide - 0.5 : wide + 2.7))),
        ]);

        foreach (var body in CellPack.Build(new(x, top, 0)))
        {
            yield return body;
        }

        // A spring is a strip of metal, bent out over the contact and in to it.
        yield return new("socket contacts", Join(
            from side in new[] { -1, 1 }
            from way in new[] { -1, 1 }
            let across = x + way * CellPack.ContactAside
            select Sweep.Along(
                [At(across, top + 1, side * (wide + 0.4)), At(across, top - 3, side * (wide + 2.6)), At(across, top - 9, side * (wide + 3.6)), At(across, top - CellPack.Contact - 2, side * (wide + 1.4)), At(across, top - CellPack.Contact - 6, side * (wide + 3))],
                Rectangle(10, 1.6), CoarseCrease, Vector3.UnitZ)), Treatment.Brass);

        // The latch lies down the front cheek on its pin: its nose is under the pack's ledge, and its lower end is pressed in.
        var front = x + half;
        yield return new("socket latch", Join([
            Boxed(new Vec(1, 0, 0), new Vec(0, 0, 1), 1,
                new(new(front + 7.5, top - 4, 0), 4, 15, 1.2), new(new(front + 8, top - 16, 0), 4.6, 15, 1.2), new(new(front + 7, top - CellPack.Ledge - 1, 0), 4, 15, 1.2), new(new(front + 10.5, top - Grips - 3, 0), 3.6, 17, 1.2)),
            Block(new(front - 0.4, front + 7, top - CellPack.Ledge - 1.6, top - CellPack.Ledge + 1.7, 6.4)),
            Round(Axis.Z, (front + 6, top - 9, 0), 8, (-12, 3), (12, 3)),
        ]), Treatment.TreatedSteel);

        // The cable is thick, for it carries all that the weapon gives.
        yield return new("socket cable", Join([
            Sweep.Along(
                [At(front - 2, top + 6, -9), At(front + 5, top + 6, -9), At(front + 9.5, top + 8.5, -9), At(front + 11.5, top + 13, -9), At(front + 12, under + 6, -9)], Profiles.Ellipse(M(9), M(9), 10), CoarseCrease, Vector3.UnitZ),
            Round(Axis.X, (front, top + 6, -9), 10, (1, 6.4), (5, 6.4), (6.2, 5)),
        ]), Treatment.Rubber);
    }

    private static IEnumerable<WearPlace> Wears(CarbineLayout m)
    {
        var (x, top) = (m.Places.FeedX, Top(m));
        const double half = CellPack.Long / 2;
        const double wide = CellPack.Wide / 2;
        var foot = top - CellPack.High;
        return
        [
            CarbineWear.Touch("cell bow", At(x - 10, foot - CellPack.Bow + 2), At(x + 10, foot - CellPack.Bow + 2), 11, 1),
            CarbineWear.Touch("socket latch", At(x + half + 10, top - Grips, -5), At(x + half + 10, top - Grips, 5), 12, 1),
            .. CarbineWear.BothSides(CarbineWear.Slide("cell sleeve", At(x - half, top - Grips - 3, wide), At(x + half, top - Grips - 3, wide), 13, 0.7, Vector3.UnitY)),
            CarbineWear.Knock("cell caps", At(x - half, foot + 2), At(x + half, foot + 2), 26, 1),
            CarbineWear.Knock("socket cheeks", At(x - half - 3, top - Grips, -wide), At(x - half - 3, top - Grips, wide), 12, 0.8),
            .. CarbineWear.BothSides(CarbineWear.Dirt("socket contacts", At(x - 18, top - 1, wide + 1), At(x + 18, top - 1, wide + 1), 12, 0.6)),
            CarbineWear.Dirt("socket roof", At(x - half, -m.Top - 3), At(x + half, -m.Top - 3), 24, 0.6),
        ];
    }
}
