using Gametest.Logic;
using Godot;

namespace Gametest.Client;

/// <summary>
/// A picture of the small world's ground, drawn on the CPU from <see cref="Ground.HeightCm"/> at 5 m a pixel. The
/// colour is integer arithmetic only, so two runs give the same bytes: water is flat blue, land a green-grey ramp by
/// height with the difference to the western neighbour as hillshade, and impassable land is tinted a little red.
/// A red column marks the border at x = 0 (cell server 1 to the west, 2 to the east), and pixel-font words name the ridge, the valley and the two cells.
/// </summary>
internal static class GroundPicture
{
    /// <summary>Side of the picture in pixels: 4 km at 5 m a pixel.</summary>
    public const int Size = 800;

    private const int HalfWorldCm = 200_000;
    private const int PixelCm = 500;

    /// <summary>The height the ramp reaches white at, a little above the highest ridge (about 215 m).</summary>
    private const int TopCm = 22_000;

    private const int ContourCm = 2_500;
    private const int GlyphScale = 3;

    private static readonly int[][] Stops =
    [
        [0, 50, 130, 60],
        [85, 170, 165, 70],
        [170, 150, 105, 65],
        [255, 245, 245, 245],
    ];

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
                var north = py == 0 ? height : ground.HeightCm(x, z + PixelCm);
                image.SetPixel(px, py, Colour(height, west, north, ground.Passable(x, z)));
            }
        }

        Rect(image, 400, 0, 2, Size, Color.Color8(220, 30, 30));
        DrawScaleAndNorth(image);
        DrawLabel(image, "RIDGE", 640 - (LabelWidth("RIDGE") / 2), 48);
        DrawLabel(image, "VALLEY", 160 - (LabelWidth("VALLEY") / 2), 48);
        DrawLabel(image, "CELL 1", 392 - LabelWidth("CELL 1"), 96);
        DrawLabel(image, "CELL 2", 410, 96);
        return image;
    }

    private static Color Colour(int heightCm, int westCm, int northCm, bool passable)
    {
        if (heightCm <= 0)
        {
            return Color.Color8(40, 90, 160);
        }

        var t = Math.Min(heightCm * 255 / TopCm, 255);
        var i = t < Stops[1][0] ? 0 : (t < Stops[2][0] ? 1 : 2);
        var span = Stops[i + 1][0] - Stops[i][0];
        var into = t - Stops[i][0];
        var rgb = new int[3];
        for (var c = 0; c < 3; c++)
        {
            rgb[c] = Stops[i][c + 1] + ((Stops[i + 1][c + 1] - Stops[i][c + 1]) * into / span);
        }

        var shade = Math.Clamp((heightCm - westCm) / 2, -70, 70);
        var contour = (heightCm / ContourCm != westCm / ContourCm) || (heightCm / ContourCm != northCm / ContourCm);
        for (var c = 0; c < 3; c++)
        {
            rgb[c] += shade;
            if (contour)
            {
                rgb[c] = rgb[c] * 55 / 100;
            }
        }

        if (!passable)
        {
            rgb[0] += 40;
            rgb[1] -= 20;
            rgb[2] -= 20;
        }

        return Color.Color8((byte)Math.Clamp(rgb[0], 0, 255), (byte)Math.Clamp(rgb[1], 0, 255), (byte)Math.Clamp(rgb[2], 0, 255));
    }

    private static void Rect(Image image, int x0, int y0, int w, int h, Color colour)
    {
        for (var y = y0; y < y0 + h; y++)
        {
            for (var x = x0; x < x0 + w; x++)
            {
                image.SetPixel(x, y, colour);
            }
        }
    }

    /// <summary>A 1 km scale bar (200 px) with end ticks at the lower left, and an N with a tick at the top edge.</summary>
    private static void DrawScaleAndNorth(Image image)
    {
        var black = Color.Color8(0, 0, 0);
        var white = Color.Color8(255, 255, 255);
        Rect(image, 16, 764, 208, 20, black);
        Rect(image, 20, 776, 200, 4, white);
        Rect(image, 20, 768, 4, 12, white);
        Rect(image, 216, 768, 4, 12, white);

        string[] n = ["X...X", "XX..X", "X.X.X", "X..XX", "X...X"];
        Rect(image, 388, 4, 24, 28, black);
        Rect(image, 398, 4, 4, 6, white);
        for (var row = 0; row < n.Length; row++)
        {
            for (var col = 0; col < 5; col++)
            {
                if (n[row][col] == 'X')
                {
                    Rect(image, 390 + (col * 4), 12 + (row * 4), 4, 4, white);
                }
            }
        }
    }

    private static int LabelWidth(string text) => (text.Length * 6 * GlyphScale) - GlyphScale + 8;

    /// <summary>White 5 x 7 pixel letters, three times larger, on a dark box.</summary>
    private static void DrawLabel(Image image, string text, int x0, int y0)
    {
        Rect(image, x0, y0, LabelWidth(text), (7 * GlyphScale) + 8, Color.Color8(0, 0, 0));
        var white = Color.Color8(255, 255, 255);
        for (var k = 0; k < text.Length; k++)
        {
            var rows = Glyph(text[k]);
            for (var row = 0; row < 7; row++)
            {
                for (var col = 0; col < 5; col++)
                {
                    if (rows[row][col] == 'X')
                    {
                        Rect(image, x0 + 4 + (k * 6 * GlyphScale) + (col * GlyphScale), y0 + 4 + (row * GlyphScale), GlyphScale, GlyphScale, white);
                    }
                }
            }
        }
    }

    private static string[] Glyph(char c) => c switch
    {
        'R' => ["XXXX.", "X...X", "X...X", "XXXX.", "X.X..", "X..X.", "X...X"],
        'I' => ["XXXXX", "..X..", "..X..", "..X..", "..X..", "..X..", "XXXXX"],
        'D' => ["XXXX.", "X...X", "X...X", "X...X", "X...X", "X...X", "XXXX."],
        'G' => [".XXX.", "X...X", "X....", "X.XXX", "X...X", "X...X", ".XXXX"],
        'E' => ["XXXXX", "X....", "X....", "XXXX.", "X....", "X....", "XXXXX"],
        'V' => ["X...X", "X...X", "X...X", "X...X", "X...X", ".X.X.", "..X.."],
        'A' => [".XXX.", "X...X", "X...X", "XXXXX", "X...X", "X...X", "X...X"],
        'L' => ["X....", "X....", "X....", "X....", "X....", "X....", "XXXXX"],
        'Y' => ["X...X", "X...X", ".X.X.", "..X..", "..X..", "..X..", "..X.."],
        'C' => [".XXXX", "X....", "X....", "X....", "X....", "X....", ".XXXX"],
        '1' => ["..X..", ".XX..", "..X..", "..X..", "..X..", "..X..", ".XXX."],
        '2' => [".XXX.", "X...X", "....X", "...X.", "..X..", ".X...", "XXXXX"],
        _ => [".....", ".....", ".....", ".....", ".....", ".....", "....."],
    };
}
