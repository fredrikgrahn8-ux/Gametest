namespace Gametest.Rules.Gui;

/// <summary>What sort of thing is on the screen. Items of the same kind together are one thing.</summary>
public enum GuiKind
{
    /// <summary>What can be done here, or what is being done.</summary>
    Card,

    /// <summary>A countdown that must be answered; it takes the card's place.</summary>
    Countdown,

    /// <summary>Someone notices the player.</summary>
    Notice,

    /// <summary>The marked target and the lock on it.</summary>
    Target,

    /// <summary>One place of the unfolded row of abilities.</summary>
    Ability,

    /// <summary>The resting row of abilities: a mark, not counted among the things.</summary>
    Dots,

    /// <summary>The open bag: its heading, then one item for each thing in it.</summary>
    Bag,
}

/// <summary>Where on the screen an item stands.</summary>
public enum GuiPlace
{
    /// <summary>Doing: the bottom, in the middle.</summary>
    BottomMiddle,

    /// <summary>Abilities: the bottom right.</summary>
    BottomRight,

    /// <summary>Danger from the left.</summary>
    LeftEdge,

    /// <summary>Danger from the right.</summary>
    RightEdge,

    /// <summary>Danger from ahead.</summary>
    TopEdge,

    /// <summary>Danger from behind.</summary>
    BottomEdge,

    /// <summary>About the player and from no side: the top, in the middle.</summary>
    Top,

    /// <summary>Beside the target.</summary>
    AtTarget,

    /// <summary>The bag's own list.</summary>
    Bag,
}

/// <summary>One item on the screen: its kind, its place and its words.</summary>
/// <param name="Kind">The kind.</param>
/// <param name="Place">The place.</param>
/// <param name="Key">The key that acts, or empty when no key does. A key is a mark and not a word.</param>
/// <param name="Title">What it is, or empty.</param>
/// <param name="Facts">Short facts in the order they are read. For <see cref="GuiKind.Dots"/> the keys of the filled places.</param>
/// <param name="Why">The words for one who is new, or null. A key in them stands in brackets: "Press [E]."</param>
/// <param name="Progress">
/// The line, 0 to 1, or null for none: how far the work has come, the time that is left of a countdown, or the lock.
/// </param>
public sealed record GuiItem(
    GuiKind Kind, GuiPlace Place, string Key, string Title, IReadOnlyList<string> Facts, string? Why, float? Progress)
{
    private static readonly char[] Spaces = [' ', '\n'];

    /// <summary>Whether the key is held and not tapped; it is said beside the key, and counts as a word.</summary>
    public bool Hold { get; init; }

    /// <summary>
    /// What is learned by being shown this, as <see cref="Learned"/> counts it: the sentence that explains, with "#" for
    /// its numbers, or the name of an ability; empty for nothing.
    /// </summary>
    public string Learns { get; init; } = string.Empty;

    /// <summary>Whether words are kept back that Alt brings out.</summary>
    public bool HasMore { get; init; }

    /// <summary>Whether its key is the one to press now. At most one item on the screen says so.</summary>
    public bool Now { get; init; }

    /// <summary>Whether it is an ability that can be used at once.</summary>
    public bool Ready { get; init; }

    /// <summary>How many words are read, a number and its unit as two. A key is a mark and not a word, and so is a dot.</summary>
    public int Words => (Hold ? 1 : 0) + Count(Title) + (Kind == GuiKind.Dots ? 0 : Facts.Sum(Count)) + Count(Why ?? string.Empty);

    private static int Count(string text) =>
        text.Split(Spaces, StringSplitOptions.RemoveEmptyEntries).Count(w => !w.StartsWith('['));
}
