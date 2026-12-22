using System.Numerics;

namespace Gametest.Generators.Tests;

/// <summary>
/// A part for each slot that only the tests know of, made with what anyone outside the library has: the layout and the
/// generators. They are as unlike the standard's as a joint allows: the stock and the handguard do without the spine,
/// the sight stands on a rail with all its teeth, and the barrel goes almost all the way through the muzzle.
/// </summary>
internal static class CarbinePlainParts
{
    public static readonly CarbinePart Stock = new(
        "test stock",
        CarbineSlot.Stock,
        m => [new("test stock", Bar(
            (-6, -0.3 * m.Height, m.Top - 2, 15), (-70, -m.Top + 1, m.Top - 2, 16), (-m.Stock, -m.Top - 38, m.Top - 1, 17)), TargetSurface.Polymer)],
        m => [Place("test cheek", WearCause.Hands, (-m.Stock + 40, m.Top - 2, 0), (-m.Stock + 90, m.Top - 2, 0), 25)]);

    public static readonly CarbinePart Handguard = new(
        "test handguard",
        CarbineSlot.Handguard,
        m =>
        {
            var (from, to) = (m.Receiver + 4, m.Receiver + 0.5 * m.Barrel);
            var top = m.Top - 1;
            return [new("test handguard", Bar((from, m.GuardUnderside(from), top, 22), (to, m.GuardUnderside(to), top - 2, 20)), TargetSurface.Polymer)];
        },
        m =>
        {
            var (x, y) = (m.Measures.SupportHand.X, m.Measures.SupportHand.Y);
            return [Place("test hand", WearCause.Hands, (x - 30, y - 5, 0), (x + 30, y - 5, 0), 20)];
        });

    public static readonly CarbinePart Sight = new(
        "test sight",
        CarbineSlot.Sight,
        m =>
        {
            var (middle, axis) = (m.Receiver / 2, m.SightAxis);
            return
            [
                new("test sight foot", Box(new(middle - 20, middle + 20, m.Top + 2, axis - 14, 12)), TargetSurface.Steel),
                new("test sight frame", CarbineForm.Combined([
                    new("left", Box(new(middle - 15, middle + 15, axis - 16, axis + 17, -20, -16))),
                    new("right", Box(new(middle - 15, middle + 15, axis - 16, axis + 17, 16, 20))),
                    new("roof", Box(new(middle - 14, middle + 14, axis + 14, axis + 16, 17))),
                    new("floor", Box(new(middle - 14, middle + 14, axis - 15, axis - 12, 17))),
                ]), TargetSurface.Polymer),
                new("test sight glass", Box(new(middle - 3, middle + 3, axis - 13, axis + 15, 17)), TargetSurface.Glass),
            ];
        },
        m => [Place("test sight", WearCause.Edges, (m.Receiver / 2 + 15, m.SightAxis + 16, -18), (m.Receiver / 2 + 15, m.SightAxis + 16, 18), 12)]);

    public static readonly CarbinePart Muzzle = new(
        "test muzzle",
        CarbineSlot.Muzzle,
        m =>
        {
            var radius = (float)((m.BarrelRadius + 2) / 1000);
            return [new("test muzzle", Lathe.Turn([((float)((m.Muzzle - 27) / 1000), radius), ((float)(m.Muzzle / 1000), radius)], 12, 0.0045f), TargetSurface.Steel)];
        },
        m => [Place("test muzzle", WearCause.PowderGas, (m.Muzzle - 15, 0, 0), (m.Muzzle, 0, 0), 60)])
    {
        BarrelBehindMuzzle = 21,
    };

    public static readonly CarbinePart[] All = [Stock, Handguard, Sight, Muzzle];

    /// <summary>A box as a mesh.</summary>
    public static Mesh Box(CarbineBox box) => Bar(box.Left, box.Right, (box.Back, box.Low, box.High), (box.Front, box.Low, box.High));

    public static WearPlace Place(
        string name, WearCause cause, (double X, double Y, double Z) from, (double X, double Y, double Z) to, double radius) =>
        new(name, cause, Metres(from), Metres(to), (float)(radius / 1000), 1f);

    private static Mesh Bar(params (double X, double Low, double High, double Half)[] sections) =>
        Loft.Between([.. sections.Select(s => Frame(s.X, s.Low, s.High, -s.Half, s.Half))], 30f);

    private static Mesh Bar(double left, double right, params (double X, double Low, double High)[] sections) =>
        Loft.Between([.. sections.Select(s => Frame(s.X, s.Low, s.High, left, right))], 30f);

    private static Frame Frame(double x, double low, double high, double left, double right)
    {
        static float M(double millimetres) => (float)(millimetres / 1000);
        return new Frame(Metres((x, 0, 0)), Vector3.UnitZ, Vector3.UnitY, [(M(left), M(low)), (M(right), M(low)), (M(right), M(high)), (M(left), M(high))]);
    }

    private static Vector3 Metres((double X, double Y, double Z) p) => new((float)(p.X / 1000), (float)(p.Y / 1000), (float)(p.Z / 1000));
}
