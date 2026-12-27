using Gametest.Logic.Places;

namespace Gametest.Generators;

/// <summary>
/// The fallen car as a place on the match's ground: grass and pebbles grow and lie between its things, and nothing that is so large that it is taken for cover, for a shot would go through it (<see cref="LandPlace"/>).
/// Nothing is seen to have happened to the ground round it.
/// </summary>
public static class CarSite
{
    /// <summary>So far from its middle, along x and along z, there is anything of it: a little past the edge of the place.</summary>
    public const double ReachMetres = 40;

    // Between the things there is room for what is small, and never for what is so large to the side.
    private const double ClearedMetres = 0.75;

    /// <summary>The place, where the rules have it and on the ground as it is drawn.</summary>
    public static LandPlace On() => new((Drawn(TheCar.Place.XCm), Drawn(TheCar.Place.ZCm)), ReachMetres, Away);

    // How far it is to the nearest of its things, in drawn metres: 0 or less in one.
    private static double Away(double x, double z)
    {
        var nearest = ClearedMetres;
        foreach (var thing in TheCar.Place.Things)
        {
            var on = thing.Solid.On;
            var (dx, dz) = (Math.Max(Drawn(on.MinXCm) - x, x - Drawn(on.MaxXCm)), Math.Max(Drawn(on.MinZCm) - z, z - Drawn(on.MaxZCm)));
            nearest = Math.Min(nearest, Math.Sqrt(Math.Pow(Math.Max(dx, 0), 2) + Math.Pow(Math.Max(dz, 0), 2)) + Math.Min(Math.Max(dx, dz), 0));
        }

        return nearest;
    }

    private static double Drawn(int cm) => (cm / 100.0) - LandWay.Shift;
}
