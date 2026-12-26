namespace Gametest.Generators;

/// <summary>
/// How much of a low sun is left at a place in the match, past what stands in its way so far off that the sun's shadow map does not have it. The sun itself is weakened by that, and with it everything that is not
/// the ground: people, houses, stones and buoys go into the evening together, and as softly as the ground that they stand on (<see cref="HighlandShade"/> has the same arithmetic).
/// </summary>
/// <param name="land">The rules' ground.</param>
public sealed class LandHorizon(LandGround land)
{
    /// <summary>From here on it counts, little by little, so that nothing jumps when one walks away from a hill.</summary>
    public const double NearMetres = 60;

    /// <summary>And from here on fully. So far off the ground still casts its shadows in the shadow map, as sharp as they are close by (<c>client/materials/land_terrain.gdshaderinc</c>).</summary>
    public const double FarMetres = 100;

    // Farther and farther between the looks, as a hill far off is a large one.
    private const double Farther = 1.08;

    /// <summary>
    /// How much the rules' ground leaves of the sun at a place, 0 to 1. The mountains beyond it do not count, as they do not for the ground either: a person is to be lit as what they stand on.
    /// </summary>
    /// <param name="x">The place, in the coordinates that the ground is drawn in.</param>
    /// <param name="z">See <paramref name="x"/>.</param>
    /// <param name="east">The way to the sun: x, up and z, of length one.</param>
    /// <param name="up">See <paramref name="east"/>.</param>
    /// <param name="north">See <paramref name="east"/>.</param>
    public double Leave(double x, double z, double east, double up, double north)
    {
        var level = Math.Sqrt((east * east) + (north * north));
        if (level < 1e-6)
        {
            return 1;
        }

        var (wayX, wayZ, rises) = (east / level, north / level, up / level);
        var here = land.Drawn(x, z).Height + 0.05;
        var left = 1.0;
        var end = land.Half - (land.Step / 2);
        for (var far = NearMetres; left > 0; far *= Farther)
        {
            var (atX, atZ) = (x + (wayX * far), z + (wayZ * far));
            if (Math.Max(Math.Abs(atX - land.Middle), Math.Abs(atZ - land.Middle)) > end)
            {
                break;
            }

            var clear = Math.Clamp(0.5 + ((rises - ((land.Drawn(atX, atZ).Height - here) / far)) / HighlandShade.Soft), 0, 1);
            left = Math.Min(left, clear + ((1 - clear) * (1 - HighlandGround.Smooth(NearMetres, FarMetres, far))));
        }

        return left;
    }
}
