namespace Gametest.Rules.Camera;

/// <summary>
/// The pointer that is put back after a drag. The engine tells of it as of a move of the hand, and only with the next picture: a button that goes down before that is told where the drag held the pointer, and the way back would turn the view.
/// </summary>
public sealed class PointerPutBack
{
    /// <summary>So many pictures it is waited for.</summary>
    public const int Pictures = 3;

    private float putX;
    private float putY;
    private int picturesLeft;

    /// <summary>It is put there.</summary>
    /// <param name="x">From the left.</param>
    /// <param name="y">From the top.</param>
    public void To(float x, float y) => (putX, putY, picturesLeft) = (x, y, Pictures);

    /// <summary>A picture has gone.</summary>
    public void Picture() => picturesLeft = Math.Max(0, picturesLeft - 1);

    /// <summary>Where a button went down or came up.</summary>
    /// <param name="x">Where it is told to have been, from the left.</param>
    /// <param name="y">From the top.</param>
    /// <returns>Where the pointer is put, until that is seen.</returns>
    public (float X, float Y) Place(float x, float y) => picturesLeft > 0 ? (putX, putY) : (x, y);

    /// <summary>How far the hand moved the pointer.</summary>
    /// <param name="x">Where it is now, from the left.</param>
    /// <param name="y">From the top.</param>
    /// <param name="dx">How far it is told to have gone, to the right.</param>
    /// <param name="dy">And down.</param>
    /// <returns>That, without its own way back.</returns>
    public (float X, float Y) Moved(float x, float y, float dx, float dy)
    {
        // The move that brings it nearer to that place than the move is long is the one that went there.
        var (restX, restY) = (x - putX, y - putY);
        if (picturesLeft == 0 || (restX * restX) + (restY * restY) >= (dx * dx) + (dy * dy))
        {
            return (dx, dy);
        }

        picturesLeft = 0;
        return (restX, restY);
    }
}
