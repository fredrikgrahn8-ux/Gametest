using System.Text.Json;

namespace Gametest.Rules.Bodies;

/// <summary>The colours of a suit's sixteen stuffs, each as <c>#rrggbb</c>, in the order that the suits' surface has them: whole, where it is worn, and what else is on it.</summary>
public sealed record SuitDyes(IReadOnlyList<string> Whole, IReadOnlyList<string> Bared, IReadOnlyList<string> Sewn)
{
    /// <summary>How many stuffs there are.</summary>
    public const int Stuffs = 16;

    /// <summary>How much the cloth mirrors that one sees where an edge is turned out: 1 for one that is made to throw warmth back, nought for wool.</summary>
    public double Mirrors { get; init; } = 1;

    /// <summary>How plainly the threads of its cloth are seen: 1 for a coarse weave, less for one that is full of wax.</summary>
    public double Weave { get; init; } = 1;

    /// <summary>How much its leather shines: nought for what is moulded and dull, 1 for hide that has been greased for years.</summary>
    public double Greased { get; init; }

    /// <summary>All grey, for a suit whose file says nothing of it.</summary>
    public static SuitDyes Plain { get; } = new(Grey("#606060"), Grey("#808080"), Grey("#404040"));

    /// <summary>Reads them.</summary>
    /// <exception cref="FormatException">There are more or fewer than there are stuffs, or one is no colour; or its cloth does more than all or less than nothing of something.</exception>
    public static SuitDyes In(JsonElement told)
    {
        string[] Read(string name)
        {
            string[] words = [.. told.GetProperty(name).EnumerateArray().Select(e => e.GetString() ?? "")];
            return words.Length == Stuffs && words.All(IsColour) ? words : throw new FormatException($"'{name}' is not {Stuffs} colours");
        }

        double Share(string name, double otherwise)
        {
            var share = told.TryGetProperty(name, out var said) ? said.GetDouble() : otherwise;
            return share is >= 0 and <= 1 ? share : throw new FormatException($"'{name}' is {share}, and goes from 0 to 1");
        }

        return new SuitDyes(Read("whole"), Read("bared"), Read("sewn")) { Mirrors = Share("mirrors", 1), Weave = Share("weave", 1), Greased = Share("greased", 0) };
    }

    private static bool IsColour(string word) => word.Length == 7 && word[0] == '#' && word.Skip(1).All(char.IsAsciiHexDigit);

    private static string[] Grey(string word) => [.. Enumerable.Repeat(word, Stuffs)];
}
