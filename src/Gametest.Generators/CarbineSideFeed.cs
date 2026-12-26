using static Gametest.Generators.CarbineShapes;

namespace Gametest.Generators;

/// <summary>
/// A magazine that goes in from the left, tipped up so that the arm that holds the handguard goes free under it. A collar, screwed to the receiver's side, carries it;
/// behind the collar a lever holds it, which the left thumb presses while the hand draws it out by its flange. The empty case leaves on the right, as it always did, and under the weapon there is nothing.
/// </summary>
internal static class CarbineSideFeed
{
    private const double Tipped = 24 * Math.PI / 180;

    // From the receiver's side, along the way out: where the collar ends.
    private const double Collar = 28;
    private const double Wide = 22.5;

    // It begins a little out from the side, for its upper edge is nearer than its middle.
    private const double Inner = 8;

    // The cartridges are thicker behind than in front, and so the row bends forward: so much at its end.
    private const double Bends = 7;

    /// <summary>The library's entry.</summary>
    public static CarbinePart Part { get; } = CarbinePart.Feed("feed-side", "side magazine", Build, Wears, new CarbineFeed(FeedWay.Left)
    {
        Well = FeedWell.Covered,
        Moves = ["side magazine", "side magazine slits", "side cartridges", "side magazine flange"],
        Removal = m => new(Out(m, End(m) - 20, Bends).ToVector3(), [new(0, 44 * Math.Sin(Tipped), -44 * Math.Cos(Tipped))]),
    });

    /// <summary>Where the magazine ends, from the receiver's side: the shorter, the more room for the arm.</summary>
    private static double End(CarbineLayout m) => 60 + 61 * m.Places.Length;

    private static Vec High { get; } = new(0, Math.Cos(Tipped), Math.Sin(Tipped));

    /// <summary>A point so far out along the magazine's way, so far forward and so far over its middle, in millimetres.</summary>
    private static Vec Out(CarbineLayout m, double far, double ahead = 0, double over = 0) =>
        new Vec(m.Places.FeedX + ahead, far * Math.Sin(Tipped), -m.Places.SideHalf - far * Math.Cos(Tipped)) + High * over;

    private static double Forward(CarbineLayout m, double far) => Bends * Math.Pow(Math.Max(far - Collar, 0) / (End(m) - Collar), 2);

