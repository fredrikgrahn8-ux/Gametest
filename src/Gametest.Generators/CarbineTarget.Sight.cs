namespace Gametest.Generators;

/// <content>The sight: a tube with wider ends, a lens in each, two rings and the mount that takes them down to the rail.</content>
public static partial class CarbineTarget
{
    private const double MountHalfLength = 33;

    private static IEnumerable<TargetPart> Sight(Layout m)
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
            Lathe.Turn([.. outside.Select(p => (M(middle + p.Along), M(p.Radius)))], 16, M(glass)), axis), TargetSurface.Polymer);

        // One body of glass fills the tube; its two ends, some way in from the tube's, are the lenses.
        yield return new("lenses", Round(
            Axis.X, (middle, axis, 0), 16, (4 - half, glass + 0.2), (half - 5, glass + 0.2)), TargetSurface.Glass);

        // The adjustment knobs, on top and to the right.
        yield return new("sight knobs", Join([
            Round(Axis.Y, (middle, axis, 0), 8, (10, 7.5), (22, 7.5), (23.2, 6.3)),
            Round(Axis.Z, (middle, axis, 0), 8, (10, 7.5), (22, 7.5), (23.2, 6.3)),
        ]), TargetSurface.Steel);

        Mesh Ring(double x) => Round(Axis.X, (x, axis, 0), 16, (-5, 18.6), (5, 18.6));
        // Each post is wider at its foot, and leans in from it.
        Mesh Post(int end) => Upright(1,
            new(m.RailTop + 1, middle + end * 23, 9, 12, 2.5), new(axis - 8, middle + end * 19, 5.6, 8.5, 2));
        yield return new("sight mount", Join([
            Along(1, 1,
                new(middle - MountHalfLength, m.Top + 1, m.RailTop + 3, 13, 3, 2), new(middle + MountHalfLength, m.Top + 1, m.RailTop + 3, 13, 3, 2)),
            Ring(middle - 19), Ring(middle + 19), Post(-1), Post(1),
        ]), TargetSurface.Steel);
    }
}
