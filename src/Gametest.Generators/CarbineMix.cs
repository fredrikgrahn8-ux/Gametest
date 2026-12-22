using System.Globalization;

namespace Gametest.Generators;

/// <summary>What a carbine is made of beside its measures: a part in each slot, and a finish.</summary>
/// <param name="Parts">The parts.</param>
/// <param name="Finish">The finish.</param>
public sealed record CarbineMix(CarbineParts Parts, CarbineFinish Finish)
{
    /// <summary>What a mix is called that is not one of the examples.</summary>
    public const string OwnName = "own mix";

    private const string CopyWord = "copy ";

    /// <summary>The example that it is, or null when it is a mix of one's own.</summary>
    public CarbineExample? Example =>
        CarbineLibrary.Examples.FirstOrDefault(e => e.Finish == Finish && e.Parts.All.SequenceEqual(Parts.All));

    /// <summary>What the example is made of.</summary>
    public static CarbineMix Of(CarbineExample example)
    {
        ArgumentNullException.ThrowIfNull(example);
        return new(example.Parts, example.Finish);
    }

    /// <summary>A mix of any parts that are offered, and any finish.</summary>
    /// <param name="pick">Draws one of so many, from 0.</param>
    public static CarbineMix Random(Func<int, int> pick)
    {
        ArgumentNullException.ThrowIfNull(pick);
        T One<T>(IReadOnlyList<T> of) => of[pick(of.Count)];
        return new(CarbineParts.Of(Enum.GetValues<CarbineSlot>().Select(slot => One(CarbineLibrary.In(slot)))), One(CarbineLibrary.Finishes));
    }

    /// <summary>
    /// One short line that says how to make it again, to write down or to paste: its name, its parts' keys, its finish and how
    /// used it is, such as <c>heavy: stock-solid, handguard-ribbed, sight-guarded, muzzle-square, dark grey, 0.35</c>; and which
    /// copy, when it is not the first. <see cref="Read"/> understands it.
    /// </summary>
    public string Line(float condition, int copy) => string.Create(
        CultureInfo.InvariantCulture,
        $"{Example?.Name ?? OwnName}: {string.Join(", ", Parts.Keys)}, {Finish.Name}, {condition:F2}{(copy == 1 ? "" : $", {CopyWord}{copy}")}");

    /// <summary>
    /// Reads such a line. The name before the colon is not looked at. The rest may come in any order, a finish by its name or its key,
    /// and what is not said is the library's default; an example's name alone is that example.
    /// </summary>
    /// <returns>The mix, and the condition and the copy if they were said.</returns>
    /// <exception cref="FormatException">Something in it is neither, or is said twice.</exception>
    public static (CarbineMix Mix, float? Condition, int? Copy) Read(string line)
    {
        ArgumentNullException.ThrowIfNull(line);
        if (CarbineLibrary.Examples.FirstOrDefault(e => e.Name == line.Trim()) is { } example)
        {
            return (Of(example), null, null);
        }

        var parts = new List<CarbinePart>();
        CarbineFinish? finish = null;
        float? condition = null;
        int? copy = null;
        foreach (var word in line[(line.IndexOf(':', StringComparison.Ordinal) + 1)..].Split(',', StringSplitOptions.TrimEntries))
        {
            if (CarbineLibrary.All.FirstOrDefault(p => p.Key == word) is { } part && parts.All(p => p.Slot != part.Slot))
            {
                parts.Add(part);
            }
            else if (finish is null && CarbineLibrary.AllFinishes.FirstOrDefault(f => f.Key == word || f.Name == word) is { } known)
            {
                finish = known;
            }
            else if (copy is null && word.StartsWith(CopyWord, StringComparison.Ordinal)
                && ushort.TryParse(word[CopyWord.Length..], NumberStyles.None, CultureInfo.InvariantCulture, out var number))
            {
                copy = number;
            }
            else if (condition is null && float.TryParse(word, NumberStyles.AllowDecimalPoint, CultureInfo.InvariantCulture, out var used) && used is >= 0 and <= 1)
            {
                condition = used;
            }
            else
            {
                throw new FormatException($"'{word}' is no part, finish, condition or copy that can be used in '{line}'");
            }
        }

        return (new(CarbineParts.Stored(parts.Select(p => p.Key)), finish ?? CarbineLibrary.Finishes[0]), condition, copy);
    }
}
