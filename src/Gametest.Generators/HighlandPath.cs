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
    public static (double X, double Z) At(double share)
    {
        var t = Math.Clamp(share, 0, 1);
        var s = 1 - t;
        var (a, b, c, d) = (s * s * s, 3 * s * s * t, 3 * s * t * t, t * t * t);
        return (
            (a * Points[0].X) + (b * Points[1].X) + (c * Points[2].X) + (d * Points[3].X),
            (a * Points[0].Z) + (b * Points[1].Z) + (c * Points[2].Z) + (d * Points[3].Z));
    }
}
