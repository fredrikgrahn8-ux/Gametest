using static Gametest.Generators.CarbineShapes;

namespace Gametest.Generators;

/// <summary>
/// Two short magazines in one well, spread so that a hand gets round each. One feeds while the other waits: a rocker across the front of the well is pressed down on the side that is to feed.
/// Each has its own catch on the outside, and is drawn out along its own way.
/// </summary>
internal static class CarbinePair
{
    private const double Spread = 23 * Math.PI / 180;
    private const double Wide = 22.5;

    // How far apart they are where they come out of the receiver, from the middle of each to the middle.
    private const double Apart = 13;

    /// <summary>The library's entry.</summary>
    public static CarbinePart Part { get; } = CarbinePart.Feed("feed-pair", "split pair", Build, Wears, new CarbineFeed(FeedWay.Below)
    {
        Well = FeedWell.Feeds,
        Moves = ["pair magazines", "pair soles"],
        // Both here; each by itself goes along its own way, which its test asks.
        Removal = m => new(On(m, 1, Long(m) - 16).ToVector3(), [new(0, -44, 0)]),
    });

    /// <summary>How long each is from the receiver: something more than half of the weapon's own magazine.</summary>
    private static double Long(CarbineLayout m) => Math.Clamp(104 * m.Places.Length, 88, 124);

    /// <summary>The way out of the one on this side.</summary>
    internal static Vec Way(int side) => new(0, -Math.Cos(Spread), side * Math.Sin(Spread));

    private static Vec Across(int side) => new(0, side * Math.Sin(Spread), Math.Cos(Spread));

    private static Vec On(CarbineLayout m, int side, double down, double ahead = 0, double aside = 0) =>
        new Vec(m.Places.FeedX + ahead, -m.Top, side * Apart) + Way(side) * down + Across(side) * (side * aside);

    private static IEnumerable<TargetPart> Build(CarbineLayout m)
    {
        var (x, top, half, end) = (m.Places.FeedX, -m.Top, m.Places.Well.Long / 2, Long(m));
        var fore = new Vec(1, 0, 0);
        int[] both = [-1, 1];
        // The body of the well is one form, and out of it come two mouths.
        const double deep = 27;
        // Its rear wall is thin, for behind it the rifle's handle comes down.
        const double ahead = 3.7;
        x += ahead;
        yield return new("magazine well", Join([
            // It spreads from the receiver's width in a soft bow to where both are inside it.
            Upright(3, [.. new (double Down, double Half, double Radius)[] { (-7, m.Places.UnderHalf + 0.9, 5), (1.5, m.Places.UnderHalf + 0.9, 5), (5, m.Places.UnderHalf + 3, 6), (9, 26, 7.5), (13, 31.5, 9), (17, 35, 9.5), (19.5, 35.4, 9.5), (21.5, 33.4, 8.5) }.Select(
                p => new Level(top - p.Down, x, half + 5.2, p.Half, p.Radius))]),
            .. both.Select(side => Lipped(fore, Across(side), down => On(m, side, down, ahead), 12, deep, 4.4, 1.2, new(default, 2 * half + 7, 26.8, 6))),
        ]), Treatment.Painted);

        // The well is open in front, so that one sees how both ways go together under the chamber, and the noses of the cartridges on their way up; the rocker is before them.
        Vec Up(int side, double down) => On(m, side, down, ahead + half + 5.2) + new Vec(side * 0.15, 0, side * -0.62 * Math.Max(16 - down, 0));
        yield return new("pair ways", Join(both.Select(side => Boxed(fore, Across(side), 1, [.. new[] { 0.5, 8, 16, 24.5 }.Select(down => new Ring(Up(side, down), 1.2, 13, 0))]))), Treatment.BlackAnodisedMetal);
        yield return new("pair noses", Join(from side in both from down in new[] { 9.0, 20 } select Up(side, down) into at select Round(Axis.X, (at.X, at.Y, at.Z), 8, (-1, 4), (0.8, 4), (3, 1.6))), Treatment.Brass);

        Mesh Rib(int side, double at) => Boxed(
            fore, Across(side), 1, [.. new (double Down, double Less)[] { (deep + 7, 5), (deep + 12, 0), (end - 17, 0), (end - 12, 5) }.Select(p => new Ring(On(m, side, p.Down, at), 0.4 * half, Wide + 5 - p.Less - 0.4, 1.8))]);
        yield return new("pair magazines", Join(both.SelectMany(side => new[]
        {
            Boxed(fore, Across(side), 3, new(On(m, side, 8), 2 * half - 1.4, Wide, 5), new(On(m, side, end - 5), 2 * half - 1.4, Wide, 5)),
            // Two ribs down each broad side, that stand well out of it and slope in at their ends.
            Rib(side, -0.4 * half), Rib(side, 0.4 * half),
            // And between them a tooth, that the catch is under.
            Boxed(fore, Across(side), 1, new(On(m, side, deep + 1.5, 0, 13), 9, 5.4, 1), new(On(m, side, deep + 6, 0, 13.2), 9, 5.8, 1)),
        })), Treatment.MouldedInHalves) { Finished = FinishedAs.Magazine };
        yield return new("pair soles", Join(both.Select(side => Boxed(fore, Across(side), 2,
            new(On(m, side, end - 8), 2 * half + 4, Wide + 4, 6), new(On(m, side, end - 1.5), 2 * half + 4, Wide + 4, 6), new(On(m, side, end), 2 * half + 1, Wide + 1, 5)))), Treatment.Moulded) { Finished = FinishedAs.MagazineBase };

        // The rocker on its pin: down on the right.
        var front = x + half + 5;
        var (sin, cos) = Math.SinCos(-0.16);
        Vec Rocked(double aside, double up) => new(front + 5, top - 9 + up * cos + aside * sin, aside * cos - up * sin);
        yield return new("pair rocker", Join([
            Boxed(fore, new Vec(0, cos, -sin), 1, new(Rocked(-27, 0), 5, 5, 0), new(Rocked(-8, 0), 5, 6.5, 0), new(Rocked(8, 0), 5, 6.5, 0), new(Rocked(27, 0), 5, 5, 0)),
            .. both.Select(side => Boxed(fore, new Vec(0, cos, -sin), 1, new(Rocked(side * 22, 0) + fore * 1.8, 8, 11, 2), new(Rocked(side * 30.5, 0) + fore * 1.8, 8, 11, 2)))
        ]), Treatment.TreatedSteel);
        yield return new("pair pin", Round(Axis.X, (0, top - 9, 0), 10, (front - 3, 4.4), (front + 9.6, 3.6), (front + 10.6, 2.6)), Treatment.PolishedSteel);

        // A catch on the outside of each mouth: pressed in at its upper end, it lets go with its lower.
        yield return new("pair catches", Join(both.SelectMany(side => new[]
        {
            Boxed(fore, Across(side), 1, new(On(m, side, 9, 0, 17), 16, 7, 0), new(On(m, side, deep + 11, 0, 18.2), 13, 4, 0)),
            Boxed(fore, Across(side), 1, new(On(m, side, deep + 7, 0, 15.6), 12, 8.2, 0), new(On(m, side, deep + 11.4, 0, 16.2), 12, 7, 0)),
            Boxed(fore, Across(side), 1, new(On(m, side, 14, 0, 17), 7, 11, 0), new(On(m, side, 19, 0, 17), 7, 11, 0)),
        })), Treatment.TreatedSteel);
    }

