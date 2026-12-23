using System.Numerics;
using static Gametest.Generators.CarbineShapes;

namespace Gametest.Generators;

/// <summary>
/// A long brake of three chambers that are open to both sides. The walls between them slant back from the bore, and turn the gas out and
/// rearwards, which pulls the weapon forward against its kick. A strap above and one below hold collar, walls and front together.
/// </summary>
internal static class CarbineChamberedBrake
{
    private const double Length = 59;
    private const double Bore = 4.2;
    private const int Sides = 16;

    // Ahead of the muzzle's end: where the barrel ends in the collar, where that ends, where each wall begins beside the bore, and how thick the front is.
    private const double BarrelEnd = 46;
    private const double Collar = 43;
    private const double RearWall = 27.5;
    private const double FrontWall = 15;
    private const double Front = 7.5;

    // Where a strap's outer corners are, in degrees round the bore.
    private static readonly int[] Around = [58, 80, 100, 122];

    /// <summary>The library's entry.</summary>
    public static CarbinePart Part { get; } = CarbinePart.Muzzle("muzzle-chambers", "chambered brake", Build, Wears, BarrelEnd);

    private static double Radius(CarbineLayout m) => Math.Max(m.MuzzleRadius + 6, 14.5);

    private static IEnumerable<TargetPart> Build(CarbineLayout m)
    {
        var (front, r) = (m.Muzzle, Radius(m));
        var (back, collar) = (front - Length, front - Collar);

        // The strap follows the round body, a hair inside it. It is so narrow that the walls are seen beside it, also from above.
        (double, double)[] Strap(int side) => [(0.52 * r, side * 0.5 * r), .. Around.Select(degrees =>
        {
            var (sin, cos) = Math.SinCos(degrees * Math.PI / 180);
            return ((r - HairsBreadth) * cos, side * (r - HairsBreadth) * sin);
        }), (-0.52 * r, side * 0.5 * r)];

        // A wall on one side: from beside the bore out to the body's side, and back as it goes.
        Mesh Wall(double x, int side)
        {
            const double thick = 2.8;
            var (inner, outer, slant) = (Bore + 0.8, 0.8 * r, 0.95 * (0.8 * r - Bore - 0.8));
            (float, float)[] seen =
                [.. new[] { (x, inner), (x + thick, inner), (x + thick - slant, outer), (x - slant, outer) }.Select(p => (M(p.Item1), M(side * p.Item2)))];
            return Loft.Between([.. new[] { -0.58 * r, 0.58 * r }.Select(y => new Frame(At(0, y), Vector3.UnitX, Vector3.UnitZ, seen))], Crease);
        }

        yield return new("muzzle brake", Join([
            Tube(Sides, Bore, (back, r - 3), (back + 3, r), (collar, r)), Tube(Sides, Bore, (front - Front, r), (front - 1.8, r), (front, r - 1.8)),
            .. new[] { front - RearWall, front - FrontWall }.SelectMany(x => new[] { Wall(x, 1), Wall(x, -1) }),
            Bar((collar - 2, Strap(1)), (front - 5, Strap(1))), Bar((collar - 2, Strap(-1)), (front - 5, Strap(-1))),
        ]), Treatment.HeatedSteel);
    }

    private static IEnumerable<WearPlace> Wears(CarbineLayout m) =>
    [
        CarbineWear.Knock("muzzle", At(m.Muzzle - 3, -Radius(m) + 1), At(m.Muzzle - 3, 2), 20, 0.9),
        CarbineWear.Gas("muzzle", At(m.Muzzle - 32, 0), At(m.Muzzle, 0), 76, 1),
    ];
}
