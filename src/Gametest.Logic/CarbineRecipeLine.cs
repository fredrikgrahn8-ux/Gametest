using System.Globalization;

namespace Gametest.Logic;

/// <summary>
/// The reader of one line of the owner's recipe list: <c>name</c>, the eight numbers in centimetres (the barrel
/// diameter in millimetres and the grip angle in degrees), then <c>seed</c>. Fields are separated by tabs, or by
/// spaces when there is no tab.
/// </summary>
public static class CarbineRecipeLine
{
    private static readonly string[] Columns =
    [
        "barrel_cm", "barrel_diameter_mm", "receiver_cm", "receiver_height_cm", "stock_cm", "grip_angle_deg",
        "magazine_cm", "sight_height_cm", "seed",
    ];

    // The factor from each column's unit to the library's: cm to mm, mm to tenths, degrees to tenths.
    private static readonly int[] Factors = [10, 10, 10, 10, 10, 10, 10, 10, 1];

    /// <summary>Whether the line is the list's header, whose first field is <c>name</c>.</summary>
    public static bool IsHeader(string line)
    {
        ArgumentNullException.ThrowIfNull(line);
        var fields = Split(line);
        return fields.Length > 0 && fields[0] == "name";
    }

    /// <summary>
    /// Reads one recipe line into its name and recipe, rounding half away from zero. A line with the wrong number
    /// of fields, or a field that is not a number, is a <see cref="FormatException"/> naming the line and the field;
    /// a number outside its range is refused by <see cref="CarbineRecipe"/>.
    /// </summary>
    public static (string Name, CarbineRecipe Recipe) Parse(string line)
    {
        ArgumentNullException.ThrowIfNull(line);
        var fields = Split(line);
        if (fields.Length == 0)
        {
            throw new FormatException("The recipe line is empty.");
        }

        var name = fields[0];
        if (fields.Length != Columns.Length + 1)
        {
            throw new FormatException(
                $"Recipe '{name}' has {fields.Length} fields, not {Columns.Length + 1}.");
        }

        var v = new int[Columns.Length];
        for (var i = 0; i < Columns.Length; i++)
        {
            v[i] = Convert(name, Columns[i], fields[i + 1], Factors[i]);
        }

        try
        {
            return (name, new CarbineRecipe(v[0], v[1], v[2], v[3], v[4], v[5], v[6], v[7], v[8]));
        }
        catch (ArgumentOutOfRangeException e)
        {
            throw new ArgumentOutOfRangeException(e.ParamName, e.ActualValue, $"Recipe '{name}': {e.Message}");
        }
    }

    private static string[] Split(string line)
    {
        var trimmed = line.Trim();
        var separators = trimmed.Contains('\t') ? new[] { '\t' } : new[] { ' ' };
        return trimmed.Split(separators, StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
    }

    private static int Convert(string name, string column, string text, int factor)
    {
        const NumberStyles style = NumberStyles.AllowLeadingSign | NumberStyles.AllowDecimalPoint;
        if (!decimal.TryParse(text, style, CultureInfo.InvariantCulture, out var number))
        {
            throw new FormatException($"Recipe '{name}': {column} '{text}' is not a number.");
        }

        if (Math.Abs(number) > int.MaxValue)
        {
            throw new FormatException($"Recipe '{name}': {column} '{text}' is too large.");
        }

        var scaled = Math.Round(number * factor, MidpointRounding.AwayFromZero);
        if (Math.Abs(scaled) > int.MaxValue)
        {
            throw new FormatException($"Recipe '{name}': {column} '{text}' is too large.");
        }
        if (factor == 1 && scaled != number)
        {
            throw new FormatException($"Recipe '{name}': {column} '{text}' is not a whole number.");
        }

        return (int)scaled;
    }
}
