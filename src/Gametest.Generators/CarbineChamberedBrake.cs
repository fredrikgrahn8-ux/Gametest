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

    // Where a strap's outer corners are, in degrees round the bore.
    private static readonly int[] Around = [45, 72, 108, 135];

    /// <summary>The library's entry.</summary>
    public static CarbinePart Part { get; } = CarbinePart.Muzzle("muzzle-chambers", "chambered brake", Build, Wears, Length - 13);

    private static double Radius(CarbineLayout m) => Math.Max(m.MuzzleRadius + 4.5, 13);

    private static IEnumerable<TargetPart> Build(CarbineLayout m)
    {
        var (front, r) = (m.Muzzle, Radius(m));
        var (back, collar) = (front - Length, front - 43);

        // The strap follows the round body, a hair inside it.
        (double, double)[] Strap(int side) => [(0.7 * r, side * 0.5 * r), .. Around.Select(degrees =>
        {
            var (sin, cos) = Math.SinCos(degrees * Math.PI / 180);
            return ((r - HairsBreadth) * cos, side * (r - HairsBreadth) * sin);
        }), (-0.7 * r, side * 0.5 * r)];

        // A wall on one side: from beside the bore out to the body's side, and back as it goes.
        Mesh Wall(double x, int side)
        {
            const double thick = 3.4;
            var (inner, outer, slant) = (Bore + 0.8, 0.8 * r, 0.62 * (0.8 * r - Bore));
            (float, float)[] seen =
                [.. new[] { (x, inner), (x + thick, inner), (x + thick - slant, outer), (x - slant, outer) }.Select(p => (M(p.Item1), M(side * p.Item2)))];
            return Loft.Between([.. new[] { -0.58 * r, 0.58 * r }.Select(y => new Frame(At(0, y), Vector3.UnitX, Vector3.UnitZ, seen))], Crease);
        }

        yield return new("muzzle brake", Join([
            Tube(Sides, Bore, (back, r - 3), (back + 3, r), (collar, r)), Tube(Sides, Bore, (front - 7.5, r), (front - 1.8, r), (front, r - 1.8)),
            .. new[] { front - 29, front - 16.5 }.SelectMany(x => new[] { Wall(x, 1), Wall(x, -1) }),
            Bar((collar - 2, Strap(1)), (front - 5, Strap(1))), Bar((collar - 2, Strap(-1)), (front - 5, Strap(-1))),
        ]), Treatment.HeatedSteel);
    }

    private static IEnumerable<WearPlace> Wears(CarbineLayout m) =>
    [
        CarbineWear.Knock("muzzle", At(m.Muzzle - 3, -Radius(m) + 1), At(m.Muzzle - 3, 2), 20, 0.9),
        CarbineWear.Gas("muzzle", At(m.Muzzle - 32, 0), At(m.Muzzle, 0), 76, 1),
    ];
}
