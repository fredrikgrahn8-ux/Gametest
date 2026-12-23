namespace Gametest.Generators;

/// <summary>
/// Where the highland place's ground stands in its own way for a low sun: a map of how much of the sun each point sees, worked out for one hour at a time from the ground's
/// heights. Half a second's work the first time, and some hundredths for each hour.
/// </summary>
public sealed class HighlandShade
{
    /// <summary>Points along each side.</summary>
    public const int Size = 512;

    /// <summary>Half the side, in metres; what is farther off is always in the sun.</summary>
    public const double HalfMetres = 320;

    private const double Metres = 2 * HalfMetres / Size;

    // The sun's own breadth, and what the air spreads: from quite dark to quite light, as the tangent of an angle.
    private const double Soft = 0.028;

    // A sun so high throws no shadow that is not the side's own.
    private const double SteepestSun = 0.9;

    private readonly float[] heights = new float[Size * Size];

    /// <summary>The ground's heights in metres, row by row from the south-west.</summary>
    public ReadOnlySpan<float> Heights => heights;

    /// <summary>Reads the ground's heights.</summary>
    public HighlandShade(HighlandGround ground, CancellationToken given = default)
    {
        ArgumentNullException.ThrowIfNull(ground);
        Parallel.For(0, Size, new ParallelOptions { CancellationToken = given }, row =>
        {
            for (var column = 0; column < Size; column++)
            {
                heights[(row * Size) + column] = (float)ground.Height(((column + 0.5) * Metres) - HalfMetres, ((row + 0.5) * Metres) - HalfMetres);
            }
        });
    }

    /// <summary>One byte a point, row by row from the south-west: 255 in the sun and 0 in the shadow.</summary>
    /// <param name="east">The way to the sun: x, up and z, of length one.</param>
    /// <param name="up">See <paramref name="east"/>.</param>
    /// <param name="north">See <paramref name="east"/>.</param>
    public byte[] Towards(double east, double up, double north)
    {
        var shade = new byte[Size * Size];
        var level = Math.Sqrt((east * east) + (north * north));
        if (level < 1e-6 || up / level > SteepestSun)
        {
            Array.Fill(shade, (byte)255);
            return shade;
        }

        var (wayX, wayZ, rises) = (east / level, north / level, up / level);
        Parallel.For(0, Size, row =>
        {
            for (var column = 0; column < Size; column++)
            {
                var here = heights[(row * Size) + column];
                var clear = 1.0;
                // Farther and farther between the looks: a hill far off is a large one, or it would not be seen.
                for (var far = 1.6; far < 190 && clear > 0; far *= 1.22)
                {
                    var (x, z) = (column + (wayX * far / Metres), row + (wayZ * far / Metres));
                    if (x < 0 || z < 0 || x >= Size - 1 || z >= Size - 1)
                    {
                        break;
                    }

                    clear = Math.Min(clear, 0.5 + ((rises - ((At(x, z) - here - 0.05) / far)) / Soft));
                }

                // Out at the map's end it goes over into what is always light.
                var end = Math.Max(Math.Abs(column - (Size / 2)), Math.Abs(row - (Size / 2))) / (Size / 2.0);
                clear = Math.Clamp(clear, 0, 1);
                shade[(row * Size) + column] = (byte)Math.Round(255 * (clear + ((1 - clear) * HighlandGround.Smooth(0.8, 0.98, end))));
            }
        });
        return shade;
    }

    private double At(double x, double z)
    {
        var (i, k) = ((int)x, (int)z);
        var (s, t) = (x - i, z - k);
        var at = (k * Size) + i;
        return (((heights[at] * (1 - s)) + (heights[at + 1] * s)) * (1 - t)) + (((heights[at + Size] * (1 - s)) + (heights[at + Size + 1] * s)) * t);
    }
}
