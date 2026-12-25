namespace Gametest.Generators;

/// <summary>
/// Where the highland place's ground stands in its own way for a low sun: a map of how much of the sun each point sees, worked out for one hour at a time from the ground's
/// heights. Half a second's work the first time, and some hundredths for each hour. In the match it is all of the rules' small world, more coarsely (<see cref="LandGround"/>).
/// </summary>
public sealed class HighlandShade
{
    /// <summary>Points along each side.</summary>
    public const int Size = 512;

    /// <summary>Half the side, in metres; what is farther off is always in the sun.</summary>
    public const double HalfMetres = 320;


    // The sun's own breadth, and what the air spreads: from quite dark to quite light, as the tangent of an angle.
    internal const double Soft = 0.028;

    // A sun so high throws no shadow that is not the side's own.
    private const double SteepestSun = 0.9;

    private readonly float[] heights;
    private readonly double metres;

    // From where on the way to the sun it looks, and how far.
    private readonly double from;
    private readonly double to;

    // Between these, as shares of the map's half, it goes over into what is always light.
    private readonly (double From, double To) fades;

    /// <summary>The ground's heights in metres, row by row from the south-west.</summary>
    public ReadOnlySpan<float> Heights => heights;

    /// <summary>Reads the ground's heights.</summary>
    public HighlandShade(HighlandGround ground, CancellationToken given = default)
    {
        ArgumentNullException.ThrowIfNull(ground);
        (Points, metres, heights) = (Size, 2 * HalfMetres / Size, new float[Size * Size]);
        (from, to, fades) = (1.6, 190, (0.8, 0.98));
        Parallel.For(0, Size, new ParallelOptions { CancellationToken = given }, row =>
        {
            for (var column = 0; column < Size; column++)
            {
                heights[(row * Size) + column] = (float)ground.Height(((column + 0.5) * metres) - HalfMetres, ((row + 0.5) * metres) - HalfMetres);
            }
        });
    }

    /// <summary>The same for heights that are there already.</summary>
    /// <param name="heights">In metres, row by row from the south-west, as many rows as there are in each.</param>
    /// <param name="metres">From one to the next.</param>
    public HighlandShade(float[] heights, double metres)
    {
        ArgumentNullException.ThrowIfNull(heights);
        Points = (int)Math.Round(Math.Sqrt(heights.Length));
        (this.heights, this.metres) = (heights, metres);
        (from, to, fades) = (1.1 * metres, 0.75 * metres * Points, (0.985, 1));
    }

    /// <summary>Points along each side of this one.</summary>
    public int Points { get; }

    /// <summary>One byte a point, row by row from the south-west: 255 in the sun and 0 in the shadow.</summary>
    /// <param name="east">The way to the sun: x, up and z, of length one.</param>
    /// <param name="up">See <paramref name="east"/>.</param>
    /// <param name="north">See <paramref name="east"/>.</param>
    public byte[] Towards(double east, double up, double north)
    {
        var shade = new byte[Points * Points];
        var level = Math.Sqrt((east * east) + (north * north));
        if (level < 1e-6 || up / level > SteepestSun)
        {
            Array.Fill(shade, (byte)255);
            return shade;
        }

        var (wayX, wayZ, rises) = (east / level, north / level, up / level);
        Parallel.For(0, Points, row =>
        {
            for (var column = 0; column < Points; column++)
            {
                var here = heights[(row * Points) + column];
                var clear = 1.0;
                // Farther and farther between the looks: a hill far off is a large one, or it would not be seen.
                for (var far = from; far < to && clear > 0; far *= 1.22)
                {
                    var (x, z) = (column + (wayX * far / metres), row + (wayZ * far / metres));
                    if (x < 0 || z < 0 || x >= Points - 1 || z >= Points - 1)
                    {
                        break;
                    }

                    clear = Math.Min(clear, 0.5 + ((rises - ((At(x, z) - here - 0.05) / far)) / Soft));
                }

                // Out at the map's end it goes over into what is always light.
                var end = Math.Max(Math.Abs(column - (Points / 2)), Math.Abs(row - (Points / 2))) / (Points / 2.0);
                clear = Math.Clamp(clear, 0, 1);
                shade[(row * Points) + column] = (byte)Math.Round(255 * (clear + ((1 - clear) * HighlandGround.Smooth(fades.From, fades.To, end))));
            }
        });
        return shade;
    }

    private double At(double x, double z)
    {
        var (i, k) = ((int)x, (int)z);
        var (s, t) = (x - i, z - k);
        var at = (k * Points) + i;
        return (((heights[at] * (1 - s)) + (heights[at + 1] * s)) * (1 - t)) + (((heights[at + Points] * (1 - s)) + (heights[at + Points + 1] * s)) * t);
    }
}
