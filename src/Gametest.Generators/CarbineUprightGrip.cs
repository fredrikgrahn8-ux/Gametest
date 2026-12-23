using static Gametest.Generators.CarbineShapes;

namespace Gametest.Generators;

/// <summary>
/// A grip that stands nearly upright, for close work with the weapon drawn in to the body: a steel strap down its middle, and a scale on each side, screwed together through it. A heel at its head lies over
/// the web of the thumb, and on a toe at its foot the little finger stands.
/// </summary>
internal static class CarbineUprightGrip
{
    /// <summary>The library's entry.</summary>
    public static CarbinePart Part { get; } = CarbinePart.Grip("grip-upright", "upright grip", Build, Wears, leans: Leans, heldLower: 4.5);

    /// <summary>A quarter of what the measures say.</summary>
    private static double Leans(CarbineLayout m) => 0.25 * Math.Atan2(m.Lean.Sin, m.Lean.Cos) * 180 / Math.PI;

    /// <summary>A point so far down from the underside along the grip and so far ahead of its middle line, which goes through the hand's point.</summary>
    private static (double X, double Y) On(CarbineLayout m, double down, double ahead = 0)
    {
        var (sin, cos) = Math.SinCos(Leans(m) * Math.PI / 180);
        var hand = m.Measures.GripHand;
        var from = (hand.Y + m.Top) / -cos;
        return (hand.X - (down - from) * sin + ahead * cos, -m.Top - down * cos - ahead * sin);
    }

    // Down the middle line: how far behind it and ahead of it the grip goes, and how wide it is.
    private static readonly (double Down, double Rear, double Front, double Width)[] Rings =
        [(-7, 34, 21, 25), (3, 33, 21, 26), (10, 28.5, 21, 28), (19, 23.5, 21.5, 30), (32, 21.5, 23, 32), (52, 22.5, 22.5, 33.5), (72, 23, 22.5, 33.5), (84, 23.5, 25, 33), (91, 24, 33, 32.5), (99, 24, 36, 32), (103, 21.5, 33, 27)];

    private static IEnumerable<TargetPart> Build(CarbineLayout m)
    {
        var lean = Leans(m) * Math.PI / 180;
        var (sin, cos) = Math.SinCos(lean);
        Mesh Through(double more, double? wide, IEnumerable<(double Down, double Rear, double Front, double Width)> rings) => Loft.Between(
            [.. rings.Select(g =>
            {
                // The heel stops ahead of the stock's band, wherever that is; and the trigger's guard ends inside the grip, however far that leans.
                var rear = Math.Min(g.Rear, On(m, g.Down).X - 2.2) + more;
                var front = (g.Down is > 10 and < 52 ? Math.Max(g.Front, m.Places.Guard.Rear + 2.5 - On(m, g.Down).X) : g.Front) + more;
                var (x, y) = On(m, g.Down, (front - rear) / 2);
                var length = rear + front;
                return new Frame(
                    At(x, y), System.Numerics.Vector3.UnitZ, new System.Numerics.Vector3((float)cos, (float)-sin, 0),
                    wide is { } plate ? Profiles.RoundedRectangle(M(plate), M(length), M(1.2), 1) : Profiles.RoundedRectangle(M(g.Width), M(length), M(0.42 * g.Width), 4));
            })],
            60f);
        yield return new("grip", Through(0, null, Rings), Treatment.MouldedForTheHand)
        {
            Finished = FinishedAs.Grip, Along = new((float)-sin, (float)-cos, 0),
        };
        yield return new("grip strap", Through(0.7, 6.5, Rings.Skip(1).SkipLast(1)), Treatment.TreatedSteel);
        yield return new("grip screws", Join([.. new[] { 24.0, 88 }.Select(down => On(m, down)).Select(p => Bolt((p.X, p.Y), 4, -16.6, 16.6))]), Treatment.PlatedSteel);
    }

    private static IEnumerable<WearPlace> Wears(CarbineLayout m)
    {
        System.Numerics.Vector3 On3(double down, double ahead = 0, double right = 0) => At(On(m, down, ahead).X, On(m, down, ahead).Y, right);
        return
        [
            CarbineWear.Touch("grip hand", On3(22), On3(88), 34, 1),
            CarbineWear.Touch("grip heel", On3(8, -26), On3(16, -24), 18, 0.8),
            CarbineWear.Knock("grip foot", On3(100, -18), On3(100, 30), 20, 0.9),
            .. CarbineWear.BothSides(CarbineWear.Dirt("grip screws", On3(24, 0, 16), On3(24, 0, 16), 9, 0.7)),
            .. CarbineWear.BothSides(CarbineWear.Dirt("grip screws", On3(88, 0, 16), On3(88, 0, 16), 9, 0.8)),
        ];
    }
}
