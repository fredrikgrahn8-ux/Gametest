using static Gametest.Generators.CarbineShapes;

namespace Gametest.Generators;

/// <summary>A slim muzzle: a nut with six flats on the barrel's end, a neck, and a lip that flares a little and guards the bore.</summary>
internal static class CarbineSlimMuzzle
{
    private const double Length = 34;

    /// <summary>The library's entry.</summary>
    public static CarbinePart Part { get; } = CarbinePart.Muzzle("muzzle-slim", "slim muzzle", Build, Wears, Length - 12);

    private static IEnumerable<TargetPart> Build(CarbineLayout m)
    {
        var (back, front, d) = (m.Muzzle - Length, m.Muzzle, m.BarrelRadius);
        // The nut's corners are broken at both ends; between its flats it is as thick as a wrench needs.
        var corner = (d + 2.2) / Math.Cos(Math.PI / 6);
        yield return new("muzzle nut", Round(Axis.X, default, 6, (back, d + 1.4), (back + 1.4, corner), (back + 11.6, corner), (back + 13, d + 1.4)), Treatment.HeatedSteel);
        yield return new("muzzle", Tube(
            18, 4.5, (back + 10, d + 0.5), (back + 20, d + 0.5), (front - 5, d + 2.6), (front - 1.2, d + 2.6), (front, d + 1.4)), Treatment.HeatedSteel);
    }

    private static IEnumerable<WearPlace> Wears(CarbineLayout m) =>
    [
        CarbineWear.Knock("muzzle", At(m.Muzzle - 3, 0), At(m.Muzzle, 0), 24, 0.9),
        CarbineWear.Gas("muzzle", At(m.Muzzle - 6, 0), At(m.Muzzle, 0), 58, 1),
    ];
}
