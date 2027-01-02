namespace Gametest.Rules.Gui;

/// <summary>
/// The mouse button in the open bag: down on one square and up on another is a drag, and what it does is <see cref="BagDrop"/>'s
/// to say. The squares are those of <see cref="Spots"/>. Down and up on the same button of a window is a click on it, which is all that
/// answers a question. It keeps too what is asked about, whether it is to be thrown away: that stands until it is answered, and
/// <see cref="LetGo"/> and that the thing is gone both say no; no key says yes, and the wheel, the mouse's way and a press beside the
/// buttons say nothing. Not thread-safe.
/// </summary>
public sealed class BagHand
{
    private int? held;

    // What was held on the keyboard when the button went down on it.
    private StackKeys heldWith;

    // The button that the mouse button went down on, and when what the buttons are for last changed.
    private int? pressed;

    // What the pointer was seen on in the last picture, since what the buttons are for last changed.
    private int? shown;
    private long changedAtMs = long.MinValue / 2;

    // What lay in the square that is held, or what can be thrown away of the one asked about, when that was first seen; null until then.
    private BagSlot? was;

    /// <summary>
    /// The keys that would take what is asked about out of its square, or another part of it, and the question with it: F shuts the bag to
    /// work, H and U take a thing out, R gives one away, and the lamp takes a cell. They wait, and each takes a new press after the answer.
    /// </summary>
    public static IReadOnlyList<string> WaitForTheAnswer { get; } = ["work", "hand", "wear", "give", "lamp"];

    /// <summary>Whether a key does what it does: all of them do but <see cref="WaitForTheAnswer"/> while something is asked, which stands until it is answered.</summary>
    /// <param name="action">The key's action.</param>
    public bool Hears(string action) => Asked is null || !WaitForTheAnswer.Contains(action);

    /// <summary>A picture is made. Only a button that the pointer was seen on can be pressed, but for Take all under one that stands still (<see cref="Down"/>): what is read in one go after a picture that stood still, or while the pointer was hidden, was aimed at nothing.</summary>
    /// <param name="at">The place under the pointer in it, or null for none, and for a pointer that is not seen.</param>
    public void Shows(int? at) => shown = at;

    /// <summary>The square that the button went down on and is held from, or null; whether anything lies there is not known before <see cref="Look"/>.</summary>
    public int? Held => held;

    /// <summary>The square that is asked about, or null when nothing is asked.</summary>
    public int? Asked { get; private set; }

    /// <summary>The square that is to be chosen: what is held or asked about stays the chosen one, whatever the pointer goes over.</summary>
    /// <param name="under">The square under the pointer, or null for outside them.</param>
    public int? Chooses(int? under) => held ?? Asked ?? under;

    /// <summary>What the pointer is seen to point at: not Take all while a square is held, for letting it go there does nothing.</summary>
    /// <param name="under">The place under the pointer, or null for none.</param>
    public int? PointsAt(int? under) => held is not null && under == Spots.TakeAll ? null : under;

    /// <summary>The button goes down on a window. While something is asked nothing is lifted, and Confirm counts only under a pointer that has moved since the question came. A press beside the windows is the world's, and is not told here.</summary>
    /// <param name="slot">The place under the pointer, or null for none of them.</param>
    /// <param name="nowMs">The time.</param>
    /// <param name="hasMoved">Whether the pointer has been moved since what is under it last changed (<see cref="PointerRests.HasMoved"/>).</param>
    /// <param name="with">What is held on the keyboard then: that counts, whatever is let go before the button.</param>
    public void Down(int? slot, long nowMs, bool hasMoved, StackKeys with = StackKeys.None)
    {
        var isButton = slot is { } at && Spots.IsButton(at);
        var isBehindTheQuestion = Asked is not null && slot == Spots.TakeAll;

        // To throw away is for good: Confirm wants a click that is meant for it, and not one that it came up under. Take all under a pointer that stands
        // still was never shown as pointed at, and counts as the squares do.
        var isMeant = slot == Spots.Confirm ? hasMoved && slot == shown : slot == shown || (slot == Spots.TakeAll && !hasMoved);
        pressed = isButton && !isBehindTheQuestion && isMeant && nowMs - changedAtMs >= EKey.AfterChoiceMs ? slot : null;
        if (Asked is null)
        {
            (held, heldWith, was) = (isButton ? null : slot, with, null);
        }
    }

