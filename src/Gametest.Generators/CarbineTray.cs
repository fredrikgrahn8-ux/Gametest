using static Gametest.Generators.CarbineShapes;

namespace Gametest.Generators;

/// <summary>
/// A flat magazine along the top, ahead of the sight, so that the weapon is clean underneath. The cartridges lie across in it, seen from above through its open lid. Behind, over the chamber, it is round: there each
/// turns a quarter under a bridge, and drops in. In front it is pushed in under a hook, and behind a latch holds it; let go, it is drawn off to the left.
/// </summary>
internal static class CarbineTray
{
    private const double Pitch = 11.6;
    private const double Thick = 5.3;

    // Over the receiver's top: clear of the rail's teeth, and as high as a cartridge and its two walls.
    private const double Low = 6.6;
    private const double High = 24;

    /// <summary>The library's entry.</summary>
    public static CarbinePart Part { get; } = CarbinePart.Feed("feed-tray", "top tray", Build, Wears, new CarbineFeed(FeedWay.Top)
    {
        Well = FeedWell.Covered,
        Moves = ["tray", "tray bridge", "tray cartridges", "tray bullets"],
        Removal = m => new(At(Front(m) - 40, m.Top + High + 20, 0) * 1000, [new(0, 0, -2 * Half(m) - 12)]),
    });

    private static double Long(CarbineLayout m) => m.Places.Well.Long - 7;

    /// <summary>Half as wide as the tray is, and the round end's radius: a cartridge and its wall.</summary>
    private static double Half(CarbineLayout m) => Long(m) / 2 + 4;

    /// <summary>The middle of the round end: over the chamber, or as far ahead of that as leaves the sight's foot and the latch room.</summary>
    private static double Head(CarbineLayout m) => Math.Max(m.Places.FeedX - 5, m.Receiver / 2 + 52) + Half(m);

    private static double First(CarbineLayout m) => Head(m) + 25;

    /// <summary>As many as the measures ask, but never so many that the hook comes under the thumb at the handguard.</summary>
    private static int Count(CarbineLayout m) => Math.Min(CarbineRack.Cartridges(m), (int)((m.Measures.SupportHand.X - 6 - First(m)) / Pitch));

    private static double Front(CarbineLayout m) => First(m) + Count(m) * Pitch + 1;

