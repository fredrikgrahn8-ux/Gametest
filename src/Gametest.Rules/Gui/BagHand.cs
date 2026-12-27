namespace Gametest.Rules.Gui;

/// <summary>
/// The mouse button in the open bag: down on one slot and up on another moves what lies in the first. Whether anything lies
/// there is <see cref="BagSlots.Move"/>'s to say. Not thread-safe.
/// </summary>
public sealed class BagHand
{
    private int? held;

    /// <summary>The slot that the button went down on and is held from, or null; whether anything lies there is not known here.</summary>
    public int? Held => held;

    /// <summary>The slot that is to be chosen: what is held stays the chosen one, whatever the pointer goes over.</summary>
    /// <param name="under">The slot under the pointer, or null for outside them.</param>
    public int? Chooses(int? under) => held ?? under;

    /// <summary>The button goes down.</summary>
    /// <param name="slot">The slot under the pointer, or null for outside them.</param>
    public void Down(int? slot) => held = slot;

    /// <summary>The button goes up.</summary>
    /// <param name="slot">The slot under the pointer, or null for outside them.</param>
    /// <returns>The move; null for a click, for outside, and after <see cref="LetGo"/>.</returns>
    public (int From, int To)? Up(int? slot)
    {
        var from = held;
        held = null;
        return from is { } f && slot is { } to && f != to ? (f, to) : null;
    }

    /// <summary>Whatever is held is let go where it lay: the bag has closed, or another window has the keys.</summary>
    public void LetGo() => held = null;
}
