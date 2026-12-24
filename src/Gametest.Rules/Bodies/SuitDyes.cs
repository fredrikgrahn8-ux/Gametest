using System.Text.Json;

namespace Gametest.Rules.Bodies;

/// <summary>The colours of a suit's sixteen stuffs, each as <c>#rrggbb</c>, in the order that the suits' surface has them: whole, where it is worn, and what else is on it.</summary>
public sealed record SuitDyes(IReadOnlyList<string> Whole, IReadOnlyList<string> Bared, IReadOnlyList<string> Sewn)
{
    /// <summary>How many stuffs there are.</summary>
    public const int Stuffs = 16;

    /// <summary>All grey, for a suit whose file says nothing of it.</summary>
    public static SuitDyes Plain { get; } = new(Grey("#606060"), Grey("#808080"), Grey("#404040"));

    /// <summary>Reads them.</summary>
    /// <exception cref="FormatException">There are more or fewer than there are stuffs, or one is no colour.</exception>
    public static SuitDyes In(JsonElement told)
    {
        string[] Read(string name)
        {
            string[] words = [.. told.GetProperty(name).EnumerateArray().Select(e => e.GetString() ?? "")];
            return words.Length == Stuffs && words.All(IsColour) ? words : throw new FormatException($"'{name}' is not {Stuffs} colours");
        }

        return new SuitDyes(Read("whole"), Read("bared"), Read("sewn"));
    }

    private static bool IsColour(string word) => word.Length == 7 && word[0] == '#' && word.Skip(1).All(char.IsAsciiHexDigit);

    private static string[] Grey(string word) => [.. Enumerable.Repeat(word, Stuffs)];
}
