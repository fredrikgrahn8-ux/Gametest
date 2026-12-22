namespace Gametest.Generators;

/// <content>The sight: a tube with wider ends, a lens in each, two rings and the waisted mount that takes them down to the rail.</content>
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

        // One body from the rail to the rings, narrow in the waist; the lower it is, the less it draws in.
        var (low, head) = (m.RailTop + 3, axis - 10);
        var waist = MountHalfLength - Math.Min(18, 0.7 * (head - low));
        Mesh Ring(double x) => Round(Axis.X, (x, axis, 0), 16, (-5, 18.6), (5, 18.6));
        yield return new("sight mount", Join([
            Upright(1,
                new(m.Top + 1, middle, MountHalfLength, 13.5, 3), new(low, middle, MountHalfLength, 13.5, 3),
                new((low + head) / 2, middle, waist, 8.5, 3), new(head, middle, 25, 10, 3)),
            Ring(middle - 19), Ring(middle + 19),
        ]), TargetSurface.Steel);
    }
}
