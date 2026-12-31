namespace Gametest.Rules.Gui;

/// <summary>
/// What a pointer that stands still is on. The squares of the open bag move under it: it opens or shuts, what is said at the top pushes it
/// down, a thing goes over. What slid in under the pointer was never pointed at, so where it is counts only once it has moved since then. Not thread-safe.
/// </summary>
public sealed class PointerRests
{
    /// <summary>Where the pointer is, in the window's pixels; null while it has not moved since the squares last did, and is on nothing.</summary>
    public (float X, float Y)? At { get; private set; }

    /// <summary>The hand has moved it.</summary>
    /// <param name="x">Where it is, from the left.</param>
    /// <param name="y">From the top.</param>
    public void Moved(float x, float y) => At = (x, y);

    /// <summary>The squares are others than they were: they have opened, shut or moved, a thing has gone over, or the wheel has chosen.</summary>
    public void Shifted() => At = null;
}
