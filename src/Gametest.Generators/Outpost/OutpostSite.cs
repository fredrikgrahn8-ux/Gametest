namespace Gametest.Generators;

/// <summary>The outpost as a place on the match's ground: what grows and lies there of itself keeps out of what was built, poured and driven (<see cref="LandPlace"/>).</summary>
public static class OutpostSite
{
    /// <summary>So far from the town's middle, along x and along z, there is anything of it.</summary>
    public const double ReachMetres = HighlandMarks.HalfMetres;

    // Where people and crawlers go, tufts and pebbles may be, and nothing that is so large to the side: somebody has rolled it away.
    private const double ClearedMetres = 0.2;
    private const double WayHalf = 2.2;

    // Half of how far apart a crawler's tracks are, and half of how broad each is, with a little to spare.
    private const double Gauge = 1.05;
    private const double TrackHalf = 0.4;

    private static readonly (double X, double Z)[] Way = [.. OutpostPlan.Way.Select(p => (p.XCm / 100.0, p.ZCm / 100.0))];
    private static readonly (double X, double Z)[] PlateWay = [.. OutpostPlan.PlateWay.Select(p => (p.XCm / 100.0, p.ZCm / 100.0))];

    /// <summary>The place on a ground.</summary>
    /// <param name="chance">The ground's fields of chance.</param>
    /// <param name="middle">The town's middle on it, as it is drawn.</param>
    public static LandPlace On(HighlandField chance, (double X, double Z) middle) => new(middle, ReachMetres, (x, z) => Away(x - middle.X, z - middle.Z), new OutpostHappened(chance))
    {
        IsHard = (x, z) => IsPoured(x - middle.X, z - middle.Z),
    };

    /// <summary>How much room there is at a point for what comes of itself, in metres from the town's middle: how far it is from the nearest wall, pad or track.</summary>
    public static double Away(double x, double z)
    {
        var away = Math.Min(OutpostPlan.Solids.Min(s => s.On.From(100 * x, 100 * z)) / 100, -OutpostForm.WithinPad((float)x, (float)z));
        var way = Math.Min(OutpostHappened.From(Way, x, z), OutpostHappened.From(PlateWay, x, z));
        away = Math.Min(away, Math.Abs(way - Gauge) - TrackHalf);
        return way < WayHalf || OutpostPlan.Yard.From(100 * x, 100 * z) <= 0 || OutpostPlan.Stands.Any(s => Near(s, x, z)) ? Math.Min(away, ClearedMetres) : away;
    }

    /// <summary>Whether it is what was poured that one treads on there, and not earth.</summary>
    public static bool IsPoured(double x, double z) => OutpostForm.WithinPad((float)x, (float)z) > 0;

    // Before what one stands at there is nothing to stumble on.
    private static bool Near(OutpostStand stand, double x, double z) => Math.Max(Math.Abs(x - (stand.XCm / 100.0)), Math.Abs(z - (stand.ZCm / 100.0))) < OutpostPlan.ReachCm / 100.0;
}
