namespace Gametest.Generators;

/// <summary><see cref="HighlandNoise"/>'s four fields of chance, read between their points as a graphics card reads them: what a shader finds at a place is found here too.</summary>
public sealed class HighlandField
{
    private const int Size = HighlandNoise.Size;

    private readonly byte[] points;

    /// <summary>The fields of a seed.</summary>
    public HighlandField(int seed) => points = HighlandNoise.Texture(seed);

    /// <summary>Four bytes a point, for a texture.</summary>
    public byte[] Bytes => points;

    /// <summary>The four, 0 to 1, at a place on the texture, where 1 is once across it.</summary>
    public (double X, double Y, double Z, double W) At(double u, double v)
    {
        var (x, y) = ((u * Size) - 0.5, (v * Size) - 0.5);
        var (left, top) = (Math.Floor(x), Math.Floor(y));
        var (s, t) = (x - left, y - top);
        var (a, b) = (Index((int)left, (int)top), Index((int)left + 1, (int)top));
        var (c, d) = (Index((int)left, (int)top + 1), Index((int)left + 1, (int)top + 1));
        double Of(int channel) =>
            ((((points[a + channel] * (1 - s)) + (points[b + channel] * s)) * (1 - t)) + (((points[c + channel] * (1 - s)) + (points[d + channel] * s)) * t)) / 255;
        return (Of(0), Of(1), Of(2), Of(3));

        static int Index(int x, int y) => 4 * (((y & (Size - 1)) * Size) + (x & (Size - 1)));
    }
}
