using Gametest.Logic;
using Godot;

namespace Gametest.Client;

/// <summary>
/// A picture of the small world's ground, drawn on the CPU from <see cref="Ground.HeightCm"/> at 5 m a pixel. The
/// colour is integer arithmetic only, so two runs give the same bytes: water is flat blue, land a green-grey ramp by
/// height with the difference to the western neighbour as hillshade, and impassable land is tinted a little red.
/// </summary>
internal static class GroundPicture
{
    /// <summary>Side of the picture in pixels: 4 km at 5 m a pixel.</summary>
    public const int Size = 800;

    private const int HalfWorldCm = 200_000;
    private const int PixelCm = 500;

    /// <summary>Draws the picture; north (larger z) is up and west (smaller x) is left.</summary>
    public static Image Draw(Ground ground)
    {
        ArgumentNullException.ThrowIfNull(ground);
        var image = Image.CreateEmpty(Size, Size, false, Image.Format.Rgba8);
        for (var py = 0; py < Size; py++)
        {
            var z = HalfWorldCm - (py * PixelCm);
            for (var px = 0; px < Size; px++)
            {
                var x = (px * PixelCm) - HalfWorldCm;
                var height = ground.HeightCm(x, z);
                var west = px == 0 ? height : ground.HeightCm(x - PixelCm, z);
                image.SetPixel(px, py, Colour(height, height - west, ground.Passable(x, z)));
            }
        }

        return image;
    }

    private static Color Colour(int heightCm, int westRiseCm, bool passable)
    {
        if (heightCm <= 0)
        {
            return Color.Color8(40, 90, 160);
        }

        var shade = Math.Clamp(westRiseCm / 4, -40, 40);
        var ramp = Math.Min(heightCm / 40, 120);
        var red = 70 + (ramp / 2) + shade;
        var green = 100 + ramp + shade;
        var blue = 60 + (ramp / 2) + shade;
        if (!passable)
        {
            red += 50;
            green -= 25;
            blue -= 25;
        }

        return Color.Color8((byte)Math.Clamp(red, 0, 255), (byte)Math.Clamp(green, 0, 255), (byte)Math.Clamp(blue, 0, 255));
    }
}
