namespace Gametest.Rules.Gui;

/// <summary>What is held on the keyboard while the mouse button goes down on a stack.</summary>
public enum StackKeys : byte
{
    /// <summary>Nothing, or both of the two: a plain click.</summary>
    None,

    /// <summary>Shift.</summary>
    Shift,

    /// <summary>Ctrl.</summary>
    Ctrl,
}

/// <summary>What a click on a stack does.</summary>
public enum StackDo
{
    /// <summary>Nothing but what pointing at it does: it is chosen.</summary>
    Nothing,

    /// <summary>It goes straight over to the other side, as a drag there does (<see cref="GuiMatch.ToCross"/>).</summary>
    Crosses,
}

/// <summary>
/// What a click means on a stack, by what is held with it, for every window with things: it knows squares and sides, and nothing of
/// what stands beside the bag. A click is down and up on the same square (<see cref="BagHand.ClickedSquare"/>).
/// </summary>
public static class StackPress
{
    /// <summary>What is held, as the press itself tells it.</summary>
    /// <param name="shift">Whether Shift is.</param>
    /// <param name="ctrl">Whether Ctrl is.</param>
    public static StackKeys With(bool shift, bool ctrl) => shift == ctrl ? StackKeys.None : shift ? StackKeys.Shift : StackKeys.Ctrl;

    /// <summary>What a click does. What a drag would not move it does not either.</summary>
    /// <param name="sees">What the client knows, as the screen shows it.</param>
    /// <param name="spot">The square that was clicked, by <see cref="Spots"/>.</param>
    /// <param name="with">What was held when the button went down.</param>
    public static StackDo Of(ClientSees sees, int spot, StackKeys with)
    {
        if (with != StackKeys.Shift)
        {
            return StackDo.Nothing;
        }

        var state = GuiMatch.StateOf(sees);
        return GuiNow.LiesAt(state, spot) is { } lies && GuiNow.MayCross(state, lies) ? StackDo.Crosses : StackDo.Nothing;
    }
}
