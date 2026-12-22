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
        foreach (var part in Handguard(m))
        {
            yield return part;
        }
    }

    /// <summary>
    /// A collar on the barrel, a baffle and a front ring, held together above and below. The bore goes through them all,
    /// back to the barrel's end in the collar.
    /// </summary>
    private static Mesh MuzzleBrake(Layout m, double back)
    {
        const int sides = 12;
        const double strap = 5.5;
        var radius = Math.Max(m.BarrelRadius + 3.2, 13);
        Mesh Tube(params (double X, double Radius)[] profile) =>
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
            Tube((back, radius - 2.5), (back + 16, radius)), Tube((back + 28, radius - 0.4), (back + 34, radius - 0.4)),
            Tube((m.Muzzle - 8, radius), (m.Muzzle - 1.5, radius), (m.Muzzle, radius - 1.5)), Strap(1), Strap(-1),
        ]);
    }

    /// <summary>
    /// Two shells with the barrel in the slot between them, held together by three bands. The middle band is nearer the
    /// receiver, so that the long opening is where the hand is; the front one is deeper, and stops the hand. The lower
    /// shell's underside passes the support hand's point.
    /// </summary>
    private static IEnumerable<TargetPart> Handguard(Layout m)
    {
        const double foot = 17.5;
        var (back, front) = (m.GuardBack, m.GuardFront);
        // The air between the barrel and each shell.
        var slot = m.BarrelRadius + 3;
        double Forward(double x) => (x - back) / (front - back);
        double Wide(double x) => 23.5 - 1.5 * Forward(x);
        double Over(double x) => m.Top - 1 + (Math.Max(m.Top - 6, slot + 9) - (m.Top - 1)) * Forward(x);
        Section Upper(double x) => new(
            x, slot, Over(x), HalfBottom: Wide(x), HalfTop: foot, RadiusTop: Math.Min(9, 0.75 * (Over(x) - slot)), RadiusBottom: 0);
        Section Lower(double x) => new(
            x, m.GuardUnderside(x), -slot, HalfBottom: foot, HalfTop: Wide(x), RadiusTop: 0, RadiusBottom: 9);
        yield return new("handguard top", Along(2, 0, Upper(back + 5), Upper(front - 5)), TargetSurface.Painted);

        Section Edge(double x, double less, double deeper) => new(
            x, m.GuardUnderside(x) - BandProud - deeper + less, Over(x) + BandProud - less, half: Wide(x) + BandProud - less,
            radiusTop: 10, radiusBottom: 10);
        Mesh Band(double from, double to, double deeper = 0) => Along(2, 2,
            Edge(from, 2, 0), Edge(from + 2 + 0.6 * deeper, 0, deeper), Edge(to - 2, 0, deeper), Edge(to, 2, deeper));
        var middle = back + 0.32 * (front - back);
        yield return new("handguard", Join([
            Along(0, 2, Lower(back + 5), Lower(front - 5)),
            Band(back, back + 17), Band(middle, middle + 12), Band(front - 18, front, deeper: 7),
        ]), TargetSurface.Polymer);
    }
}
