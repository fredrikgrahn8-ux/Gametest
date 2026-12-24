namespace Gametest.Rules;

/// <summary>
/// A key that acts when it is pressed and never by being held: one act for each time it goes down, however long it stays there
/// and whatever its player comes to meanwhile.
/// </summary>
public sealed class KeyPress
{
    private bool wasDown;

    /// <summary>Looks at the key, once a frame.</summary>
    /// <param name="down">Whether it is down.</param>
    /// <returns>True in the frame it went down in.</returns>
    public bool Pressed(bool down)
    {
        var pressed = down && !wasDown;
        wasDown = down;
        return pressed;
    }
}
