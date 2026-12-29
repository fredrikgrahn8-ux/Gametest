namespace Gametest.Rules.Camera;

/// <summary>Which mouse button.</summary>
public enum MouseSide
{
    /// <summary>The left one.</summary>
    Left,

    /// <summary>The right one.</summary>
    Right,
}

/// <summary>What the mouse buttons that are down do.</summary>
public enum MouseDoes
{
    /// <summary>The pointer is free.</summary>
    Nothing,

    /// <summary>The press belongs to a window of the interface.</summary>
    OnWindow,

    /// <summary>A drag that turns the camera alone; the pointer is hidden and held.</summary>
    Looks,

    /// <summary>A drag that turns the camera and the character; the pointer is hidden and held.</summary>
    Turns,
}

/// <summary>
/// What a press of a mouse button is, from the press over the moves to the release: a click in the world, a press on a window of the interface, or a drag that turns the view. The times are told to it, in milliseconds.
/// </summary>
public sealed class MouseHand
{
    /// <summary>A press that has been so far from where it went down is a drag, in pixels.</summary>
    public const float ClickPixels = 5;

    /// <summary>A button that has been down for so long is a drag, in milliseconds.</summary>
    public const long ClickMs = 250;

    /// <summary>A button that goes down so soon after the window got the focus is the press that gave it, in milliseconds.</summary>
    public const long FocusMs = 300;

    // The buttons that are down in the world. One that is down on a window is kept by itself, and a right one there not at all.
    private bool leftDown;
    private bool rightDown;
    private bool isOnWindow;
    private bool isDrag;
    private bool canClick;
    private long downAt;
    private long? focusedAt;

    // How far the pointer is from where the button went down.
    private float x;
    private float y;

    /// <summary>What the buttons do now. With <see cref="MouseDoes.Looks"/> and <see cref="MouseDoes.Turns"/> the pointer is hidden and held.</summary>
    public MouseDoes Does => isOnWindow ? MouseDoes.OnWindow : !isDrag ? MouseDoes.Nothing : rightDown ? MouseDoes.Turns : MouseDoes.Looks;

    /// <summary>Whether a button is down that does something here, also one that is not yet known for a click or a drag.</summary>
    public bool IsDown => leftDown || rightDown || isOnWindow;

    /// <summary>
    /// How much of the last move turns the view, in pixels: nothing where no drag does, and of the move that begins one only what lies beyond <see cref="ClickPixels"/>, so that a click never moves the view.
    /// </summary>
    public (float X, float Y) TurnsBy { get; private set; }

    /// <summary>The window got the focus.</summary>
    public void Focused(long nowMs) => focusedAt = nowMs;

    /// <summary>A button went down.</summary>
    /// <param name="side">Which one.</param>
    /// <param name="onWindow">Whether the pointer is on a window of the interface.</param>
    /// <param name="nowMs">When.</param>
    /// <returns>What the buttons do now.</returns>
    public MouseDoes Down(MouseSide side, bool onWindow, long nowMs)
    {
        // A window has the other button: this one does nothing until it goes down anew.
        if (isOnWindow)
        {
            return Does;
        }

        // A second button joins the first, wherever it is said to be: in a drag the engine reports it at the middle of the window.
        if (leftDown || rightDown)
        {
            canClick = false;
        }
        else
        {
            var gaveFocus = nowMs - focusedAt < FocusMs;
            if (onWindow && !gaveFocus)
            {
                isOnWindow = side == MouseSide.Left;
                return Does;
            }

            canClick = !gaveFocus;
            downAt = nowMs;
            (x, y) = (0, 0);
        }

        Hold(side, true);
        return Does;
    }

    /// <summary>The mouse moved.</summary>
    /// <returns>What the buttons do now.</returns>
    public MouseDoes Move(float dx, float dy, long nowMs)
    {
        var wasDrag = isDrag;
        x += dx;
        y += dy;
        var away = MathF.Sqrt((x * x) + (y * y));
        isDrag |= (leftDown || rightDown) && away >= ClickPixels;
        var beyond = Math.Max(0, 1 - (ClickPixels / away));
        TurnsBy = Look(nowMs) is not (MouseDoes.Looks or MouseDoes.Turns) ? (0, 0) : wasDrag ? (dx, dy) : (x * beyond, y * beyond);
        return Does;
    }

    /// <summary>Asked once a frame: a button that stands still becomes a drag after <see cref="ClickMs"/>.</summary>
    /// <returns>What the buttons do now.</returns>
    public MouseDoes Look(long nowMs)
    {
        isDrag |= (leftDown || rightDown) && nowMs - downAt >= ClickMs;
        return Does;
    }

    /// <summary>A button went up.</summary>
    /// <returns>Whether it was a click in the world.</returns>
    public bool Up(MouseSide side, long nowMs)
    {
        if (isOnWindow)
        {
            isOnWindow = side != MouseSide.Left;
            return false;
        }

        if (!(side == MouseSide.Left ? leftDown : rightDown))
        {
            return false;
        }

        Look(nowMs);
        var isClick = side == MouseSide.Left && canClick && !isDrag;
        Hold(side, false);
        isDrag &= leftDown || rightDown;
        return isClick;
    }

    /// <summary>The buttons are let go where their release is not seen: nothing is held any more, and nothing was a click.</summary>
    public void LetGo() => (leftDown, rightDown, isOnWindow, isDrag) = (false, false, false, false);

    private void Hold(MouseSide side, bool isDown)
    {
        if (side == MouseSide.Left)
        {
            leftDown = isDown;
        }
        else
        {
            rightDown = isDown;
        }
    }
}
