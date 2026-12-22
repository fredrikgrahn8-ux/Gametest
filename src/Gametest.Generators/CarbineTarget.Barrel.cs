namespace Gametest.Generators;

/// <content>The barrel, the gas block, the muzzle brake, and the handguard round them.</content>
public static partial class CarbineTarget
{
    // How far the gas block reaches ahead of the handguard, and the brake's length.
    private const double GasBlock = 24;
    private const double Brake = 54;

    // How far the bands that hold the carbine's halves together stand out from them.
    private const double BandProud = 2.4;

    private static IEnumerable<TargetPart> Barrel(Layout m)
    {
        var (r, d, front) = (m.Receiver, m.BarrelRadius, m.GuardFront);
        var end = m.Muzzle - Brake;
        yield return new("barrel", Round(Axis.X, default, 14,
            (r - 6, d + 2.2), (r + 40, d + 3), (r + 48, d), (end + 10, d)), TargetSurface.Steel);

        Section Block(double x, double less) => new(
            x, -d - 5 + less, d + 9 - 2 * less, half: d + 4 - less, radiusTop: 5, radiusBottom: 5);
        yield return new("gas block", Along(1, 1,
            Block(front - 1, 0), Block(front + GasBlock - 8, 0), Block(front + GasBlock, 2.5)), TargetSurface.Steel);

        yield return new("muzzle brake", MuzzleBrake(m, end), TargetSurface.Steel);
        yield return new("handguard", Handguard(m), TargetSurface.Polymer);
    }

    /// <summary>
    /// A collar on the barrel, a baffle and a front ring, held together above and below. The bore goes through them all,
    /// back to the barrel's end in the collar.
    /// </summary>
    private static Mesh MuzzleBrake(Layout m, double back)
    {
        const double strap = 5.5;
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

    /// <summary>
    /// A shell under the barrel, held to the spine over it by a band on the receiver's front and a block at the far end.
    /// Between shell and spine the barrel is seen all the way. The underside passes the support hand's point.
    /// </summary>
    private static Mesh Handguard(Layout m)
    {
        var (back, front) = (m.GuardBack, m.GuardFront);
        double Wide(double x) => 23.5 - 3 * (x - back) / (front - back);
        double Over(double x) => m.Top + (m.SpineFront - m.Top) * (x - back) / (front - back);
        Section Shell(double x) => new(
            x, m.GuardUnderside(x), -m.Slot, HalfBottom: 17, HalfTop: Wide(x), RadiusTop: 0, RadiusBottom: 9);
        Section Edge(double x, double less) => new(
            x, m.GuardUnderside(x) - BandProud + less, Over(x) + BandProud - 1 - less, half: Wide(x) + BandProud - less,
            radiusTop: 10, radiusBottom: 10);
        Mesh Band(double from, double to) => Along(2, 2, Edge(from, 2), Edge(from + 2, 0), Edge(to - 2, 0), Edge(to, 2));
        return Join([Along(0, 2, Shell(back + 5), Shell(front - 5)), Band(back, back + 18), Band(front - 26, front)]);
    }
}