    private static IEnumerable<TargetPart> Build(CarbineLayout m)
    {
        var (fore, x, side, half) = (new Vec(1, 0, 0), m.Places.FeedX, m.Places.SideHalf, m.Places.Well.Long / 2);
        var (up, end) = (new Vec(0, 1, 0), End(m));

        // The foot stands upright on the side, whatever that is like, and out of it comes the collar.
        // All of it is in the side and outside that: within, the bolt goes past.
        Ring Foot(double z, double less) => new(new(x, 0, -z), 2 * (half + 10.2 - less), 41.5 - 2 * less, 6);
        yield return new("side well", Join([
            Boxed(fore, up, 2, Foot(side - 5, 0), Foot(side + 7.5, 0), Foot(side + 9, 1.5)),
            Lipped(fore, High, far => Out(m, far), 1, Collar, 7.8, 1.3, new(default, 2 * half + 11, 32.4, 7)),
        ]), Treatment.Painted);
        yield return new("side well screws", Join(
            [.. from way in new[] { -1, 1 } from high in new[] { -1, 1 } select Bolt((x + way * (half + 6), high * 15), 3.3, -side - 11.5, -side - 4)]), Treatment.PlatedSteel);

        // Two rows in a bent box, with a rib along each broad side where they lie against each other.
        const int steps = 5;
        Ring Along(int i, double from, double to, double length, double wide, double radius) =>
            (from + (to - from) * i / steps) is var far ? new(Out(m, far, Forward(m, far)), length, wide, radius) : default;
        (Vec, Vec) Ways(double from, double to, int i)
        {
            var far = from + (to - from) * i / steps;
            var lean = 2 * Bends * Math.Max(far - Collar, 0) / ((end - Collar) * (end - Collar));
            return ((fore - (Out(m, 1) - Out(m, 0)) * lean).Unit(), High);
        }

        Mesh Bent(double from, double to, double length, double wide, double radius, int corners) =>
            Boxed(i => Ways(from, to, i), corners, [.. Enumerable.Range(0, steps + 1).Select(i => Along(i, from, to, length, wide, radius))]);
        yield return new("side magazine", Join([
            Bent(Inner, end - 4, 2 * half, Wide, 5, 3),
            // A rib along the rear of each broad side.
            Loft.Between([.. Enumerable.Range(0, steps + 1).Select(i => Collar + 9 + (end - 22 - Collar) * i / steps).Select(far => new Frame(
                Out(m, far, Forward(m, far) - 0.52 * half).ToVector3() / 1000, High.ToVector3(), fore.ToVector3(), Rectangle(Wide + 2.8, 0.34 * half)))], CoarseCrease),
        ]), Treatment.MouldedInHalves) { Finished = FinishedAs.Magazine };
        // Ahead of the rib are slits, above and below: one sees what is left from over the weapon and from under it.
        const double pitch = 11.4;
        const int count = 4;
        var sides = new[] { -1, 1 }.Select(up => Slits((far, ahead, aside) => Out(m, far, Forward(m, far) + 0.22 * half + ahead, up * aside), end - 14 - count * pitch, pitch, count, 14, Wide / 2)).ToArray();
        yield return new("side magazine slits", Join(sides.SelectMany(s => s.Rim)), Treatment.PhosphatedSteel);
        yield return new("side cartridges", Join(sides.SelectMany(s => s.Cases)), Treatment.Brass);
        var (outer, _) = Ways(Inner, end, steps);
        yield return new("side magazine flange", Boxed(outer, High, 2,
            new(Out(m, end - 9, Forward(m, end - 9)), 2 * half + 2, Wide + 2, 6), new(Out(m, end - 7.5, Forward(m, end - 7.5)), 2 * half + 9, Wide + 9, 8),
            new(Out(m, end - 1.5, Forward(m, end)), 2 * half + 9, Wide + 9, 8), new(Out(m, end, Forward(m, end)), 2 * half + 6, Wide + 6, 6.5)),
            Treatment.Moulded) { Finished = FinishedAs.MagazineBase };

        // The lever: a block with a pin, and a broad pad for the thumb that stands off from the magazine.
        var behind = -half - 6.5;
        yield return new("side latch", Join([
            Boxed(fore, High, 1, new(Out(m, 0, behind - 6, 2), 11, 11, 0), new(Out(m, Collar - 4, behind - 6, 2), 11, 11, 0)),
            Boxed(fore, High, 1, new(Out(m, Collar - 14, behind - 9, 2), 5, 9, 1.2), new(Out(m, Collar + 6, behind - 11, 2), 4.5, 18, 1.5), new(Out(m, Collar + 24, behind - 14, 2), 4, 18, 1.5)),
            // Its nose goes through the collar's rear wall into a notch in the magazine, and it turns on a pin that is seen at both ends.
            Boxed(fore, High, 1, new(Out(m, Collar - 3, behind + 1.5, 2), 18, 8, 1.2), new(Out(m, Collar + 5, behind + 1, 2), 20, 8, 1.2)),
            Loft.Between([.. new[] { -8.4, 8.4 }.Select(over => new Frame(Out(m, Collar + 1, behind - 6.4, 2 + over).ToVector3() / 1000, fore.ToVector3(), (Out(m, 1) - Out(m, 0)).ToVector3(), Profiles.Ellipse(M(5.6), M(5.6), 8)))], CoarseCrease),
        ]), Treatment.TreatedSteel);
    }

    private static IEnumerable<WearPlace> Wears(CarbineLayout m)
    {
        var (half, end) = (m.Places.Well.Long / 2, End(m));
        System.Numerics.Vector3 At(double far, double ahead, double over) => Out(m, far, ahead, over).ToVector3() / 1000;
        var way = (Out(m, 1) - Out(m, 0)).ToVector3();
        return
        [
            CarbineWear.Touch("side magazine", At(end - 26, Bends - half, 0), At(end - 26, Bends + half, 0), 26, 0.8),
            CarbineWear.Touch("side latch", At(Collar + 14, -half - 19, -4), At(Collar + 14, -half - 19, 8), 15, 1),
            CarbineWear.Slide("side collar", At(Collar + 1, -half, 11), At(Collar + 1, half, 11), 14, 0.8, way),
            CarbineWear.Slide("side collar", At(Collar + 1, -half, -11), At(Collar + 1, half, -11), 14, 0.8, way),
            // It stands furthest out of all, and meets every door.
            CarbineWear.Knock("side magazine end", At(end, Bends - half, 0), At(end, Bends + half, 0), 26, 1),
            CarbineWear.Knock("side well", At(Collar - 4, -half - 6, 14), At(Collar - 4, half + 6, 14), 16, 0.7),
            CarbineWear.Rub("side well", At(Collar - 6, -half, -18), At(Collar - 6, half, -18), 20, 0.7),
            CarbineWear.Dirt("side well screws", At(4, -half - 7, -14), At(4, half + 7, -14), 13, 0.8),
            CarbineWear.Dirt("side well screws", At(-4, -half - 7, 14), At(-4, half + 7, 14), 13, 0.7),
        ];
    }
}
