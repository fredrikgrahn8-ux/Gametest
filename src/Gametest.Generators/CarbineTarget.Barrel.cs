namespace Gametest.Generators;

/// <content>The barrel, the gas block, the muzzle brake, and the handguard round them.</content>
public static partial class CarbineTarget
{
    // How far the gas block reaches ahead of the handguard, and the brake's length.
    private const double GasBlock = 27;
    private const double Brake = 54;

    private static IEnumerable<TargetPart> Barrel(Layout m)
    {
        var (r, d, front) = (m.Receiver, m.BarrelRadius, m.GuardFront);
        var end = m.Muzzle - Brake;
        yield return new("barrel", Round(Axis.X, default, 14,
            (r - 6, d + 4.2), (r + 34, d + 5), (r + 46, d), (front + GasBlock - 2, d),
            (front + GasBlock + 2, d - 1.6), (end + 6, d - 1.6)), TargetSurface.Steel);

        var tube = d + 6;
        yield return new("gas block", Join([
            Along(1, 1,
                new(front + 3, -d - 4, tube + 5, d + 3.5, 5, 6), new(front + 17, -d - 4, tube + 5, d + 3.5, 5, 6),
                new(front + GasBlock, -d - 2.5, d + 2.5, d + 2, 4.5, 5)),
            Round(Axis.X, (0, tube, 0), 6, (r - 4, 3), (front + 8, 3)),
        ]), TargetSurface.Steel);

        yield return new("muzzle brake", MuzzleBrake(m, end), TargetSurface.Steel);
        yield return new("handguard", Handguard(m), TargetSurface.Polymer);
    }

    /// <summary>A collar on the barrel, two baffles and a front ring with the bore in it, held together above and below.</summary>
    private static Mesh MuzzleBrake(Layout m, double back)
    {
        var radius = Math.Max(m.BarrelRadius + 3.2, 13);
        var ring = Lathe.Turn(
            [(M(m.Muzzle - 8), M(radius)), (M(m.Muzzle - 1.5), M(radius)), (M(m.Muzzle), M(radius - 1.5))], 14, M(4.5));
        Mesh Strap(int side)
        {
            (double, double)[] outline =
                [(5, side * (radius - 4)), (5.5, side * (radius + 0.4)), (-5.5, side * (radius + 0.4)), (-5, side * (radius - 4))];
            return Bar((back + 12, outline), (m.Muzzle - 3, outline));
        }

        Mesh Baffle(double x) => Round(Axis.X, default, 12, (x, radius - 0.4), (x + 4, radius - 0.4));
        return Join([
            Round(Axis.X, default, 12, (back, radius - 2.5), (back + 16, radius)),
            ring, Strap(1), Strap(-1), Baffle(back + 25), Baffle(back + 36),
        ]);
    }

    /// <summary>The handguard's outside at x: an octagon, held as its top, bottom, half width and corner cut.</summary>
    private readonly record struct Octagon(double Top, double Bottom, double Half, double Cut)
    {
        public Octagon Grown(double by) => new(Top + by, Bottom - by, Half + by, Cut + 0.59 * by);

        public (double, double)[] Outline() =>
        [
            (Half, Bottom + Cut), (Half, Top - Cut), (Half - Cut, Top), (Cut - Half, Top),
            (-Half, Top - Cut), (-Half, Bottom + Cut), (Cut - Half, Bottom), (Half - Cut, Bottom),
        ];
    }

    /// <summary>
    /// A cage: rails along the barrel between two collars, with a slot along each side through which the barrel is seen.
    /// The underside passes the support hand's point.
    /// </summary>
    private static Mesh Handguard(Layout m)
    {
        const double wall = 4.5;
        var (back, front) = (m.GuardBack, m.GuardFront);
        var hold = m.Receiver + 0.3 * m.Barrel;
        // It narrows to the front, but never so much that the gas tube comes out through its top.
        var (topBack, topFront) = (m.Top - 1, Math.Max(m.Top - 7, m.BarrelRadius + 11));
        Octagon At(double x)
        {
            var along = (x - back) / (front - back);
            return new(
                topBack + (topFront - topBack) * along,
                -m.BarrelRadius - 20 + 0.018 * (x - hold),
                23.5 - 4 * along,
                11);
        }

        var pieces = new List<Mesh>();
        void Rail(double inset, Func<Octagon, (double, double)[]> section) => pieces.Add(Bar(
            (back + inset, section(At(back + inset))), (front - inset, section(At(front - inset)))));

        // The slots' upper and lower edges.
        static double High(Octagon o) => 0.5 * (o.Top - o.Cut);
        static double Low(Octagon o) => 0.6 * (o.Bottom + o.Cut);
        Rail(6, o => [(o.Half, o.Top - o.Cut), (o.Half - o.Cut, o.Top), (o.Cut - o.Half, o.Top), (-o.Half, o.Top - o.Cut)]);
        Rail(6, o => [(-o.Half, o.Bottom + o.Cut), (o.Cut - o.Half, o.Bottom), (o.Half - o.Cut, o.Bottom), (o.Half, o.Bottom + o.Cut)]);
        foreach (var side in new[] { 1, -1 })
        {
            // Their outer faces lie a hair inside the others', so that no two share an edge.
            Rail(7, o =>
            [
                (side * (o.Half - 0.25), High(o)), (side * (o.Half - 0.25), o.Top - o.Cut + 0.2),
                (side * (o.Half - wall), o.Top - o.Cut + 1), (side * (o.Half - wall), High(o)),
            ]);
            Rail(7, o =>
            [
                (side * (o.Half - 0.25), Low(o)), (side * (o.Half - 0.25), o.Bottom + o.Cut - 0.2),
                (side * (o.Half - wall), o.Bottom + o.Cut - 1), (side * (o.Half - wall), Low(o)),
            ]);
        }

        pieces.Add(Bar(
            (back, At(back).Grown(-0.7).Outline()), (back + 1.7, At(back + 1.7).Grown(1).Outline()),
            (back + 15, At(back + 15).Grown(1).Outline())));
        pieces.Add(Bar(
            (front - 13, At(front - 13).Grown(0.8).Outline()), (front - 3, At(front - 3).Grown(0.8).Outline()),
            (front, At(front).Grown(-2.2).Outline())));

        // Webs inside the rails part each slot.
        for (var i = 1; i <= 2; i++)
        {
            var x = back + 14 + (front - back - 27) * i / 3;
            var o = At(x);
            pieces.Add(Along(0, 0,
                new(x - 4, Low(o) - 5, High(o) + 5, o.Half - 1.6, 0, 0), new(x + 4, Low(o) - 5, High(o) + 5, o.Half - 1.6, 0, 0)));
        }

        return Join(pieces);
    }
}
