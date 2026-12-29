namespace Gametest.Rules.Gui;

/// <summary>
/// The mouse button in the open bag: down on one square and up on another is a drag, and what it does is <see cref="BagDrop"/>'s
/// to say. The squares are those of <see cref="Spots"/>. It keeps too what is asked about, whether it is to be thrown away: only the
/// key E says yes, and a press of the button, <see cref="LetGo"/> and that the thing is gone all say no; moving the mouse says
/// nothing. Not thread-safe.
/// </summary>
public sealed class BagHand
{
    private int? held;

    // What lay in the square that is held, or what can be thrown away of the one asked about, when that was first seen; null until then.
    private BagSlot? was;

    /// <summary>The square that the button went down on and is held from, or null; whether anything lies there is not known before <see cref="Look"/>.</summary>
    public int? Held => held;

    /// <summary>The square that is asked about, or null when nothing is asked.</summary>
    public int? Asked { get; private set; }

    /// <summary>The square that is to be chosen: what is held or asked about stays the chosen one, whatever the pointer goes over.</summary>
    /// <param name="under">The square under the pointer, or null for outside them.</param>
    public int? Chooses(int? under) => held ?? Asked ?? under;

    /// <summary>The button goes down on a window: a question is answered with no by it, also between the squares. A press beside the windows is the world's, and is not told here.</summary>
    /// <param name="slot">The square under the pointer, or null for none of them.</param>
    public void Down(int? slot) => (held, Asked, was) = (slot, null, null);

    /// <summary>It is asked whether what lies in a square of the bag is to be thrown away for good (<see cref="DropDoes.AsksToThrow"/>).</summary>
    /// <param name="spot">The square.</param>
    /// <param name="sees">What the client knows, as it was when it was let go.</param>
    public void Asks(int spot, ClientSees sees) => (held, Asked, was) = (null, spot, GuiMatch.GoesAway(sees, spot));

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

    private static bool IsSomeOf(BagSlot was, BagSlot now) => was.Kind is null ? now.Kind is null : was.Ids.Any(now.Ids.Contains);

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

    /// <summary>Whatever is held is let go where it lay, and what is asked about is kept: the bag has closed, another window has the keys, the wheel was rolled (<see cref="WheelDo.Keep"/>), or the yes has been said and sent.</summary>
    public void LetGo() => (held, Asked, was) = (null, null, null);
}
