using static Gametest.Generators.CarbineShapes;

namespace Gametest.Generators;

/// <summary>
/// A small, light sight: a short tube with one lens, on a trestle of two forged legs that stand apart on a thin foot along the
/// rail and lean together under the tube. Between them there is nothing.
/// </summary>
internal static class CarbineTrestleSight
{
    private const double FootHalfLength = 33;
    private const int Sides = 20;

    // The tube: half its length, its hole and its outside.
    private const double Half = 14;
    private const double Hole = 12;
    private const double Outside = 14.6;

    /// <summary>The library's entry.</summary>
    public static CarbinePart Part { get; } = CarbinePart.Sight(
        "sight-trestle", "trestle sight", Build, Wears, m => (m.Receiver / 2 + 5, m.SightAxis), FootHalfLength - 1);

    private static IEnumerable<TargetPart> Build(CarbineLayout m)
    {
        var (middle, axis, rail) = (m.Receiver / 2, m.SightAxis, m.RailTop);
        var foot = rail + 2.5;
        yield return new("sight mount", Join([
            Upright(2,
                new(m.Top + 1, middle, FootHalfLength, 12.5, 4), new(foot - 1.2, middle, FootHalfLength, 12.5, 4),
                new(foot, middle, FootHalfLength - 1.2, 11.3, 4)),
            // A screw through each end clamps it to the rail.
            Bolt((middle - 25, m.Top + 4.4), 3, -14.5, 14.5), Bolt((middle + 25, m.Top + 4.4), 3, -14.5, 14.5),
        ]), Treatment.PhosphatedSteel);

        // They bow a little, as something drawn out under a hammer does, and run into each other under the tube.
        var (low, high) = (foot - 1.5, axis - Outside + 1.5);
        Mesh Leg(int way) => Sweep.Along(
            [.. new[] { (27, 0), (19.5, 0.28), (13.5, 0.55), (9, 0.8), (6.5, 1.0) }.Select(p => At(middle + way * p.Item1, low + p.Item2 * (high - low)))],
            Profiles.RoundedRectangle(M(12), M(5.5), M(1.4), 1), CoarseCrease, way * System.Numerics.Vector3.UnitX);
        yield return new("sight legs", Join([Leg(1), Leg(-1)]), Treatment.Painted);

        (double Along, double Radius)[] outside =
            [(-Half, Outside - 0.6), (0.8 - Half, Outside), (Half - 7, Outside), (Half - 5, Outside + 1.4), (Half - 1, Outside + 1.4), (Half, Outside + 0.4)];
        yield return new("sight tube", Raised(
            Lathe.Turn([.. outside.Select(p => (M(middle + p.Along), M(p.Radius)))], Sides, M(Hole)), axis), Treatment.Painted);
        // The lens is set in, away from rain and knocks. Its edge is inside the tube's wall.
        var edge = (Hole + 0.2) / Math.Cos(Math.PI / 8);
        yield return new("lens", Round(Axis.X, (middle, axis, 0), 8, (2.5, edge), (7, edge)), Treatment.Glass);
        yield return new("sight knobs", Join([
            Round(Axis.Y, (middle - 4, axis, 0), 10, (Hole + 0.8, 4.2), (18.5, 4.2), (19.5, 3.2)),
            Round(Axis.Z, (middle - 4, axis, 0), 10, (Hole + 0.8, 4.2), (18.5, 4.2), (19.5, 3.2)),
        ]), Treatment.TurnedSteel);
    }

    private static IEnumerable<WearPlace> Wears(CarbineLayout m)
    {
        var (middle, axis) = (m.Receiver / 2, m.SightAxis);
        return
        [
            CarbineWear.Knock("sight front", At(middle + Half - 3, axis + 9, -10), At(middle + Half - 3, axis + 9, 10), 16, 0.5),
            CarbineWear.Knock("sight rear", At(middle - Half, axis + 9, -9), At(middle - Half, axis + 9, 9), 14, 0.4),
            CarbineWear.Touch("sight knob", At(middle - 4, axis + 18), At(middle - 4, axis + 19), 10, 0.8),
            CarbineWear.Touch("sight knob", At(middle - 4, axis, 18), At(middle - 4, axis, 19), 10, 0.8),
            CarbineWear.Rub("left sight", At(middle - 10, axis, -Outside), At(middle + 10, axis, -Outside), 14, 0.4),
            CarbineWear.Dirt("sight foot", At(middle - 26, m.RailTop + 3), At(middle + 26, m.RailTop + 3), 14, 0.7),
        ];
    }
}
