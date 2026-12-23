using System.Numerics;
using static Gametest.Generators.CarbineShapes;

namespace Gametest.Generators;

/// <summary>
/// Three strips of cartridges wait over each other in an open box on the right. A pusher shoves the topmost across under the receiver, one cartridge at a time, and it comes out on the left with its empty cases
/// still in it: no case is thrown, and one sees both what is left and what is spent. The box hangs in two arms that are bolted to the receiver's side; a lever between them lets it go, and it is drawn off to the right with what
/// is in it.
/// </summary>
internal static class CarbineStrips
{
    private const int Row = 5;
    private const double Pitch = 11.6;
    private const double Thick = 5;

    // From the receiver's underside down to the strip that goes across, and from one strip to the next.
    private const double Down = 13;
    private const double Step = 14.5;

    // To the right: where the box begins and ends.
    private const double Inner = 25;
    private const double Outer = Inner + Row * Pitch + 6;

    /// <summary>The library's entry.</summary>
    public static CarbinePart Part { get; } = CarbinePart.Feed("feed-strips", "strip feed", Build, Wears, new CarbineFeed(FeedWay.Through)
    {
        Well = FeedWell.Feeds,
        Cases = CaseWay.None,
        KeepsItsLength = true,
        Moves = ["strip box", "strip pusher", "waiting strips", "waiting cartridges", "waiting bullets"],
        Removal = m => new(At(m.Places.FeedX, -m.Top - Down - 24, Outer + 6) * 1000, [new(0, 0, 40)]),
    });

    private static IEnumerable<TargetPart> Build(CarbineLayout m)
    {
        var (x, top, half, level) = (m.Places.FeedX, -m.Top, m.Places.Well.Long / 2, -m.Top - Down);
        var length = m.Places.Well.Long - 8;
        var (fore, side) = (new Vec(1, 0, 0), new Vec(0, 0, 1));
        Mesh Bar(double back, double front, double low, double high, double left, double right, double radius = 1.2) => Boxed(
            fore, side, 1, new(new((back + front) / 2, low, (left + right) / 2), front - back, right - left, radius), new(new((back + front) / 2, high, (left + right) / 2), front - back, right - left, radius));

        // The way through: a roof against the receiver, a floor, and a wall behind and in front.
        var wide = m.Places.UnderHalf + 2.5;
        yield return new("magazine well", Join([
            Bar(x - half - 4, x + half + 4, top - 5, top + 7, -m.Places.UnderHalf - 0.9, m.Places.UnderHalf + 0.9, 3), Block(new(x - half - 4, x + half + 4, level - 10.4, level - 6.5, -wide, wide)),
            Block(new(x - half - 3, x - half - 0.6, level - 9, top - 2, 1.8 - wide, wide - 1.8)), Block(new(x + half + 0.6, x + half + 3, level - 9, top - 2, 1.8 - wide, wide - 1.8)),
        ]), Treatment.Painted);

        // A strip is a flat tray, bent up behind the rims, that begins so far to the right.
        IEnumerable<Mesh> Strip(double from, double y) =>
            [Block(new(x - half + 1.4, x + half - 6, y - Thick - 1.8, y - Thick + 1.3, from, from + Row * Pitch + 2)), Block(new(x - half + 1, x - half + 3.2, y - Thick - 1.3, y - 1.4, from + 0.3, from + Row * Pitch + 1.7))];
        (Mesh Case, Mesh Bullet)[] Rounds(double from, double y) =>
            [.. Enumerable.Range(0, Row).Select(i => Cartridge(new(x - half + 3.6, y, from + 1 + (i + 0.5) * Pitch), fore, length, Thick, plain: true))];
        double[] waiting = [level - Step, level - 2 * Step, level - 3 * Step];
        // The one that is spent has half come out, and the next follows close behind it.
        var (going, gone) = (-6.0, -9 - Row * Pitch);
        var (more, now) = (waiting.SelectMany(y => Rounds(Inner + 2, y)).ToArray(), Rounds(going, level));
        yield return new("strip across", Join(Strip(going, level)), Treatment.PlatedSteel);
        yield return new("spent strip", Join(Strip(gone, level - 0.4)), Treatment.PlatedSteel);
        yield return new("strip cartridges", Join([.. now.Select(c => c.Case), .. Rounds(gone, level - 0.4).Select(c => c.Case)]), Treatment.Brass);
        yield return new("strip bullets", Join(now.Select(c => c.Bullet)), Treatment.TreatedSteel);
        // An empty one gapes: its mouth, where the plain cartridge's case ends, is dark.
        const double mouth = 0.6 * Thick;
        yield return new("empty mouths", Join(Enumerable.Range(0, Row).Select(i => gone + 1 + (i + 0.5) * Pitch).Select(z =>
            Block(new(x - half + 3 + 0.7 * length, x - half + 3.9 + 0.7 * length, level - 0.4 - mouth, level - 0.4 + mouth, z - mouth, z + mouth)))), Treatment.Rubber);
        yield return new("waiting strips", Join(waiting.Select(y => Strip(Inner + 2, y).First())), Treatment.PlatedSteel);
        yield return new("waiting cartridges", Join(more.Select(c => c.Case)), Treatment.Brass);
        yield return new("waiting bullets", Join(more.Select(c => c.Bullet)), Treatment.TreatedSteel);

        // The box is open on all its sides, so that the rows are seen: a floor and a roof, four posts, and outside a bar that the pusher goes through.
        var (floor, roof) = (waiting[^1] - 10, level + 6.6);
        double[] arms = [x - half + 9, x + half - 9];
        var foot = m.Places.UnderHalf;
        yield return new("strip arms", Join([
            Block(new(x - half + 1, x + half - 1, top + 0.9, Math.Min(top + 12.6, -16.5), foot - 2.2, foot + 4)), .. arms.Select(arm => Block(new(arm - 3.4, arm + 3.4, top - 2.7, top + 2.2, foot - 3, Inner + 29))),
            .. arms.Select(arm => Round(Axis.Z, (arm, top + 8.4, 0), 6, (foot, 3.2), (foot + 5.6, 3.2))),
        ]), Treatment.CastSteel);
        yield return new("strip box", Join([
            Block(new(x - half - 0.2, x + half + 0.2, floor, floor + 3, Inner - 1, Outer)), Block(new(x - half - 0.2, x + half + 0.2, roof, roof + 3, Inner - 1, Outer)),
            .. from at in new[] { x - half + 2.6, x + half - 2.6 } from right in new[] { Inner + 0.6, Outer - 2 } select Block(new(at - 2.2, at + 2.2, floor + 1, roof + 1, right - 1.3, right + 1.3)),
            Block(new(x - half + 0.8, x + half - 0.8, level - 5.4, roof + 2, Outer - 3, Outer - 1)), Block(new(x - half + 0.8, x + half - 0.8, floor + 2, floor + 8, Outer - 3, Outer - 1)),
            // On its roof are two hooks, that the arms go into.
            .. from arm in arms let out1 = Math.Sign(arm - x) from piece in new CarbineBox[]
            {
                new(arm + Math.Min(4 * out1, 7 * out1), arm + Math.Max(4 * out1, 7 * out1), roof + 2.4, top + 4, Inner + 2, Inner + 26), new(arm - 5, arm + 5, top + 2.9, top + 4.9, Inner + 2.4, Inner + 25.6),
            } select Block(piece),
        ]), Treatment.RawSteel);

        // The pusher goes through the box's outer wall at the height of the strip that is next.
        yield return new("strip pusher", Join([
            Round(Axis.Z, (x, level, 0), 8, (Outer - 31, 4), (Outer + 20, 4)), Block(new(x - 17, x + 17, level - 4.4, level + 4.4, Outer - 33, Outer - 29)),
            Round(Axis.X, (0, level, Outer + 21), 8, (x - 24, 5.4), (x - 22.6, 7), (x + 22.6, 7), (x + 24, 5.4)),
        ]), Treatment.TreatedSteel);
        yield return new("strip lever", Join([
            Block(new(x - 8, x + 8, roof + 2.2, roof + 6, wide - 5, Inner + 9)), Bar(x - 11, x + 11, roof + 3, roof + 10, Inner + 7, Inner + 11),
        ]), Treatment.TreatedSteel);
    }