    /// <summary>It is asked whether what lies in a square of the bag is to be thrown away for good (<see cref="DropDoes.AsksToThrow"/>).</summary>
    /// <param name="spot">The square.</param>
    /// <param name="sees">What the client knows, as it was when it was let go.</param>
    /// <param name="nowMs">The time.</param>
    public void Asks(int spot, ClientSees sees, long nowMs)
    {
        (held, Asked, was) = (null, spot, GuiMatch.GoesAway(sees, spot));
        Changed(nowMs);
    }

    /// <summary>
    /// What the buttons are for is new, or another: a press from before it is no click any more, and neither is one within
    /// <see cref="EKey.AfterChoiceMs"/> of it, since nobody has read it then; and the pointer has to be seen on it anew (<see cref="Shows"/>), and for Confirm to be moved.
    /// </summary>
    /// <param name="nowMs">The time.</param>
    public void Changed(long nowMs) => (pressed, shown, changedAtMs) = (null, null, nowMs);

    /// <summary>The button goes up. This is asked before <see cref="Up"/>.</summary>
    /// <param name="upOn">The place under the pointer, or null for none.</param>
    /// <returns>The button that it both went down on and came up on; null for every other place, and for a press that was no click.</returns>
    public int? Clicked(int? upOn)
    {
        var button = pressed;
        pressed = null;
        return button == upOn ? button : null;
    }

    /// <summary>The button goes up. This is asked after <see cref="Clicked"/> and before <see cref="Up"/>.</summary>
    /// <param name="upOn">The place under the pointer, or null for none.</param>
    /// <returns>The square that it both went down on and came up on, with what was held at the press; null for a drag, for a button, when what lay there has been let go, and while something is asked.</returns>
    public (int Spot, StackKeys With)? ClickedSquare(int? upOn) => Asked is null && held is { } at && at == upOn ? (at, heldWith) : null;

    /// <summary>
    /// What the client knows now: what is held is let go when it is gone from its square, and nothing is asked any more when what
    /// was asked about is not just what it was, so that no yes is for something else: also when the lamp takes another cell of it.
    /// </summary>
    /// <param name="sees">What the client knows.</param>
    public void Look(ClientSees sees)
    {
        if ((held ?? Asked) is not { } at)
        {
            return;
        }

        var lies = Asked is null ? GuiMatch.LiesAt(sees, at) : GuiMatch.GoesAway(sees, at);
        was ??= lies;
        if (lies is null || was is null || !(Asked is null ? IsSomeOf(was, lies) : IsAllOf(was, lies)))
        {
            LetGo();
        }
    }

    /// <summary>Whether some of what lay in a square lies there still: ore, or one of the same things.</summary>
    /// <param name="was">What lay there.</param>
    /// <param name="now">What lies there now.</param>
    internal static bool IsSomeOf(BagSlot was, BagSlot now) => was.Kind is null ? now.Kind is null : was.Ids.Any(now.Ids.Contains);

    private static bool IsAllOf(BagSlot was, BagSlot now) => was.Ore == now.Ore && was.Ids.SequenceEqual(now.Ids);

    /// <summary>The button goes up.</summary>
    /// <param name="slot">The square under the pointer, or null for outside them.</param>
    /// <returns>The drag; null for a click, for outside, and after <see cref="LetGo"/>.</returns>
    public (int From, int To)? Up(int? slot)
    {
        var from = held;
        held = null;
        return from is { } f && slot is { } to && f != to ? (f, to) : null;
    }

    /// <summary>Whatever is held is let go where it lay, and what is asked about is kept: the bag has closed, another window has the keys, Esc was pressed, or the answer has been given.</summary>
    public void LetGo() => (held, Asked, was, pressed) = (null, null, null, null);
}
