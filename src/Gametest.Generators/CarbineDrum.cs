using static Gametest.Generators.CarbineShapes;

namespace Gametest.Generators;

/// <summary>
/// A round magazine for much firing. The cartridges lie across it, so that it is no thicker than they are long, in a ring between two pressed bowls, which ribs stiffen as spokes do a wheel; a spring in
/// the hub turns the ring and sends them up through the neck. The spring is wound by a wing on the left, and two clips hold the bowls together.
/// </summary>
internal static class CarbineDrum
{
    private const double Radius = 62;
    private const double Half = 27.5;
    private const int Ribs = 8;

    /// <summary>The library's entry.</summary>
    public static CarbinePart Part { get; } = CarbinePart.Feed("feed-drum", "drum", Build, Wears, new CarbineFeed(FeedWay.Below)
    {
        Moves = ["drum", "drum clips", "drum key"],
        Removal = m => new(At(Middle(m).X, Middle(m).Y - Radius + 22) * 1000, [new(0, -m.Places.Well.Deep - 16, 0)]),
    });

    /// <summary>The wheel's middle: ahead of the well, so that it is clear of the hand at the trigger, and as high as the well and the handguard let it be.</summary>
    private static (double X, double Y) Middle(CarbineLayout m)
    {
        var x = m.Places.FeedX + 30;
        // Where it begins to be under the handguard it is a little below the highest that it goes there.
        var ahead = Math.Max(m.Receiver - 6 - x, 0);
        var under = -m.BarrelRadius - 36 - (ahead < Radius ? Math.Sqrt((Radius + 2) * (Radius + 2) - ahead * ahead) : 0);
        return (x, Math.Min(-m.Top - m.Places.Well.Deep - Radius + 5, under));
    }

    private static IEnumerable<TargetPart> Build(CarbineLayout m)
    {
        var (x, top, half) = (m.Places.FeedX, -m.Top, m.Places.Well.Long / 2);
        var (cx, cy) = Middle(m);
        var mouth = top - m.Places.Well.Deep;
        var (fore, side) = (new Vec(1, 0, 0), new Vec(0, 0, 1));
        // Wider outwards, as the spokes of a pressed wheel are.
        IEnumerable<Mesh> Rib(int i)
        {
            var (sin, cos) = Math.SinCos(2 * Math.PI * (i + 0.5) / Ribs);
            (double, double) On(double along, double aside) => (cx + along * cos - aside * sin, cy + along * sin + aside * cos);
            (double, double)[] outline = [On(26, -4), On(50, -7.5), On(50, 7.5), On(26, 4)];
            return [Plate(-Half - 1.8, -Half + 3, 1.4, outline), Plate(Half - 3, Half + 1.8, 1.4, outline)];
        }

        yield return new("drum", Join([
            // Two bowls, and the seam where their rims are folded over each other.
            Round(Axis.Z, (cx, cy, 0), 30, (-Half, Radius - 8), (-Half + 3.5, Radius - 2), (-Half + 9, Radius), (-1.8, Radius), (-1.2, Radius + 1.8), (1.2, Radius + 1.8), (1.8, Radius), (Half - 9, Radius), (Half - 3.5, Radius - 2), (Half, Radius - 8)),
            .. Enumerable.Range(0, Ribs).SelectMany(Rib),
            // The neck, where the cartridges turn a quarter on their way up: it goes over into the wheel.
            Boxed(fore, side, 2, new(new(x, top + 4, 0), 2 * half, 22.5, 5), new(new(x, mouth - 4, 0), 2 * half, 22.5, 5)),
            Plate(-19, 19, 5, (x - half - 2, mouth - 2), (cx - Radius + 0.5, cy + 6), (cx + 16, cy + 20), (Math.Max(x + half + 2, cx + 14), mouth - 2)),
        ]), Treatment.Moulded) { Finished = FinishedAs.MagazineBase };

        // Across the seam, one behind and one in front.
        yield return new("drum clips", Join([.. new[] { 205.0, -25 }.Select(degrees =>
        {
            var (sin, cos) = Math.SinCos(degrees * Math.PI / 180);
            var (way, round) = (new Vec(cos, sin, 0), new Vec(-sin, cos, 0));
            return Boxed(round, side, 1, new(new Vec(cx, cy, 0) + way * (Radius - 2), 13, 24, 2), new(new Vec(cx, cy, 0) + way * (Radius + 3), 13, 24, 2), new(new Vec(cx, cy, 0) + way * (Radius + 4.5), 10, 20, 2));
        })]), Treatment.PlatedSteel);
        var (turn, wing) = Math.SinCos(0.6);
        yield return new("drum key", Join([
            Round(Axis.Z, (cx, cy, 0), 14, (-Half - 5, 19), (-Half - 3.5, 21), (-Half + 1, 21)),
            Boxed(new Vec(wing, turn, 0), new Vec(-turn, wing, 0), 1, new(new(cx, cy, -Half + 1), 34, 9, 2), new(new(cx, cy, -Half - 10), 34, 6, 2), new(new(cx, cy, -Half - 11.5), 30, 4, 1.5)),
            Round(Axis.Z, (cx, cy, 0), 14, (Half - 1, 17), (Half + 2.5, 17), (Half + 4, 15)),
        ]), Treatment.TurnedSteel);
    }

    private static IEnumerable<WearPlace> Wears(CarbineLayout m)
    {
        var (x, half) = (m.Places.FeedX, m.Places.Well.Long / 2);
        var (cx, cy) = Middle(m);
        var mouth = -m.Top - m.Places.Well.Deep;
        return
        [
            CarbineWear.Touch("drum key", At(cx - 14, cy - 9, -36), At(cx + 14, cy + 9, -36), 16, 1),
            CarbineWear.Touch("drum", At(cx - 20, cy - 52), At(cx + 20, cy - 52), 34, 0.6),
            CarbineWear.Slide("drum neck", At(x - half, mouth - 1), At(x + half, mouth - 1), 15, 0.7, System.Numerics.Vector3.UnitY),
            CarbineWear.Knock("drum rim", At(cx - 34, cy - 50), At(cx + 34, cy - 50), 26, 1),
            CarbineWear.Knock("drum rim", At(cx + 58, cy - 14), At(cx + 58, cy + 14), 18, 0.7),
            // It lies against the hip.
            CarbineWear.Rub("drum side", At(cx - 24, cy, -Half - 1), At(cx + 24, cy, -Half - 1), 40, 1),
            CarbineWear.Dirt("drum neck", At(x - half, mouth - 8), At(x + half + 8, mouth - 8), 17, 0.9),
            .. CarbineWear.BothSides(CarbineWear.Dirt("drum hub", At(cx, cy + 20, Half), At(cx, cy - 20, Half), 14, 0.5)),
        ];
    }
}
