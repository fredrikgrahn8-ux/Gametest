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
    private ScreenShown shown = ScreenShown.For(Learned.Nothing);
    private string file = "";
    private string told = "";
    private bool still;

    /// <summary>The squares of the open bag have come, gone or moved, whatever moved them: a pointer that stood still can be on another.</summary>
    public event Action? SquaresMove;

    /// <summary>What is on the screen now.</summary>
    public IReadOnlyList<GuiItem> Items => shown.Items;

    /// <summary>What is shown is there in the same frame, and does not come by degrees.</summary>
    /// <param name="atOnce">Whether it is so from now on.</param>
    public void ShowAtOnce(bool atOnce) => view.Still = still || atOnce;

    /// <summary>The screen of the player in a window of a test match, or in the only window.</summary>
    /// <param name="slot">The window, or null.</param>
    public static MatchScreen For(int? slot) => new() { Name = "Screen", file = slot is { } s and > 1 ? $"user://shown-{s}.txt" : "user://shown.txt" };

    public override void _Ready()
    {
        SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        MouseFilter = MouseFilterEnum.Ignore;
        AddChild(view);
        view.SquaresMove += () => SquaresMove?.Invoke();
        Resized += () => GuiPointer.Shape(Size);
        GuiPointer.Shape(Size);
        still = view.Still;
        shown = ScreenShown.For(Learned.Read(Godot.FileAccess.FileExists(file) ? Godot.FileAccess.GetFileAsString(file) : null));
    }

    /// <summary>Shows a state from now on. A line in the log says what changed, without its numbers.</summary>
    /// <param name="state">The state.</param>
    /// <param name="more">Whether Alt is held.</param>
    /// <param name="targetAt">Where the target is seen.</param>
    /// <param name="figureIsRight">Whether the player's own figure stands in the right half.</param>
    /// <param name="nowMs">The time in milliseconds.</param>
    /// <param name="markedAt">Where the marked thing is seen.</param>
    public void Show(GuiState state, bool more, Rect2 targetAt, bool figureIsRight, long nowMs, Rect2 markedAt = default)
    {
        view.FigureIsRight = figureIsRight;
        if (shown.Look(state, more, nowMs))
        {
            Keep();
        }

        view.Show(Items, targetAt, markedAt);

        var says = string.Join(" | ", Items.Where(i => i.Kind is not (GuiKind.Dots or GuiKind.Ability or GuiKind.Marked) && i.Slot != Spots.Slider && !IsOfTheChosen(i)).Select(Told));
        if (says != told)
        {
            told = says;
            GD.Print($"screen: {(says.Length == 0 ? "nothing" : says)}");
        }
    }

    /// <summary>Moves the target's corners and the marked thing's between two states.</summary>
    /// <param name="targetAt">Where the target is seen.</param>
    /// <param name="markedAt">Where the marked thing is seen.</param>
    public void Follow(Rect2 targetAt, Rect2 markedAt) => view.Show(Items, targetAt, markedAt);

    /// <summary>Says what the pointer in the open bag is on: the line that throws away shows it.</summary>
    /// <param name="spot">The place, by <see cref="Spots"/>, or null for none of them.</param>
    public void Point(int? spot) => view.PointsAt = spot;

    /// <summary>Shows what the pointer in the world is on, beside it, from now on.</summary>
    /// <param name="says">The words, in one line or two; null for none.</param>
    /// <param name="at">Where the pointer is.</param>
    /// <returns>Whether they are on the screen: beside other words there can be no room for them.</returns>
    public bool Points(string? says, Vector2 at) => view.ShowPointed(says, at) && Visible;

    /// <summary>Shows what hangs at the pointer, beside it, from now on.</summary>
    /// <param name="says">The words (<see cref="GuiNow.AtThePointer"/>); null for nothing.</param>
    /// <param name="at">Where the pointer is.</param>
    public void Hangs(string? says, Vector2 at) => view.ShowHangs(says, at);

    /// <summary>How far along the slider of the window that asks how many a place is, 0 to 1 (<see cref="BagSplit.ShareAt"/>).</summary>
    /// <param name="at">The place.</param>
    public float ShareAt(Vector2 at) => view.Places?.Splits?.ShareAt(at.X) ?? 0;

    /// <summary>What is at a place in the open bag, by <see cref="Spots"/>, or null for nothing.</summary>
    /// <param name="at">The place.</param>
    public int? SlotAt(Vector2 at) => view.SlotAt(at);

    /// <summary>Whether a place is on a window that is open: the bag, the silo beside it, or the rows of the locker or the bank. Beside them it is the world's.</summary>
    /// <param name="at">The place.</param>
    public bool IsOnWindow(Vector2 at) => Visible && view.IsOnWindow(at);

    // The chosen one's own line in the bag: the pointer goes over many on its way to one, and what is done with it says so itself.
    // The question whether it is to be thrown away, and the window that asks how many, are another matter.
    private bool IsOfTheChosen(GuiItem item) => item is { Kind: GuiKind.Bag, Slot: null, IsBeside: false, Key: not "B", Does: not (GuiDo.ThrowAway or GuiDo.HowMany) } && Items.Any(i => i.Slot is not null);

    // The words with the seconds left out, which count by themselves, and without the weight of what is typed: a line for each change, and not one each second or digit.
    private static string Told(GuiItem item)
    {
        var key = item.Key.Length > 0 ? $"[{item.Key}] " : "";
        var says = item.KeySays.Length > 0 ? item.KeySays + " " : "";
        IEnumerable<string> words = item.Action.Length > 0
            ? [item.Title, item.Reach, .. item.Facts, says + key + item.Action]
            : [says + key + item.Title, .. item.Does == GuiDo.HowMany ? [] : item.Facts];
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

        to.StoreString(shown.Learned.ToText());
    }
}
