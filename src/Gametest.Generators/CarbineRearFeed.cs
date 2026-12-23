using static Gametest.Generators.CarbineShapes;

namespace Gametest.Generators;

/// <summary>
/// A magazine behind the grip, up into a shoe that is clamped round the stock's front: the weight lies at the shoulder, and in front the weapon is clean. A long bolt fetches the cartridge from there, over the hand.
/// The forearm goes past its right side, so the hand holds from further out; and it is long, so that its lower end, with slits in it and a broad foot, is seen under the arm.
/// </summary>
internal static class CarbineRearFeed
{
    private const double Wide = 23;

    /// <summary>The library's entry.</summary>
    public static CarbinePart Part { get; } = CarbinePart.Feed("feed-rear", "rear magazine", Build, Wears, new CarbineFeed(FeedWay.BehindGrip)
    {
        Well = FeedWell.Covered,
        Moves = ["rear magazine", "rear magazine slits", "rear cartridges", "rear magazine foot"],
        Removal = m => new(On(m, Down(m) + 2) * 1000, [new(-0.1 * 66, -66, 0)]),
    },
        turnsHand: true,
        refuses: (m, _) => m.Places.BoltPull is { } pull ? $"the bolt is pulled back by hand, and goes only {pull:0} mm: too short to fetch a cartridge from behind the grip" : null);

    // It leans back as it goes down, so that the hand has its room; and more toward its end, for the cartridges are thicker behind than in front.
    private const double Leans = 0.1;

    /// <summary>How far down under the receiver's underside it goes.</summary>
    private static double Down(CarbineLayout m) => 104 + 34 * m.Places.Length;

    private static double Half(CarbineLayout m) => m.Places.Well.Long / 2 - 1;

    /// <summary>The middle of the shoe, fore and aft: as near the stock's band as the hand on the grip leaves it, however that leans.</summary>
    private static double Middle(CarbineLayout m) => Math.Min(-19, m.Places.GripX - 105 * m.Lean.Sin - 52) - Half(m) - 3.5;

    private static double X(CarbineLayout m, double down) => Middle(m) - Leans * down - 5 * Math.Pow(Math.Max(down, 0) / Down(m), 2);

    private static System.Numerics.Vector3 On(CarbineLayout m, double down, double ahead = 0, double right = 0) => At(X(m, down) + ahead, -m.Top - down, right);

