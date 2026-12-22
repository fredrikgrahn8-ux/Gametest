namespace Gametest.Generators;

/// <summary>
/// The way that one walks in the highland place: from behind the rise in the south-south-east, over it, and down to the silo's hatch. In metres
/// from the middle of the ground under the silo; x runs east and z north. It is the same for every seed: the ground follows the path, and
/// not the other way round.
/// </summary>
public static class HighlandPath
{
    /// <summary>How far along the path one stands on the top of the rise, 0 to 1.</summary>
    public const double TopOfRise = 0.3;

    // The way to where one comes from, by its sine and cosine: 160 degrees from north towards east.
    internal const double FromEast = 0.3420201433;
    internal const double FromNorth = -0.9396926208;

    // Four points that a curve is drawn between.
    private static readonly (double X, double Z)[] Points = [(18.5, -45), (10.5, -27.5), (-1, -16), (-1.15, -3.3)];

    /// <summary>The place at this share of the path: 0 behind the rise, 1 before the hatch.</summary>
    public static (double X, double Z) At(double share) => Between(Points, share);

    /// <summary>How far a point is from the path, in metres, near enough.</summary>
    public static double From(double x, double z)
    {
        var least = double.PositiveInfinity;
        for (var i = 0; i <= 200; i++)
        {
            var (px, pz) = At(i / 200.0);
            least = Math.Min(least, ((x - px) * (x - px)) + ((z - pz) * (z - pz)));
        }

        return Math.Sqrt(least);
    }

    /// <summary>The place at this share of the curve that four points draw.</summary>
    internal static (double X, double Z) Between((double X, double Z)[] points, double share)
    {
        var t = Math.Clamp(share, 0, 1);
        var s = 1 - t;
        var (a, b, c, d) = (s * s * s, 3 * s * s * t, 3 * s * t * t, t * t * t);
        return (
            (a * points[0].X) + (b * points[1].X) + (c * points[2].X) + (d * points[3].X),
            (a * points[0].Z) + (b * points[1].Z) + (c * points[2].Z) + (d * points[3].Z));
    }
}
