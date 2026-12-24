using System.Text.RegularExpressions;
using Gametest.Rules.Gui;
using Godot;

namespace Gametest.Client.Gui;

/// <summary>
/// The quiet screen of one player in the match: it shows what <see cref="GuiNow"/> makes of the state, and keeps what
/// the player has been shown between starts, in a file of the player's own. A file that cannot be read is nothing
/// learned, and one that cannot be written is only said in the log.
/// </summary>
public partial class MatchScreen : Control
{
    private readonly GuiView view = new();
    private Learned learned = Learned.Nothing;
    private Showings showings = Showings.None;
    private string file = "";
    private string told = "";

    /// <summary>What is on the screen now.</summary>
    public IReadOnlyList<GuiItem> Items { get; private set; } = [];

    /// <summary>The screen of the player in a window of a test match, or in the only window.</summary>
    /// <param name="slot">The window, or null.</param>
    public static MatchScreen For(int? slot) => new() { Name = "Screen", file = slot is { } s and > 1 ? $"user://shown-{s}.txt" : "user://shown.txt" };

    public override void _Ready()
    {
        SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        MouseFilter = MouseFilterEnum.Ignore;
        AddChild(view);
        learned = Learned.Read(Godot.FileAccess.FileExists(file) ? Godot.FileAccess.GetFileAsString(file) : null);
    }

    /// <summary>Shows a state from now on. A line in the log says what changed, without its numbers.</summary>
    /// <param name="state">The state.</param>
    /// <param name="more">Whether Alt is held.</param>
    /// <param name="targetAt">Where the target is seen.</param>
    /// <param name="figureIsRight">Whether the player's own figure stands in the right half.</param>
    /// <param name="nowMs">The time in milliseconds.</param>
    public void Show(GuiState state, bool more, Rect2 targetAt, bool figureIsRight, long nowMs)
    {
        view.FigureIsRight = figureIsRight;
        Items = showings.Rested(GuiNow.Of(state, learned, more));
        view.Show(Items, targetAt);
        var before = learned;
        (showings, learned) = showings.Next(Items, nowMs, learned, more);
        if (!ReferenceEquals(before, learned))
        {
            Keep();
        }

        var says = string.Join(" | ", Items.Where(i => i.Kind is not (GuiKind.Dots or GuiKind.Ability)).Select(Told));
        if (says != told)
        {
            told = says;
            GD.Print($"screen: {(says.Length == 0 ? "nothing" : says)}");
        }
    }

    /// <summary>Moves the target's corners between two states.</summary>
    /// <param name="targetAt">Where the target is seen.</param>
    public void Follow(Rect2 targetAt) => view.Show(Items, targetAt);

    // The words with the seconds left out, which count by themselves: a line for each change, and not one each second.
    private static string Told(GuiItem item)
    {
        var key = item.Key.Length > 0 ? $"[{item.Key}] " : "";
        var says = item.KeySays.Length > 0 ? item.KeySays + " " : "";
        IEnumerable<string> words = item.Action.Length > 0
            ? [item.Title, item.Reach, .. item.Facts, says + key + item.Action]
            : [says + key + item.Title, .. item.Facts];
        var aside = item.AsideKey.Length > 0 ? $"[{item.AsideKey}] {item.Aside}" : item.Aside;
        return Seconds().Replace(string.Join(", ", words.Append(aside).Where(w => w.Length > 0)), "# s");
    }

    [GeneratedRegex(@"\d+ s\b")]
    private static partial Regex Seconds();

    private void Keep()
    {
        using var to = Godot.FileAccess.Open(file, Godot.FileAccess.ModeFlags.Write);
        if (to is null)
        {
            GD.Print($"screen: what has been shown cannot be kept in {file}: {Godot.FileAccess.GetOpenError()}");
            return;
        }

        to.StoreString(learned.ToText());
    }
}
