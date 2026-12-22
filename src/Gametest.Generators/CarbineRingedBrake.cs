using static Gametest.Generators.CarbineShapes;

namespace Gametest.Generators;

/// <summary>A round muzzle brake: rings with open air between them, which let the gas out to the sides.</summary>
internal static class CarbineRingedBrake
{
    private const double Length = 54;

    /// <summary>The library's entry.</summary>
    public static CarbinePart Part { get; } = new("ringed brake", CarbineSlot.Muzzle, Build, Wears) { BarrelBehindMuzzle = Length - 10 };

    private static IEnumerable<TargetPart> Build(CarbineLayout m) => [new("muzzle brake", MuzzleBrake(m), TargetSurface.Steel)];

    private static IEnumerable<WearPlace> Wears(CarbineLayout m) =>
    [
        CarbineWear.Knock("muzzle", At(m.Muzzle - 4, 0), At(m.Muzzle, 0), 26, 0.8),
        CarbineWear.Gas("muzzle", At(m.Muzzle - 24, 0), At(m.Muzzle, 0), 78, 1),
    ];

    /// <summary>
    /// A collar on the barrel, a baffle and a front ring, held together above and below. The bore goes through them all,
    /// back to the barrel's end in the collar.
    /// </summary>
    private static Mesh MuzzleBrake(CarbineLayout m)
    {
        const double strap = 5.5;
        var back = m.Muzzle - Length;
        var radius = Math.Max(m.BarrelRadius + 3.2, 13);
        Mesh Tube(int sides, params (double X, double Radius)[] profile) =>
            Lathe.Turn([.. profile.Select(p => (M(p.X), M(p.Radius)))], sides, M(4.5));
        // The straps' corners lie just inside the round body.
        var outside = Math.Sqrt(radius * radius - strap * strap) - HairsBreadth;
        Mesh Strap(int side)
        {
            (double, double)[] outline =
                [(strap - 0.5, side * (radius - 5)), (strap, side * outside), (-strap, side * outside), (0.5 - strap, side * (radius - 5))];
            return Bar((back + 12, outline), (m.Muzzle - 3, outline));
        }

        return Join([
            Tube(12, (back, radius - 2.5), (back + 16, radius)), Tube(8, (back + 28, radius - 0.4), (back + 34, radius - 0.4)),
            Tube(12, (m.Muzzle - 8, radius), (m.Muzzle - 1.5, radius), (m.Muzzle, radius - 1.5)), Strap(1), Strap(-1),
        ]);
    }
}
