using static Gametest.Generators.CarbineShapes;

namespace Gametest.Generators;

/// <summary>
/// A smooth muzzle: a sleeve in the shells' own coat round the barrel's end, one fine groove, and a dark crown of steel in which the bore
/// lies deep and is guarded.
/// </summary>
internal static class CarbineFlushMuzzle
{
    private const double Length = 58;
    private const int Sides = 16;

    /// <summary>The library's entry.</summary>
    public static CarbinePart Part { get; } = CarbinePart.Muzzle("muzzle-flush", "flush muzzle", Build, Wears, Length - 14);

    private static double Radius(CarbineLayout m) => Math.Max(m.MuzzleRadius + 3.5, 13.5);

    private static IEnumerable<TargetPart> Build(CarbineLayout m)
    {
        var (back, front, radius) = (m.Muzzle - Length, m.Muzzle, Radius(m));
        yield return new("muzzle sleeve", Tube(Sides, 4.5,
            (back, m.MuzzleRadius + 0.6), (back + 1.6, m.MuzzleRadius + 2.2), (back + 34, radius), (front - 12.5, radius)), Treatment.Painted);
        yield return new("muzzle crown", Tube(Sides, 8.5,
            (front - 14, radius - 2), (front - 11.1, radius - 2), (front - 11, radius), (front - 1.6, radius), (front, radius - 1.6)), Treatment.TreatedSteel);
    }

    private static IEnumerable<WearPlace> Wears(CarbineLayout m) =>
    [
        CarbineWear.Knock("muzzle", At(m.Muzzle - 3, 0), At(m.Muzzle, 0), 26, 0.8),
        CarbineWear.Gas("muzzle", At(m.Muzzle - 6, 0), At(m.Muzzle, 0), 56, 1),
    ];
}
