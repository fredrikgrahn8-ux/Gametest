namespace Gametest.Rules.Bodies;

/// <summary>The suits that there are for the people of a match, by the names of their files in <c>client/suits</c>.</summary>
public static class Wardrobe
{
    /// <summary>All of them: two coats, and the three combat suits by their weight class.</summary>
    public static IReadOnlyList<string> Words { get; } = ["coat", "hunter", "light", "medium", "heavy"];
}
