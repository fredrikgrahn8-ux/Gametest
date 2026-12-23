using static Gametest.Generators.CarbineShapes;

namespace Gametest.Generators;

/// <summary>
/// A magazine that is only what holds the cartridges: a channel of pressed plate round their rims, a slim rail on each side of their necks, and a follower on a spring that lifts them. What is left is seen at a glance, and sand
/// falls out of it. A loop of flat iron under the floor draws it down.
/// </summary>
internal static class CarbineRack
{
    // Each is so far under the one before, in two rows that lie into each other.
    private const double Pitch = 11.7;
    private const double Aside = 2.6;
    private const double Thick = 5.3;

    /// <summary>The library's entry.</summary>
    public static CarbinePart Part { get; } = CarbinePart.Feed("feed-rack", "open rack", Build, Wears, new CarbineFeed(FeedWay.Below)
    {
        Moves = ["rack", "rack rails", "rack cartridges", "rack bullets", "rack follower", "rack loop"],
        Removal = m => new(Middle(m, End(m) - 6).ToVector3(), [new(0, -m.Places.Well.Deep - 20, 0)]),
    });

    /// <summary>How many are seen below the well: more in a longer one.</summary>
    internal static int Cartridges(CarbineLayout m) => (int)Math.Round(4 + 6 * m.Places.Length);

    private static double First(CarbineLayout m) => m.Places.Well.Deep + 9;

    private static double End(CarbineLayout m) => First(m) + Cartridges(m) * Pitch + Spring;

    // Under the last cartridge: the follower and what is left of the spring when it is full.
    private const double Spring = 13;

    private static double Lean(double down) => (3 + 0.1 * down) * Math.PI / 180;

    /// <summary>The middle line, so far down from the receiver and so far ahead of it: an arc, for the cartridges are thicker behind than in front.</summary>
    private static Vec Middle(CarbineLayout m, double down, double ahead = 0, double right = 0)
    {
        const double bend = 0.1 * Math.PI / 180;
        var (sin, cos) = Math.SinCos(Lean(down));
        var (sin0, cos0) = Math.SinCos(Lean(0));
        return new(m.Places.FeedX + (cos0 - cos) / bend + ahead * cos, -m.Top - (sin - sin0) / bend + ahead * sin, right);
    }

    private static Vec Fore(double down) => new(Math.Cos(Lean(down)), Math.Sin(Lean(down)), 0);

