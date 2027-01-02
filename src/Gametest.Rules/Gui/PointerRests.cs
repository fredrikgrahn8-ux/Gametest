namespace Gametest.Rules.Gui;

/// <summary>
/// What a pointer that stands still is on. The squares of the open bag move under it: it opens or shuts, what is said at the top pushes it
/// down, a thing goes over. What slid in under the pointer was never pointed at, so where it is counts only once it has moved since then, or when it is pressed after the squares have stood still long
/// enough to be seen. Not thread-safe.
/// </summary>
public sealed class PointerRests
{
    private long shiftedAtMs = long.MinValue / 2;

    /// <summary>Where the pointer is, in the window's pixels; null while it has not moved, or been pressed on squares that stand still, since they last moved, and is on nothing.</summary>
    public (float X, float Y)? At { get; private set; }

    /// <summary>Whether the hand has moved it since the squares last did; not when it was only pressed where it stood.</summary>
    public bool HasMoved { get; private set; }

    /// <summary>The hand has moved it.</summary>
    /// <param name="x">Where it is, from the left.</param>
    /// <param name="y">From the top.</param>
    public void Moved(float x, float y) => (At, HasMoved) = ((x, y), true);

    /// <summary>The squares are others than they were: they have opened, shut or moved, a thing has gone over, or the wheel has chosen.</summary>
    /// <param name="nowMs">The time.</param>
    public void Shifted(long nowMs) => (At, HasMoved, shiftedAtMs) = (null, false, nowMs);

    /// <summary>The button goes down, or up. It is there when it has been moved since the squares were, or they have stood still for <see cref="EKey.AfterChoiceMs"/>. That is no move: Confirm wants one (<see cref="BagHand.Down"/>).</summary>
    /// <param name="x">Where it is, from the left.</param>
    /// <param name="y">From the top.</param>
    /// <param name="nowMs">The time.</param>
    public void Pressed(float x, float y, long nowMs)
    {
        if (At is not null || nowMs - shiftedAtMs >= EKey.AfterChoiceMs)
        {
            At = (x, y);
        }
    }
}