    private static IEnumerable<WearPlace> Wears(CarbineLayout m)
    {
        var (half, end, front) = (m.Places.Well.Long / 2, Long(m), m.Places.FeedX + m.Places.Well.Long / 2 + 11);
        System.Numerics.Vector3 At(int side, double down, double ahead, double aside = 0) => On(m, side, down, ahead, aside).ToVector3() / 1000;
        var rocker = -m.Top - 9;
        int[] both = [1, -1];
        return
        [
            .. both.Select(side => CarbineWear.Touch("pair rocker", CarbineShapes.At(front, rocker, side * 22), CarbineShapes.At(front + 4, rocker, side * 28), 13, 1)),
            .. both.Select(side => CarbineWear.Touch("pair catch", At(side, 12, -4, 20), At(side, 12, 4, 20), 13, 0.9)),
            .. both.Select(side => CarbineWear.Touch("pair magazine", At(side, end - 20, -half), At(side, end - 20, half), 24, 0.6)),
            .. both.Select(side => CarbineWear.Slide("pair mouth", At(side, 28, -half), At(side, 28, half), 17, 0.8, Way(side).ToVector3())),
            .. both.Select(side => CarbineWear.Knock("pair sole", At(side, end, -half), At(side, end, half), 24, 1)),
            CarbineWear.Rub("pair left", At(-1, 40, -half + 8, 12), At(-1, end - 20, half - 8, 12), 24, 0.9),
            CarbineWear.Dirt("pair fork", CarbineShapes.At(m.Places.FeedX - half, -m.Top - 28), CarbineShapes.At(m.Places.FeedX + half, -m.Top - 28), 22, 0.9),
            CarbineWear.Dirt("pair rocker", CarbineShapes.At(front, rocker - 5, -20), CarbineShapes.At(front, rocker - 5, 20), 12, 0.7),
        ];
    }
}
