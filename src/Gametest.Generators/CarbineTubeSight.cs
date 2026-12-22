using static Gametest.Generators.CarbineShapes;

namespace Gametest.Generators;

/// <summary>A sight in a tube with wider ends, a lens in each, two rings and the waisted mount that takes them down to the rail.</summary>
internal static class CarbineTubeSight
{
    private const double MountHalfLength = 33;

    // It is looked at from closer than anything else on the carbine.
    private const int Sides = 20;

    /// <summary>The library's entry.</summary>
    public static CarbinePart Part { get; } = CarbinePart.Sight(
        "sight-tube", "tube sight", Build, Wears, m => (m.Receiver / 2, m.SightAxis), MountHalfLength);

    private static IEnumerable<TargetPart> Build(CarbineLayout m)
    {
        const double half = 52;
        const double glass = 15.4;
        var (middle, axis) = (m.Receiver / 2, m.SightAxis);

        // The outside, wider at the front, where the light comes in.
        (double Along, double Radius)[] outside =
        [
            (-half, 16.8), (-half + 1.6, 18.4), (-half + 13, 18.4), (-half + 19, 16),
            (half - 27, 16), (half - 20, 19), (half - 1.6, 19), (half, 17.2),
        ];
        yield return new("sight tube", Raised(
            Lathe.Turn([.. outside.Select(p => (M(middle + p.Along), M(p.Radius)))], Sides, M(glass)), axis), Treatment.Moulded);

        // One body of glass fills the tube; its two ends, some way in from the tube's, are the lenses. Its edges are not
        // round, but are inside the tube's wider ends, and it is slimmer where the tube is.
        var edge = (glass + 0.2) / Math.Cos(Math.PI / 8);
        yield return new("lenses", Round(
            Axis.X, (middle, axis, 0), 8, (4 - half, edge), (-10, glass - 1.4), (half - 5, edge)), Treatment.Glass);

        // The adjustment knobs, on top and to the right.
        yield return new("sight knobs", Join([
            Round(Axis.Y, (middle, axis, 0), 10, (10, 7.5), (22, 7.5), (23.2, 6.3)),
            Round(Axis.Z, (middle, axis, 0), 10, (10, 7.5), (22, 7.5), (23.2, 6.3)),
        ]), Treatment.BlackAnodisedMetal);

        // One body from the rail to the rings, narrow in the waist; the lower it is, the less it draws in.
        var (low, head) = (m.RailTop + 3, axis - 10);
        var waist = MountHalfLength - Math.Min(18, 0.7 * (head - low));
        Mesh Ring(double x) => Round(Axis.X, (x, axis, 0), Sides, (-5, 18.6), (5, 18.6));
        yield return new("sight mount", Join([
            Upright(1,
                new(m.Top + 1, middle, MountHalfLength, 13.5, 3), new(low, middle, MountHalfLength, 13.5, 3),
                new((low + head) / 2, middle, waist, 8.5, 3), new(head, middle, 25, 10, 3)),
            Ring(middle - 19), Ring(middle + 19),
        ]), Treatment.AnodisedMetal);
    }

    private static IEnumerable<WearPlace> Wears(CarbineLayout m)
    {
        // Round the rims of the tube, which are wider in front.
        IEnumerable<WearPlace> Rim(string name, double x, double radius, double strength) => Enumerable.Range(0, 6).Select(i =>
        {
            var (sin, cos) = Math.SinCos(Math.PI / 3 * i);
            var point = At(x, m.SightAxis + radius * cos, radius * sin);
            return CarbineWear.Knock(name, point, point, 16, strength);
        });
        return
        [
            .. Rim("sight front", m.Receiver / 2 + 51, 18, 0.7),
            .. Rim("sight rear", m.Receiver / 2 - 51, 17.5, 0.5),
            CarbineWear.Dirt("sight rings", At(m.Receiver / 2 - 26, m.SightAxis - 6), At(m.Receiver / 2 - 12, m.SightAxis - 6), 23, 0.7),
            CarbineWear.Dirt("sight rings", At(m.Receiver / 2 + 12, m.SightAxis - 6), At(m.Receiver / 2 + 26, m.SightAxis - 6), 23, 0.7),
        ];
    }
}
