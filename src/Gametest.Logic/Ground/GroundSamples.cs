namespace Gametest.Logic;

/// <summary>
/// The small world's ground heights sampled as a square grid, for the client to draw. Pure arithmetic on a
/// <see cref="Ground"/>, which is read-only, so the rows are computed in parallel.
/// </summary>
public static class GroundSamples
{
    /// <summary>The grid spacings in centimetres: 1 m, 1.5 m and 2.3 m.</summary>
    public static readonly IReadOnlyList<int> Spacings = [100, 150, 230];

    private const int WorldSizeCm = 2 * CoarseMap.HalfSizeCm;

    /// <summary>The number of samples along one side of the grid: the world's width over the spacing, plus one.</summary>
    public static int SizeFor(int spacingCm)
    {
        RequireKnown(spacingCm);
        return (WorldSizeCm / spacingCm) + 1;
    }

    /// <summary>
    /// The ground's height in centimetres at every grid point, row-major: z rows from −200 000 up, x columns from
    /// −200 000 up, so the sample at row j, column i is at (−200 000 + i·spacing, −200 000 + j·spacing).
    /// </summary>
    public static int[] HeightsCm(Ground ground, int spacingCm)
    {
        ArgumentNullException.ThrowIfNull(ground);
        var size = SizeFor(spacingCm);
        var heights = new int[size * size];
        Parallel.For(0, size, j =>
        {
            var zCm = -CoarseMap.HalfSizeCm + (j * spacingCm);
            var row = j * size;
            for (var i = 0; i < size; i++)
            {
                heights[row + i] = ground.HeightCm(-CoarseMap.HalfSizeCm + (i * spacingCm), zCm);
            }
        });
        return heights;
    }

    private static void RequireKnown(int spacingCm)
    {
        if (!Spacings.Contains(spacingCm))
        {
            throw new ArgumentOutOfRangeException(nameof(spacingCm), spacingCm, "The spacing must be 100, 150 or 230 cm.");
        }
    }
}
