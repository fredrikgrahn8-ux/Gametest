namespace Gametest.Generators;

/// <summary>
/// The way that the vehicles took to the silo in the highland place, long ago and seldom since: over the rise's shoulder, down through the hollow and past
/// the hatch. Two wheel tracks. In metres, and the same for every seed, as <see cref="HighlandPath"/>.
/// </summary>
public static class HighlandTracks
{
    /// <summary>Half the distance between the two wheels' middles.</summary>
    public const double HalfGauge = 0.98;

    /// <summary>Half the breadth of a wheel's track.</summary>
    public const double HalfWheel = 0.21;

    private const int Steps = 400;

    private static readonly (double X, double Z)[] Points = [(27, -60), (17.5, -31), (10, -7.2), (-9.5, -7.6)];

    private static readonly (double X, double Z)[] Line = [.. Enumerable.Range(0, Steps + 1).Select(i => HighlandPath.Between(Points, i / (double)Steps))];

    /// <summary>Points along the middle between the wheels, some twenty centimetres apart.</summary>
    public static IReadOnlyList<(double X, double Z)> Along => Line;

    /// <summary>How far a point is from the middle between the wheels, and how far along the way it is, 0 to 1.</summary>
    public static (double Away, double Share) From(double x, double z)
    {
        var (least, share) = (double.PositiveInfinity, 0.0);
        for (var i = 0; i < Steps; i++)
        {
            var (a, b) = (Line[i], Line[i + 1]);
            var (dx, dz) = (b.X - a.X, b.Z - a.Z);
            var t = Math.Clamp((((x - a.X) * dx) + ((z - a.Z) * dz)) / ((dx * dx) + (dz * dz)), 0, 1);
            var (ox, oz) = (x - a.X - (t * dx), z - a.Z - (t * dz));
            var away = (ox * ox) + (oz * oz);
            if (away < least)
            {
                (least, share) = (away, (i + t) / Steps);
            }
        }

        return (Math.Sqrt(least), share);
    }
}
