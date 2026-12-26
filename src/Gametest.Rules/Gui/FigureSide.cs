namespace Gametest.Rules.Gui;

/// <summary>
/// On which side of the picture's middle the player's own figure stands, so that the card can stand on the other. It is
/// asked of where the figure is seen, and not of which camera is chosen, since a wall can move that too.
/// </summary>
public sealed class FigureSide
{
    /// <summary>
    /// So far to the right of the middle the figure stands in the right half, in shares of the window's height. Over the left
    /// shoulder it stands at 0.11 to 0.29, by how near the camera is; with the usual camera at 0.
    /// </summary>
    public const double IsRightFrom = 0.07;

    /// <summary>So near the middle it no longer does. Between the two the card stays where it is, and does not flicker.</summary>
    public const double IsBackAt = 0.04;

    private bool isRight;

    /// <summary>Looks where the figure is now, as the engine counts: from the left of the picture.</summary>
    /// <param name="seen">Its middle, and the picture's width and height; null while it is not seen, which changes nothing.</param>
    /// <returns>Whether it stands in the right half.</returns>
    public bool Look((double X, double Width, double Height)? seen) => Look(seen is { } at ? (at.X - (at.Width / 2)) / at.Height : (double?)null);

    /// <summary>Looks where the figure is now.</summary>
    /// <param name="at">Its middle, in shares of the window's height to the right of the window's; null while it is not seen, which changes nothing.</param>
    /// <returns>Whether it stands in the right half.</returns>
    public bool Look(double? at)
    {
        isRight = at is { } share ? share > (isRight ? IsBackAt : IsRightFrom) : isRight;
        return isRight;
    }
}
