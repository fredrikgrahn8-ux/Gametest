using static Gametest.Generators.CarbineShapes;

namespace Gametest.Generators;

/// <summary>
/// A heavy muzzle brake: square blocks of steel between a thick plate above and one below. The gas goes out to the sides
/// between them, and two bolts clamp it to the barrel.
/// </summary>
internal static class CarbineSquareBrake
{
    private const double Length = 59;

    /// <summary>The library's entry.</summary>
    public static CarbinePart Part { get; } = CarbinePart.Muzzle("muzzle-square", "square brake", Build, Wears, Length - 14);

    private static IEnumerable<TargetPart> Build(CarbineLayout m)
    {
        const double bore = 5;
        const double chamfer = 4.5;
        var (back, front, half) = (m.Muzzle - Length, m.Muzzle, Half(m));
        // The two plates lie a hair inside the blocks, and end in the outer two.
        (double, double)[] plate =
        [
            (half - HairsBreadth, half - 7), (half - HairsBreadth, half - chamfer - HairsBreadth),
            (half - chamfer - HairsBreadth, half - HairsBreadth), (chamfer + HairsBreadth - half, half - HairsBreadth),
            (HairsBreadth - half, half - chamfer - HairsBreadth), (HairsBreadth - half, half - 7),
        ];
        Mesh Over(int side) => Bar((back + 12, Turned(plate, side)), (front - 4, Turned(plate, side)));
        yield return new("muzzle brake", Join([
            Bored(bore, (back, half - 3, chamfer), (back + 3, half, chamfer), (back + 20, half, chamfer)),
            Bored(bore, (back + 31, half - 1, chamfer), (back + 36.5, half - 1, chamfer)),
            // The bore's mouth is wide, so that nothing the front is knocked against reaches its edge.
            Bored(bore, 11, (front - 12, half, chamfer), (front - 3.5, half, chamfer), (front, half - 3.5, chamfer - 1.2)),
            Over(1), Over(-1),
        ]), Treatment.HeatedSteel);

        // Across, under the barrel.
        var low = -m.MuzzleRadius - 1;
        yield return new("brake bolts", Join([
            Bolt((back + 7, low), 3.4, -half - 2.5, half + 2.5), Bolt((back + 15.5, low), 3.4, -half - 2.5, half + 2.5),
        ]), Treatment.TreatedSteel);
    }

    private static double Half(CarbineLayout m) => Math.Max(m.MuzzleRadius + 6.5, 17.5);

    private static (double, double)[] Turned((double Z, double Y)[] outline, int side) => [.. outline.Select(p => (p.Z, side * p.Y))];

    private static IEnumerable<WearPlace> Wears(CarbineLayout m)
    {
        var half = Half(m);
        return
        [
            // It is put down and knocked on its lower edge in front, and carried with its left side against the body.
            CarbineWear.Knock("muzzle", At(m.Muzzle - 3, 1 - half, 3 - half), At(m.Muzzle - 3, 1 - half, half - 3), 20, 1),
            CarbineWear.Knock("brake edges", At(m.Muzzle - 40, half - 2, 2 - half), At(m.Muzzle, half - 2, 2 - half), 13, 0.7),
            CarbineWear.Knock("brake edges", At(m.Muzzle - 14, half - 2, half - 2), At(m.Muzzle, half - 2, half - 2), 12, 0.5),
            CarbineWear.Gas("muzzle", At(m.Muzzle - 34, 0), At(m.Muzzle, 0), 84, 1),
        ];
    }
}
