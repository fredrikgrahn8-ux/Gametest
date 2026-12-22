using static Gametest.Generators.CarbineShapes;

namespace Gametest.Generators;

/// <summary>
/// A muzzle that grows out of the barrel without a step: a smooth sleeve, one fine groove, and a crown in which the bore lies
/// deep and is guarded.
/// </summary>
internal static class CarbineFlushMuzzle
{
    private const double Length = 58;
    private const int Sides = 16;

    /// <summary>The library's entry.</summary>
    public static CarbinePart Part { get; } = CarbinePart.Muzzle("muzzle-flush", "flush muzzle", Build, Wears, Length - 14);

    private static double Radius(CarbineLayout m) => Math.Max(m.BarrelRadius + 3.5, 13.5);

    private static IEnumerable<TargetPart> Build(CarbineLayout m)
    {
        var (back, front, radius) = (m.Muzzle - Length, m.Muzzle, Radius(m));
        Mesh Tube(double bore, params (double X, double Radius)[] profile) =>
            Lathe.Turn([.. profile.Select(p => (M(p.X), M(p.Radius)))], Sides, M(bore));
        yield return new("muzzle sleeve", Join([
            Tube(4.5, (back, m.BarrelRadius + 0.5), (back + 33, radius - 0.5), (back + 39, radius), (front - 9, radius)),
            Tube(8.5, (front - 11, radius - 2), (front - 7.6, radius - 2), (front - 7.5, radius), (front - 1.6, radius), (front, radius - 1.6)),
        ]), Treatment.TreatedSteel);
    }

    private static IEnumerable<WearPlace> Wears(CarbineLayout m) =>
    [
        CarbineWear.Knock("muzzle", At(m.Muzzle - 3, 0), At(m.Muzzle, 0), 26, 0.8),
        CarbineWear.Gas("muzzle", At(m.Muzzle - 6, 0), At(m.Muzzle, 0), 56, 1),
    ];
}
