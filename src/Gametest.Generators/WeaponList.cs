namespace Gametest.Generators;

/// <summary>
/// The list of the weapons whose looks and measures are held: a name and a <see cref="CarbineLine"/> on each line, with a tab between them, under a header. It is written by hand, and what is wrong
/// in it is said with the line's number: a sheet with a hole in it is never drawn.
/// </summary>
public static class WeaponList
{
    private const string Header = "name\tline";

    // A sheet has so many cells.
    private const int Most = 20;

    /// <summary>Reads the list, with either kind of line ends. Empty lines are passed over, and counted.</summary>
    /// <exception cref="FormatException">It has no header, no weapon or too many, or a line has no name, one that has been or one with a space at an end, or a weapon that cannot be made. The message tells which line.</exception>
    public static IReadOnlyList<(string Name, CarbineLine Line)> Read(string text)
    {
        ArgumentNullException.ThrowIfNull(text);
        var lines = text.Split('\n').Select(line => line.TrimEnd('\r')).ToArray();
        if (lines[0] != Header)
        {
            throw new FormatException($"line 1 of the weapons is to be 'name', a tab and 'line', not '{lines[0]}'");
        }

        var rows = new List<(string Name, CarbineLine Line)>();
        foreach (var (place, line) in lines.Index().Skip(1).Where(l => !string.IsNullOrWhiteSpace(l.Item)))
        {
            if (line.Split('\t') is not [{ Length: > 0 } name, var weapon])
            {
                throw new FormatException($"line {place + 1} of the weapons is to be a name, a tab and what the weapon is made of, not '{line}'");
            }

            // Two names that look the same would be two weapons.
            if (name != name.Trim())
            {
                throw new FormatException($"line {place + 1} of the weapons: the name '{name}' has a space at an end");
            }

            if (rows.Any(row => row.Name == name))
            {
                throw new FormatException($"line {place + 1} of the weapons, '{name}', has the name of one before it");
            }

            if (rows.Count == Most)
            {
                throw new FormatException($"line {place + 1} of the weapons, '{name}', is one too many: a sheet has room for {Most}");
            }

            rows.Add((name, Made(place + 1, name, weapon)));
        }

        return rows.Count > 0 ? rows : throw new FormatException("there is nothing in the list of weapons after line 1");
    }

    /// <summary>The keys of the parts that are offered and that no weapon of these has, slot by slot: what nothing holds.</summary>
    public static IReadOnlyList<string> Missing(IReadOnlyList<(string Name, CarbineLine Line)> rows)
    {
        ArgumentNullException.ThrowIfNull(rows);
        return [.. Enum.GetValues<CarbineSlot>().SelectMany(CarbineLibrary.In).Select(part => part.Key).Except(rows.SelectMany(row => row.Line.Mix.Parts.Keys))];
    }

    private static CarbineLine Made(int number, string name, string weapon)
    {
        try
        {
            var line = CarbineLine.Read(weapon);
            return line.IsFamily ? throw new FormatException($"'{weapon}' is the whole family, and not one weapon") : line;
        }
        catch (FormatException e)
        {
            throw new FormatException($"line {number} of the weapons, '{name}': {e.Message}", e);
        }
    }
}
