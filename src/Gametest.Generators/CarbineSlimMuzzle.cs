using static Gametest.Generators.CarbineShapes;

namespace Gametest.Generators;

/// <summary>A slim muzzle: a nut on the barrel's end, a neck, and a lip that flares a little and guards the bore.</summary>
internal static class CarbineSlimMuzzle
{
    private const double Length = 34;

    /// <summary>The library's entry.</summary>
    public static CarbinePart Part { get; } = CarbinePart.Muzzle("muzzle-slim", "slim muzzle", Build, Wears, Length - 12);

    private static IEnumerable<TargetPart> Build(CarbineLayout m)
    {
        var (back, front, d) = (m.Muzzle - Length, m.Muzzle, m.BarrelRadius);
        (double X, double Radius)[] profile =
        [
            (back, d + 1), (back + 1, d + 2), (back + 9, d + 2), (back + 10, d + 0.4), (back + 19, d + 0.4), (front - 5, d + 2.6), (front - 1.2, d + 2.6), (front, d + 1.4),
        ];
        yield return new("muzzle nut", Lathe.Turn([.. profile.Select(p => (M(p.X), M(p.Radius)))], 18, M(4.5)), Treatment.HeatedSteel);
    }

    private static IEnumerable<WearPlace> Wears(CarbineLayout m) =>
    [
        CarbineWear.Knock("muzzle", At(m.Muzzle - 3, 0), At(m.Muzzle, 0), 24, 0.9),
        CarbineWear.Gas("muzzle", At(m.Muzzle - 6, 0), At(m.Muzzle, 0), 58, 1),
    ];
}
