using System.Text;
using Gametest.Logic;

namespace Gametest.Generators;

/// <summary>
/// The layout of a sheet: five columns and four rows of 400 × 300 px cells, filled in the list's order left to
/// right and then top to bottom, every form of the first carbine at 1 m = 380 px and every weapon at 1 m = 290 px; and the measures file written beside the images.
/// </summary>
public static class SheetLayout
{
    public const int Columns = 5;
    public const int Rows = 4;
    public const int CellWidth = 400;
    public const int CellHeight = 300;
    public const int Width = Columns * CellWidth;
    public const int Height = Rows * CellHeight;
    public const float PixelsPerMetre = 380f;

    /// <summary>The scale of the weapons' sheets: the longest rifle, 1,330 mm, has its cell to itself with a little air.</summary>
    public const float WeaponPixelsPerMetre = 290f;

    // What a weapon leaves free at each edge of its cell, at the least.
    private const int CellMargin = 5;

    /// <summary>The header line of the measures file.</summary>
    public const string MeasuresHeader =
        "name\tlength_mm\tweight_g\tbutt_x\tbutt_y\tgrip_x\tgrip_y\tsupport_x\tsupport_y\tsight_x\tsight_y";

    /// <summary>The centre of cell <paramref name="index"/> in pixels, x to the right and y down from the top left.</summary>
    public static (float X, float Y) CellCentre(int index)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(index);
        ArgumentOutOfRangeException.ThrowIfGreaterThanOrEqual(index, Columns * Rows);
        var column = index % Columns;
        var row = index / Columns;
        return ((column + 0.5f) * CellWidth, (row + 0.5f) * CellHeight);
    }

    /// <summary>Whether a weapon of this size is whole in its cell, at <see cref="WeaponPixelsPerMetre"/>.</summary>
    public static bool Holds(WeaponBox box) =>
        (box.Front - box.Rear) * WeaponPixelsPerMetre / 1000 <= CellWidth - (2 * CellMargin)
        && (box.High - box.Low) * WeaponPixelsPerMetre / 1000 <= CellHeight - (2 * CellMargin);

    /// <summary>The measures file: the header, then one line per recipe in the list's order, LF line ends and a final newline.</summary>
    public static string MeasuresFile(IEnumerable<(string Name, CarbineRecipe Recipe)> recipes)
    {
        ArgumentNullException.ThrowIfNull(recipes);
        var text = new StringBuilder(MeasuresHeader).Append('\n');
        foreach (var (name, recipe) in recipes)
        {
            text.Append(CarbineMeasures.Of(recipe).ToLine(name)).Append('\n');
        }

        return text.ToString();
    }
}
