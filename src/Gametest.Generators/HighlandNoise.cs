namespace Gametest.Generators;

/// <summary>
/// Four fields of chance on a square that goes on without a seam where it repeats, for the shaders of the highland place: where the grass is thin,
/// where it is green, how the cloud lies. From a whole-number seed, and with the four rules of arithmetic only, so that every machine has the same.
/// </summary>
public static class HighlandNoise
{
    /// <summary>Points along each side.</summary>
    public const int Size = 256;

    // The largest lumps are a fourth of the side, and each finer sort is half as large and somewhat over half as strong.
    private const int CoarsestCells = 4;
    private const int Octaves = 6;
    private const double Weaker = 0.55;

    /// <summary>Four bytes a point, row by row; each channel reaches from 0 to 255.</summary>
    public static byte[] Texture(int seed)
    {
        var points = new byte[Size * Size * 4];
        Parallel.For(0, 4, channel =>
        {
            var values = new double[Size * Size];
            for (var i = 0; i < values.Length; i++)
            {
                values[i] = Sum(i % Size, i / Size, seed + (channel * 7919));
            }

            var (least, most) = (values.Min(), values.Max());
            for (var i = 0; i < values.Length; i++)
            {
                points[(4 * i) + channel] = (byte)Math.Round((values[i] - least) / (most - least) * 255);
            }
        });
        return points;
    }

    private static double Sum(int x, int y, int seed)
    {
        var (sum, strength) = (0.0, 1.0);
        for (int octave = 0, cells = CoarsestCells; octave < Octaves; octave++, cells *= 2, strength *= Weaker)
        {
            sum += strength * Smoothed(x, y, cells, seed + octave);
        }

        return sum;
    }

    /// <summary>A number of chance in each of so many cells along the side, and smooth between them.</summary>
    private static double Smoothed(int x, int y, int cells, int seed)
    {
        var wide = Size / cells;
        var (column, row) = (x / wide, y / wide);
        var (s, t) = (HighlandGround.Smooth(0, wide, x % wide), HighlandGround.Smooth(0, wide, y % wide));
        double Of(int i, int j) => Mixed((uint)((i % cells) + ((j % cells) * cells)), (uint)seed) / (double)uint.MaxValue;
        return (((Of(column, row) * (1 - s)) + (Of(column + 1, row) * s)) * (1 - t)) + (((Of(column, row + 1) * (1 - s)) + (Of(column + 1, row + 1) * s)) * t);
    }

    // PCG's step and output, as in WearNoise, over the cell's number and the seed.
    private static uint Mixed(uint cell, uint seed)
    {
        var state = (cell + (seed * 0x9E3779B9u)) * 747796405u + 2891336453u;
        var word = ((state >> (int)((state >> 28) + 4)) ^ state) * 277803737u;
        return (word >> 22) ^ word;
    }
}
