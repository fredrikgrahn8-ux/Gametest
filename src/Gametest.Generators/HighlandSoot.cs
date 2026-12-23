namespace Gametest.Generators;

/// <summary>
/// The soot over the silo's holes in the highland place: the smoke of the torch went up along the front, in tongues of different heights, thick here and hardly there. A picture that is
/// laid over what is already burnt there, so that its even outline is broken.
/// </summary>
public static class HighlandSoot
{
    /// <summary>Points across.</summary>
    public const int Wide = 256;

    /// <summary>Points from the top down.</summary>
    public const int High = 384;

    /// <summary>How much of the picture's height is over the hole's upper edge; what is under it is beside the hole.</summary>
    public const double Over = 0.62;

    /// <summary>Four bytes a point, row by row from the top: the colour of soot, and how thick it lies.</summary>
    public static byte[] Texture(HighlandField chance)
    {
        ArgumentNullException.ThrowIfNull(chance);
        var bytes = new byte[Wide * High * 4];
        for (var row = 0; row < High; row++)
        {
            for (var column = 0; column < Wide; column++)
            {
                var (across, up) = (((column + 0.5) / Wide * 2) - 1, Over - ((row + 0.5) / High));
                var thick = Thick(chance, across, up);
                var at = 4 * ((row * Wide) + column);
                (bytes[at], bytes[at + 1], bytes[at + 2], bytes[at + 3]) = (20, 17, 15, (byte)Math.Round(255 * thick));
            }
        }

        return bytes;
    }

    /// <summary>How thick it lies, 0 to 1.</summary>
    /// <param name="chance">The fields of chance.</param>
    /// <param name="across">From the picture's left side to its right, -1 to 1.</param>
    /// <param name="up">Over the hole's upper edge, as a share of the picture's height; under it less than 0.</param>
    internal static double Thick(HighlandField chance, double across, double up)
    {
        // The tongues lean a little and grow thinner; each its own height.
        var leans = across + (0.12 * (chance.At(across * 0.3, up * 0.7).X - 0.5));
        var tongue = (0.65 * chance.At((leans * 0.42) + 0.13, 0.4).X) + (0.35 * chance.At((leans * 1.3) + 0.4, 0.9).Y);
        var top = Over * (0.15 + (0.85 * HighlandGround.Smooth(0.4, 0.62, tongue))) * (1 - (0.55 * across * across));
        var body = up > 0 ? 1 - HighlandGround.Smooth(0.12 * top, Math.Max(top, 0.02), up) : 1 - HighlandGround.Smooth(0, 0.014, -up);
        // Nothing at the picture's own sides, and nothing before the hole itself.
        var side = (1 - HighlandGround.Smooth(0.62, 0.97, Math.Abs(across) + (0.25 * (chance.At(up * 0.9, across * 0.2).Z - 0.5)))) * (1 - HighlandGround.Smooth(0.85, 0.99, Math.Abs(across)));
        var grain = 0.62 + (0.9 * chance.At(leans * 1.1, up * 0.35).W * chance.At(across * 2.3, up * 1.9).X * 2) - 0.25;
        return Math.Clamp(body * side * grain, 0, 0.8) * HighlandGround.Smooth(0, 0.04, Over - up) * HighlandGround.Smooth(0, 0.05, up + 1 - Over);
    }
}
