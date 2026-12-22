using static Gametest.Generators.CarbineShapes;

namespace Gametest.Generators;

/// <summary>
/// A flat, closed sight: a low, wide head with sensors behind one dark pane that goes round its front, and a small pane behind for
/// the eye. It hangs forward from a pillar that leans, and the two have one line behind. One lever in the foot's side takes hold of
/// the rail.
/// </summary>
internal static class CarbineVisorSight
{
    private const double FootHalfLength = 30;

    /// <summary>The library's entry.</summary>
    public static CarbinePart Part { get; } = CarbinePart.Sight(
        "sight-visor", "visor sight", Build, Wears, m => (m.Receiver / 2, m.SightAxis), FootHalfLength);

    // The head's length at its floor and roof, half its width, and how much pillar and head lean forward for each millimetre up.
    private const double Length = 80;
    private const double Half = 23;
    private const double Lean = 0.35;

    /// <summary>The sight's rear edge at a height: one line from the foot to the roof.</summary>
    private static double Rear(CarbineLayout m, double y) => m.Receiver / 2 - FootHalfLength + 1 + Lean * (y - m.RailTop);

    private static IEnumerable<TargetPart> Build(CarbineLayout m)
    {
        var (middle, axis, rail) = (m.Receiver / 2, m.SightAxis, m.RailTop);

        // A floor, a body and a roof. In front the body stands back between the other two, and the pane fills what is left.
        Level Head(double y, double from, double to, double less, double radius = 8) => new(
            axis + y, Rear(m, axis + y) + (from + to) / 2, (to - from) / 2, Half - less, radius);
        yield return new("sight head", Join([
            Upright(3, Head(-12.5, 3, Length - 9, 4), Head(-10.5, 0, Length - 4, 0), Head(-8, 0, Length - 3, 0)),
            Upright(3, Head(-9, 0.6, 46, 0.6), Head(10, 0.6, 46, 0.6)),
            Upright(3, Head(9, 0, Length + 2, 0), Head(11.5, 0.5, Length + 2, 0.5), Head(15.5, 7, Length - 9, 7)),
        ]), Treatment.Painted);

        // It lies a little inside the edges over and under it.
        yield return new("sight panes", Join([
            Upright(3, Head(-8.6, 40, Length - 1.5, 2, 7), Head(9.6, 40, Length - 1.5, 2, 7)),
            Upright(1, Head(-6.5, 0.1, 12, 9, 1), Head(8.6, 0.1, 12, 9, 1)),
        ]), Treatment.Glass);

        // The pillar's rear is that same line, and its front a bow from the foot to far out under the head. A low one is so
        // short that a few sections do.
        var (low, high) = (rail + 1, axis - 11.5);
        var (front, under) = (middle + 27, Rear(m, high) + Length - 20);
        var steps = high - low < 14 ? 1 : high - low < 25 ? 2 : 6;
        yield return new("sight pillar", Upright(3, [.. Enumerable.Range(0, steps + 1).Select(i =>
        {
            var t = (double)i / steps;
            var y = low + t * (high - low);
            var (back, ahead) = (Rear(m, y) + 1.5, Follow(t, (0, front), (0.4, front - Math.Min(16, 0.45 * (high - low))), (1, under)));
            return new Level(y, (back + ahead) / 2, (ahead - back) / 2, Follow(t, (0, 12), (0.4, 10.5), (1, 18.5)), 5);
        })]), Treatment.Painted);

        yield return new("sight mount", Upright(2,
            new(m.Top + 1, middle, FootHalfLength + 1, 14, 3), new(rail + 1, middle, FootHalfLength + 1, 14, 3),
            new(rail + 2.5, middle, FootHalfLength - 0.5, 12.5, 3)), Treatment.BlackAnodisedMetal);

        // The lever, flush in the foot's left side.
        yield return new("sight lever", Plate(-15.6, -12, 1, (middle - 22, m.Top + 2.2), (middle + 12, m.Top + 2.2), (middle + 15, m.Top + 5.4), (middle - 22, m.Top + 5.4)), Treatment.TurnedSteel);
    }

    private static IEnumerable<WearPlace> Wears(CarbineLayout m)
    {
        var (middle, axis, roof) = (m.Receiver / 2, m.SightAxis, m.SightAxis + 11);
        var (rear, front) = (Rear(m, axis), Rear(m, roof) + Length);
        return
        [
            CarbineWear.Knock("sight brow", At(front, roof, -14), At(front, roof, 14), 16, 0.6),
            CarbineWear.Knock("sight roof", At(rear + 8, roof, 21), At(front - 10, roof, 21), 12, 0.4),
            CarbineWear.Knock("sight roof", At(rear + 8, roof, -21), At(front - 10, roof, -21), 12, 0.4),
            CarbineWear.Rub("left sight", At(rear + 10, axis, -Half), At(rear + 38, axis, -Half), 18, 0.5),
            CarbineWear.Touch("sight lever", At(middle - 18, m.Top + 4, -16), At(middle + 8, m.Top + 4, -16), 10, 0.8),
            CarbineWear.Dirt("sight foot", At(middle - 26, m.RailTop + 4), At(middle + 26, m.RailTop + 4), 20, 0.5),
        ];
    }
}
