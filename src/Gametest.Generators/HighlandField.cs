namespace Gametest.Generators;

/// <summary><see cref="HighlandNoise"/>'s four fields of chance, read between their points as a graphics card reads them: what a shader finds at a place is found here too.</summary>
public sealed class HighlandField
{
    private const int Size = HighlandNoise.Size;

    // As a texture's smaller copies are: each of half the side of the last, the mean of four and four points.
    private const int Copies = 4;

    private readonly byte[] points;
    private readonly float[][] copies = new float[Copies][];

    /// <summary>The fields of a seed.</summary>
    public HighlandField(int seed)
    {
        points = HighlandNoise.Texture(seed);
        copies[0] = [.. points.Select(p => p / 255f)];
        for (var copy = 1; copy < Copies; copy++)
        {
            var (side, last) = (Size >> copy, copies[copy - 1]);
            var smaller = copies[copy] = new float[side * side * 4];
            for (var i = 0; i < smaller.Length; i++)
            {
                var (x, y) = (2 * (i / 4 % side), 2 * (i / 4 / side));
                int At(int column, int row) => (4 * ((row * 2 * side) + column)) + (i % 4);
                smaller[i] = (last[At(x, y)] + last[At(x + 1, y)] + last[At(x, y + 1)] + last[At(x + 1, y + 1)]) / 4;
            }
        }
    }

    /// <summary>Four bytes a point, for a texture.</summary>
    public byte[] Bytes => points;

    /// <summary>The four, 0 to 1, at a place on the texture, where 1 is once across it, in one of its smaller copies: 0 is the texture itself.</summary>
    public (double X, double Y, double Z, double W) At(double u, double v, int copy = 0)
    {
        var (side, read) = (Size >> copy, copies[copy]);
        var (x, y) = ((u * side) - 0.5, (v * side) - 0.5);
        var (left, top) = (Math.Floor(x), Math.Floor(y));
        var (s, t) = (x - left, y - top);
        var (a, b) = (Index((int)left, (int)top), Index((int)left + 1, (int)top));
        var (c, d) = (Index((int)left, (int)top + 1), Index((int)left + 1, (int)top + 1));
        double Of(int channel) => (((read[a + channel] * (1 - s)) + (read[b + channel] * s)) * (1 - t)) + (((read[c + channel] * (1 - s)) + (read[d + channel] * s)) * t);
        return (Of(0), Of(1), Of(2), Of(3));

        int Index(int column, int row) => 4 * (((row & (side - 1)) * side) + (column & (side - 1)));
    }
}