    private static IEnumerable<TargetPart> Build(CarbineLayout m)
    {
        var (half, side, end) = (m.Places.Well.Long / 2, new Vec(0, 0, 1), End(m));
        var mouth = m.Places.Well.Deep;
        // Something that goes all the way down, so long fore and aft and so wide.
        Mesh Down(double from, double to, double ahead, double right, double length, double wide, double radius = 0)
        {
            const int steps = 4;
            double Far(int i) => from + (to - from) * i / steps;
            return Boxed(i => (Fore(Far(i)), side), 1, [.. Enumerable.Range(0, steps + 1).Select(i => new Ring(Middle(m, Far(i), ahead, right), length, wide, radius))]);
        }

        yield return new("rack", Join([
            // The head goes up into the well, and under that is a collar that stops it.
            Boxed(Fore(0), side, 2, new(Middle(m, 0.5), 2 * half - 1, 22.5, 4), new(Middle(m, mouth + 1), 2 * half - 1, 22.5, 4)),
            Boxed(Fore(mouth), side, 2, new(Middle(m, mouth + 0.7), 2 * half + 3, 26.2, 5), new(Middle(m, mouth + 4), 2 * half + 3, 26.2, 5)),
            // The channel: a back, and a lip round the rims on each side.
            Down(mouth, end + 2, -half + 1.6, 0, 3.2, 23.4, 0.8), .. new[] { 11.6, -11.6 }.Select(aside => Down(mouth + 2, end + 2.6, -half + 6.5, aside, 11, 1.9)),
            // The floor.
            Boxed(Fore(end), side, 2, new(Middle(m, end), 2 * half, 26.4, 4), new(Middle(m, end + 5), 2 * half + 3, 28, 5), new(Middle(m, end + 8), 2 * half + 1, 26, 4)),
        ]), Treatment.PhosphatedSteel);
        yield return new("rack rails", Join([
            Down(mouth + 2, end + 3.2, 0.42 * half, 9.1, 6, 2.4, 0.7), Down(mouth + 3, end + 3.2, 0.42 * half, -9.1, 6, 2.4, 0.7),
        ]), Treatment.TreatedSteel);

        // As long as goes in between the channel and the front of the well.
        var all = Enumerable.Range(0, Cartridges(m)).Select(i =>
        {
            var down = First(m) + (i + 0.5) * Pitch;
            return Cartridge(Middle(m, down, 2.5 - half, i % 2 == 0 ? Aside : -Aside), Fore(down), 2 * half - 5.5, Thick);
        }).ToArray();
        yield return new("rack cartridges", Join(all.Select(c => c.Case)), Treatment.Brass);
        yield return new("rack bullets", Join(all.Select(c => c.Bullet)), Treatment.TreatedSteel);

        // The follower's upper side is as the last cartridge lies; the spring under it is a bent strip.
        var last = end - Spring;
        yield return new("rack follower", Join([
            Boxed(Fore(last), side, 1, new(Middle(m, last + 0.1), 2 * half - 9, 15, 1.5), new(Middle(m, last + 3.4), 2 * half - 9, 15, 1.5)),
            .. new (double Down, double Behind, double To, double Ahead)[] { (2.6, -15, 6.6, 14), (6, 14.6, 10, -14), (9.4, -14.6, 13.6, 15) }.Select((p, i) =>
                Sweep.Along([At(Middle(m, last + p.Down, p.Behind)), At(Middle(m, last + p.To, p.Ahead))], Rectangle(11 - i, 1.3), Crease, System.Numerics.Vector3.UnitY)),
        ]), Treatment.PlatedSteel);

        // Bent of one flat iron, and so wide that a finger in a glove goes through.
        System.Numerics.Vector3 On(double down, double ahead) => At(Middle(m, down, ahead));
        yield return new("rack loop", Sweep.Along(
            [On(end + 5, -16), On(end + 31, -16), On(end + 38.5, -9), On(end + 38.5, 9), On(end + 31, 16), On(end + 5, 16)], Rectangle(3, 7), Crease, System.Numerics.Vector3.UnitZ), Treatment.PlatedSteel);
    }

    private static System.Numerics.Vector3 At(Vec p) => CarbineShapes.At(p.X, p.Y, p.Z);

    private static IEnumerable<WearPlace> Wears(CarbineLayout m)
    {
        var (half, mouth, end) = (m.Places.Well.Long / 2, m.Places.Well.Deep, End(m));
        return
        [
            CarbineWear.Touch("rack loop", At(Middle(m, end + 37, -7)), At(Middle(m, end + 37, 7)), 15, 1),
            CarbineWear.Touch("rack channel", At(Middle(m, end - 40, -half)), At(Middle(m, end - 14, -half)), 17, 0.6),
            // The cartridges are pushed down along the rails and the lips when it is filled.
            .. new[] { 10.0, -10 }.Select(side => CarbineWear.Slide("rack rails", At(Middle(m, mouth + 6, 0.42 * half, side)), At(Middle(m, end - 4, 0.42 * half, side)), 7, 0.8, -System.Numerics.Vector3.UnitY)),
            CarbineWear.Slide("rack collar", At(Middle(m, mouth + 2, -half)), At(Middle(m, mouth + 2, half)), 15, 0.7, System.Numerics.Vector3.UnitY),
            CarbineWear.Knock("rack floor", At(Middle(m, end + 6, -half)), At(Middle(m, end + 6, half)), 19, 1),
            CarbineWear.Knock("rack channel", At(Middle(m, mouth + 12, -half)), At(Middle(m, end, -half)), 10, 0.7),
            CarbineWear.Dirt("rack floor", At(Middle(m, end - 1, -half + 4)), At(Middle(m, end - 1, half - 6)), 12, 0.9),
        ];
    }
}