    private static IEnumerable<WearPlace> Wears(CarbineLayout m)
    {
        var (x, half, level) = (m.Places.FeedX, m.Places.Well.Long / 2, -m.Top - Down);
        var floor = level - 3 * Step - 9;
        return
        [
            CarbineWear.Touch("strip pusher", At(x - 22, level, Outer + 21), At(x + 22, level, Outer + 21), 13, 1),
            CarbineWear.Touch("strip lever", At(x - 8, level + 14, Inner + 9), At(x + 8, level + 14, Inner + 9), 12, 0.9),
            CarbineWear.Slide("strip pusher", At(x, level, Outer + 3), At(x, level, Outer + 14), 8, 1, Vector3.UnitZ),
            CarbineWear.Slide("strip way", At(x - half, level - 8, 0), At(x + half, level - 8, 0), 24, 0.7, Vector3.UnitZ),
            CarbineWear.Knock("strip box", At(x - half, floor, Outer - 2), At(x + half, floor, Outer - 2), 9, 0.7),
            CarbineWear.Knock("strip box", At(x - half, level + 8, Outer - 2), At(x + half, level + 8, Outer - 2), 8, 0.6),
            CarbineWear.Slide("strip arms", At(x - half + 9, -m.Top, Inner), At(x + half - 9, -m.Top, Inner), 12, 0.7, Vector3.UnitZ),
            CarbineWear.Knock("spent strip", At(x, level - 5, -8 - Row * Pitch), At(x, level - 5, -8 - Row * Pitch), 24, 0.7),
            // What is spent has been shot.
            CarbineWear.Gas("spent cases", At(x, level, -4 - Row * Pitch), At(x, level, -m.Places.UnderHalf - 8), 26, 0.6),
            CarbineWear.Dirt("strip box", At(x - half + 4, floor + 5, Inner + 6), At(x - half + 4, floor + 5, Outer - 6), 13, 0.8),
            CarbineWear.Dirt("strip way", At(x - half, -m.Top - 4), At(x + half, -m.Top - 4), 22, 0.6),
        ];
    }
}