    private static IEnumerable<TargetPart> Build(CarbineLayout m)
    {
        var (half, middle, under, end) = (Half(m), Middle(m), -m.Top, Down(m));
        // The shoe goes round the stock from below, as high as holds on to the thinnest; and it is drawn in to the magazine under it.
        var high = 0.42 * m.Top;
        yield return new("rear shoe", Join([
            Upright(2,
                new(under - 17, X(m, 17), half + 4.5, Wide / 2 + 4, 6), new(under - 15, X(m, 15), half + 5.5, Wide / 2 + 5, 7), new(under - 6, middle - 1, half + 5.5, Wide / 2 + 5.5, 7),
                new(under + 7, middle - 1, half + 5.5, 24.7, 6), new(high - 2, middle - 1, half + 5.5, 24.7, 6), new(high, middle - 1, half + 3.5, 22.7, 5)),
        ]), Treatment.Painted);
        var screws = new[] { -1, 1 }.Select(way => (X: middle - 1 + way * (half - 5), Y: high - 9));
        yield return new("rear shoe screws", Join([.. screws.Select(p => Bolt((p.X, p.Y), 3.6, -25.7, 25.7))]), Treatment.PlatedSteel);

        // The catch is behind, for the thumb of the hand that takes the magazine.
        var back = X(m, 14) - half - 5;
        yield return new("rear catch", Join([
            Boxed(new Vec(1, 0, 0), new Vec(0, 0, 1), 1, new(new(back - 4, under + 1, 0), 9, 14, 1.4), new(new(back - 3.4, under - 16, 0), 6, 14, 1.4), new(new(back - 6, under - 27, 0), 5, 16, 1.4)),
            Round(Axis.Z, (back - 2.4, under - 6, 0), 8, (-9, 3), (9, 3)),
        ]), Treatment.TreatedSteel);

        Mesh Box(double from, double to, double longer, double wide, double radius, int corners, double behind = 0)
        {
            const int steps = 5;
            return Upright(corners, [.. Enumerable.Range(0, steps + 1).Select(i => from + (to - from) * i / steps).Select(down => new Level(under - down, X(m, down) - behind, half + longer, wide / 2, radius))]);
        }

        yield return new("rear magazine", Join([
            Box(-3, end - 3, 0, Wide, 5, 3),
            // A rib along each broad side, where the two rows meet; and a step all round where it stops in the shoe.
            Box(26, end - 8, -0.72 * half, Wide + 2.6, 1.2, 1, 0.42 * half),
            Upright(2, new(under - 18, X(m, 18), half + 1.6, Wide / 2 + 1.6, 6), new(under - 21, X(m, 21), half + 1.6, Wide / 2 + 1.6, 6), new(under - 22, X(m, 22), half + 0.4, Wide / 2 + 0.4, 5)),
        ]), Treatment.MouldedInHalves) { Finished = FinishedAs.Magazine };

        // In its lower end are slits with a rim, one for each of the last cartridges.
        const double pitch = 11.4;
        const int count = 5;
        var (first, ahead) = (end - 14 - count * pitch, 0.28 * half);
        Mesh Side(int right, double down, double tall, double from, double to, double inner, double outer) => Boxed(new Vec(1, 0, 0), new Vec(0, 0, 1), 1,
            new(new(X(m, down) + (from + to) / 2, under - down, right * (inner + outer) / 2), to - from, outer - inner, 0), new(new(X(m, down + tall) + (from + to) / 2, under - down - tall, right * (inner + outer) / 2), to - from, outer - inner, 0));
        const double skin = Wide / 2;
        yield return new("rear magazine slits", Join(new[] { -1, 1 }.SelectMany(right => (Mesh[])
        [
            Side(right, first - 1, count * pitch + 2, ahead - 15, ahead + 15, skin - 4, skin + 0.3),
            Side(right, first - 2, count * pitch + 4, ahead - 17, ahead - 14, skin - 3, skin + 1.9), Side(right, first - 2, count * pitch + 4, ahead + 14, ahead + 17, skin - 3, skin + 1.9),
            .. Enumerable.Range(0, count + 1).Select(i => Side(right, first + i * pitch - 1.2, 2.4, ahead - 14.6, ahead + 14.6, skin - 3, skin + 1.6)),
        ])), Treatment.PhosphatedSteel);
        yield return new("rear cartridges", Join(
            from right in new[] { -1, 1 }
            from i in Enumerable.Range(0, count)
            let down = first + (i + 0.5) * pitch
            select Round(Axis.X, (X(m, down) + ahead, under - down, right * (skin - 3.9)), 8, (-14.8, 5), (14.8, 5))), Treatment.Brass);

        // The foot is broad, for a hand to strike it home and to draw it by.
        yield return new("rear magazine foot", Upright(2,
            new(under - end + 6, X(m, end - 6), half + 1.5, Wide / 2 + 1.5, 6), new(under - end + 4, X(m, end - 4), half + 4.5, Wide / 2 + 3.5, 7), new(under - end - 4, X(m, end + 4), half + 4.5, Wide / 2 + 3.5, 7), new(under - end - 7, X(m, end + 7), half + 1.5, Wide / 2 + 0.5, 6)),
            Treatment.Moulded) { Finished = FinishedAs.MagazineBase };
    }

    private static IEnumerable<WearPlace> Wears(CarbineLayout m)
    {
        var (half, end) = (Half(m), Down(m));
        return
        [
            CarbineWear.Touch("rear magazine", On(m, 45, -half - 2), On(m, end - 20, -half - 2), 18, 0.7),
            CarbineWear.Touch("rear catch", On(m, 24, -half - 10, -5), On(m, 24, -half - 10, 5), 11, 1),
            CarbineWear.Slide("rear magazine", On(m, 24, -half, 12), On(m, 24, half, 12), 11, 0.8, System.Numerics.Vector3.UnitY),
            CarbineWear.Slide("rear magazine", On(m, 24, -half, -12), On(m, 24, half, -12), 11, 0.8, System.Numerics.Vector3.UnitY),
            CarbineWear.Knock("rear magazine foot", On(m, end + 5, -half), On(m, end + 5, half), 24, 1),
            // The sleeve goes past it with every step.
            CarbineWear.Rub("rear shoe", At(Middle(m) - half, -m.Top + 6, 25), At(Middle(m) + half, -m.Top + 6, 25), 20, 0.8),
            CarbineWear.Dirt("rear shoe", On(m, 18, -half), On(m, 18, half), 17, 0.6),
            CarbineWear.Dirt("rear magazine slits", On(m, end - 20, -8), On(m, end - 60, -8), 20, 0.4),
        ];
    }
}