    private static IEnumerable<TargetPart> Build(CarbineLayout m)
    {
        var (top, half, head, front, length) = (m.Top, Half(m), Head(m), Front(m), Long(m));
        var (low, high) = (top + Low, top + High);
        System.Numerics.Vector3 Round(double turn, double radius, double y)
        {
            var (sin, cos) = Math.SinCos(turn * Math.PI);
            return At(head - radius * sin, y, radius * cos);
        }

        // Round the end in so many steps, from the right to the left behind it; and on, straight, along both sides.
        Mesh Rim(int steps, double radius, double y, double wide, double tall) => Sweep.Along(
            [At(front - 1, y, radius), .. Enumerable.Range(0, steps + 1).Select(i => Round((double)i / steps, radius, y)), At(front - 1, y, -radius)], Rectangle(wide, tall), CoarseCrease, System.Numerics.Vector3.UnitY);
        // The floor is whole under the row, and in the round end there is a slot in it, as long as a cartridge that has turned.
        const double slot = 6.8;
        Mesh Beside(int side) => Loft.Between([.. new[] { low + 0.4, low + 2.6 }.Select(y => new Frame(At(0, y), System.Numerics.Vector3.UnitZ, System.Numerics.Vector3.UnitX,
            [(M(side * slot), M(head + length / 2)), (M(side * (half - 1.5)), M(head + length / 2)), .. Enumerable.Range(0, 3).Select(i => Round(side > 0 ? i / 6.0 : 1 - i / 6.0, half - 1.5, 0)).Select(p => (p.Z, p.X)), (M(side * slot), M(head - half + 2))]))], Crease);
        Mesh Bar(double from, double to, double below, double above, double wide) => Boxed(new Vec(1, 0, 0), new Vec(0, 0, 1), 1,
            new(new((from + to) / 2, below, 0), to - from, 2 * wide, 1), new(new((from + to) / 2, above, 0), to - from, 2 * wide, 1));
        yield return new("tray", Join([
            Rim(6, half - 1.4, (low + high) / 2, 2.8, High - Low),
            // The lid is only a lip all round, bent in over the bullets' points and the rims.
            Rim(6, half - 3.7, high + 0.3, 5.6, 2.4),
            Beside(-1), Beside(1), Block(new(head + length / 2 - 0.2, front - 2.4, low + 0.7, low + 2.3, half - 2)),
            Bar(front - 4, front, low + 0.2, high + 0.8, half - 0.3),
            Bar(front - 1, front + 5, low + 7, low + 12, 9),
        ]), Treatment.Moulded) { Finished = FinishedAs.MagazineBase };

        // The bridge goes over the round end, with a hub that the turning arm hangs in; one more holds the tray's sides together.
        yield return new("tray bridge", Join([
            Bar(head - 3.5, head + 3.5, high + 0.6, high + 3.2, half - 0.5), CarbineShapes.Round(Axis.Y, (head, 0, 0), 10, (high - 4, 3), (high + 4, 6.4), (high + 5.2, 5.2)),
            Bar((head + front) / 2 + 9, (head + front) / 2 + 15, high + 0.7, high + 2.6, half - 0.3),
        ]), Treatment.TreatedSteel);

        // One in the round end is on its way round.
        var middle = low + 2.2 + Thick;
        var turned = new Vec(1, 0, -1).Unit();
        var all = Enumerable.Range(0, Count(m)).Select(i => Cartridge(new(First(m) + (i + 0.5) * Pitch - 1, middle, length / 2), new(0, 0, -1), length, Thick))
            .Prepend(Cartridge(new Vec(head, middle, 0) - turned * (length / 2), turned, length, Thick)).ToArray();
        yield return new("tray cartridges", Join(all.Select(c => c.Case)), Treatment.Brass);
        yield return new("tray bullets", Join(all.Select(c => c.Bullet)), Treatment.TreatedSteel);

        // Under the slot is a throat, down through the receiver's top to the chamber.
        yield return new("tray throat", Upright(1, new(top - 3, head, length / 2 + 4.2, 15.5, 4), new(top + 1.1, head, length / 2 + 4.2, 15.5, 4), new(low - 2.4, head, length / 2 + 1, 11.5, 4)), Treatment.Painted);
        yield return new("tray throat mouth", Block(new(head - length / 2, head + length / 2, low - 4, low - 2.1, slot)), Treatment.BlackAnodisedMetal);

        // What stays: a bed from the receiver's front end along the handguard, that ends in the hook.
        var hook = front + 5.4;
        yield return new("tray bed", Boxed(new Vec(0, 1, 0), new Vec(0, 0, 1), 1,
            new(new(m.Receiver - 5, top + 0.5, 0), 11, 30, 0), new(new(m.Receiver + 19, top + 0.5, 0), 11, 30, 0), new(new(m.Receiver + 28, top + 2, 0), 8, 20, 0), new(new(hook + 4, top + 2, 0), 8, 20, 0)), Treatment.PaintedDark);
        yield return new("tray hook", Join([
            Plate(-7.5, 7.5, 1.4, (hook + 1, low + 15), (hook + 1, top - 1), (hook + 9, top - 1), (hook + 8, low + 13), (hook + 5, low + 17)),
            Plate(-7, 7, 1.2, (hook - 4.4, low + 16.4), (hook - 4.4, low + 13.6), (hook - 3.4, low + 12.6), (hook + 6, low + 12.6), (hook + 6, low + 16.4)),
        ]), Treatment.CastSteel);

        // The latch stands on the rail behind the round end, and its tongue goes into the rim from behind. All of it is lower than the tray, as the sight reaches out over it; so its lever comes out at both sides, for the thumb.
        var rear = head - half;
        yield return new("tray latch", Join([
            Boxed(new Vec(1, 0, 0), new Vec(0, 0, 1), 1, new(new(rear - 8, top + 1, 0), 13, 23, 0), new(new(rear - 8, high - 5, 0), 11, 17, 0)),
            Block(new(rear - 11, rear + 1.6, high - 10, high - 6.5, 5.5)),
            Boxed(new Vec(1, 0, 0), new Vec(0, 0, 1), 1, new(new(rear - 8, high - 8.5, 0), 6, 40, 0), new(new(rear - 8, high - 2, 0), 6, 40, 0)),
        ]), Treatment.TreatedSteel);
    }

    private static IEnumerable<WearPlace> Wears(CarbineLayout m)
    {
        var (top, half, head, front) = (m.Top, Half(m), Head(m), Front(m));
        var high = top + High;
        return
        [
            CarbineWear.Touch("tray sides", At(front - 55, high - 6, -half), At(front - 15, high - 6, -half), 17, 0.9),
            CarbineWear.Touch("tray sides", At(front - 55, high - 6, half), At(front - 15, high - 6, half), 17, 0.7),
            CarbineWear.Touch("tray latch", At(head - half - 8, high - 3, -19), At(head - half - 8, high - 3, 19), 9, 1),
            CarbineWear.Slide("tray hook", At(front + 2, top + Low + 15, -8), At(front + 2, top + Low + 15, 8), 9, 0.9, System.Numerics.Vector3.UnitZ),
            CarbineWear.Knock("tray rim", At(head, high + 1, -half), At(front, high + 1, -half), 7, 0.45),
            CarbineWear.Knock("tray rim", At(head, high + 1, half), At(front, high + 1, half), 7, 0.4),
            CarbineWear.Knock("tray hook", At(front + 9, top + Low + 14), At(front + 9, top + Low + 14), 14, 0.9),
            CarbineWear.Dirt("tray bed", At(m.Receiver, top + 5), At(front, top + 5), 13, 0.8),
            CarbineWear.Dirt("tray floor", At(First(m), top + Low + 4), At(front - 6, top + Low + 4), 20, 0.4),
        ];
    }
}
