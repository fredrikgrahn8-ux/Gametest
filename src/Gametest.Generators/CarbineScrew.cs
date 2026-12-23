using System.Numerics;
using static Gametest.Generators.CarbineShapes;

namespace Gametest.Generators;

/// <summary>
/// A closed tube under the handguard, in which the cartridges lie nose to tail in a screw; the thread is pressed into it and seen outside. A cap in front, with a wing for the fingers, winds the spring that
/// turns them back to the chamber. The tube goes into a collar on a saddle, that takes the well's place, and a lever under that lets it go forward.
/// </summary>
internal static class CarbineScrew
{
    private const double Radius = 24;
    private const double Thread = 2.2;
    private const double Turns = 3.5;

    /// <summary>The library's entry.</summary>
    public static CarbinePart Part { get; } = CarbinePart.Feed("feed-screw", "screw magazine", Build, Wears, new CarbineFeed(FeedWay.Forward)
    {
        Well = FeedWell.Feeds,
        Moves = ["screw tube", "screw thread", "screw cap"],
        Removal = m => new(At(Front(m) - 30, Middle(m) - 14, 0) * 1000, [new(78, 0, 0), new(78, -40, 0)]),
    });

    // From the chamber's middle: where the tube begins in the saddle, and where the collar ends.
    private const double Back = -22;
    private const double Collar = 34;

    /// <summary>The tube's middle, so low that it goes free of every handguard's underside and of its own thread.</summary>
    private static double Middle(CarbineLayout m)
    {
        var band = Math.Min(m.GuardUnderside(m.GuardBack), m.GuardUnderside(m.GuardBack + 18)) - CarbineLayout.BandProud - 0.6;
        return Math.Min(Math.Min(-m.Top, band), m.Measures.SupportHand.Y - 5) - Radius - Thread - 3.6;
    }

    /// <summary>As long as the measures ask, but never so far that the cap comes to the hand at the handguard.</summary>
    private static double Front(CarbineLayout m) => Math.Min(m.Places.FeedX + 130 * m.Places.Length, m.Measures.SupportHand.X - 68);

    private static IEnumerable<TargetPart> Build(CarbineLayout m)
    {
        var (x, top, y, front) = (m.Places.FeedX, -m.Top, Middle(m), Front(m));
        var (fore, side) = (new Vec(1, 0, 0), new Vec(0, 0, 1));
        // The saddle closes round the tube's rear end; and a ring stands ahead of it.
        var middle = x - 7;
        yield return new("magazine well", Join([
            Upright(2, new(top + 7, middle, 28, m.Places.UnderHalf, 5), new(top - 2, middle, 28, m.Places.UnderHalf + 1, 6), new(y + 13, middle, 28, Radius + 3, 9), new(y - 10, middle, 28, Radius + 3, 12), new(y - Radius - 3, middle, 23, Radius - 8, 9)),
            Hollow(y, 20, (x + 15, Radius + 4), (x + Collar - 1.5, Radius + 4), (x + Collar, Radius + 2.6), (x + Collar, Radius + 0.4), (x + 15, Radius + 0.4)),
        ]), Treatment.Painted);

        yield return new("screw tube", Round(Axis.X, (0, y, 0), 24, (x + Back, Radius - 3), (x + Back + 3, Radius), (front - 8, Radius), (front - 6, Radius - 1.5)), Treatment.Moulded) { Finished = FinishedAs.MagazineBase };
        const int steps = 12;
        var (from, to) = (x + Collar + 6, front - 13);
        yield return new("screw thread", Sweep.Along(
            [.. Enumerable.Range(0, (int)(Turns * steps) + 1).Select(i =>
            {
                var (sin, cos) = Math.SinCos(2 * Math.PI * i / steps);
                var out1 = (Radius + 0.4) / Math.Cos(Math.PI / steps);
                return At(from + (to - from) * i / (Turns * steps), y + out1 * cos, out1 * sin);
            })],
            [(M(-3.4), M(-2)), (M(3.4), M(-2)), (M(1.6), M(Thread)), (M(-1.6), M(Thread))], CoarseCrease, Vector3.UnitY), Treatment.Moulded) { Finished = FinishedAs.MagazineBase };

        // Ten flats to turn it by, and the wing, which folds down for nobody.
        yield return new("screw cap", Join([
            Wheel(Axis.X, (0, y, 0), Radius + 2.4, front - 14, front + 3),
            Round(Axis.X, (0, y, 0), 12, (front + 2, 13), (front + 6, 12), (front + 7.5, 10)),
            Boxed(new Vec(0, 1, 0), side, 1, new(new(front + 5, y, 0), 40, 9, 2), new(new(front + 13, y, 0), 38, 6, 2), new(new(front + 14.5, y, 0), 34, 4, 1.5)),
        ]), Treatment.TurnedSteel);

        // The lever hangs under the saddle on its pin, and its nose goes up in front into the collar.
        var under = y - Radius - 3;
        yield return new("screw latch", Join([
            Boxed(new Vec(0, 1, 0), side, 1, new(new(x - 33, under - 5, 0), 4.5, 17, 1.4), new(new(x - 4, under - 3.5, 0), 6, 15, 1.4), new(new(x + Collar - 6, under - 1.5, 0), 6, 13, 1.4)),
            Round(Axis.Z, (x - 2, under - 1.5, 0), 8, (-10, 4), (10, 4)),
            Block(new(x + Collar - 14, x + Collar - 5, under - 2.4, y - Radius - 1, 5)),
        ]), Treatment.TreatedSteel);
    }

    private static IEnumerable<WearPlace> Wears(CarbineLayout m)
    {
        var (x, y, front) = (m.Places.FeedX, Middle(m), Front(m));
        return
        [
            CarbineWear.Touch("screw cap", At(front + 10, y - 18), At(front + 10, y + 18), 17, 1),
            CarbineWear.Touch("screw latch", At(x - 31, y - Radius - 9, -4), At(x - 31, y - Radius - 9, 4), 13, 0.9),
            CarbineWear.Slide("screw collar", At(x + Collar + 1, y - 8, -Radius), At(x + Collar + 1, y - 8, Radius), 20, 0.7, Vector3.UnitX),
            // It rests on whatever the weapon is laid over.
            CarbineWear.Knock("screw thread", At(x + Collar + 8, y - Radius - 2), At(front - 14, y - Radius - 2), 17, 1),
            CarbineWear.Knock("screw cap", At(front - 2, y - Radius - 2), At(front - 2, y - Radius - 2), 20, 1),
            CarbineWear.Rub("screw tube", At(x + Collar + 6, y, -Radius - 1), At(front - 16, y, -Radius - 1), 22, 0.9),
            CarbineWear.Dirt("screw collar", At(x + Collar + 3, y - 16, -16), At(x + Collar + 3, y - 16, 16), 14, 0.8),
            CarbineWear.Dirt("screw saddle", At(x - 26, -m.Top - 4), At(x + 26, -m.Top - 4), 24, 0.6),
        ];
    }
}
