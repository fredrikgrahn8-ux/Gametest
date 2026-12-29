namespace Gametest.Rules;

/// <summary>What the gateway is to do when a player's window or body has come, gone or moved (<see cref="WindowAndBody"/>).</summary>
public enum GatewayDoes
{
    /// <summary>Nothing.</summary>
    Nothing,

    /// <summary>Ask the world module where the player is to be: there is no body, and a window that waits.</summary>
    AskWorld,

    /// <summary>Tell the body's cell server that a window is back, with the window's number.</summary>
    TellBack,

    /// <summary>Tell the body's cell server that nobody sits there.</summary>
    TellLeft,

    /// <summary>Let the window go: its player has logged out.</summary>
    LetGo,
}

/// <summary>
/// A player at the gateway: its window, and its body on a cell server. Either may be there without the other (step E6): a body
/// stands on when its window is gone, and a window waits while the world is asked. It has no network and no clock; the gateway's
/// one loop tells it what happens, and does what it answers. One per player, for as long as the gateway runs, so that a window's
/// number is never another's.
/// </summary>
public sealed class WindowAndBody
{
    private bool isWelcomed;

    /// <summary>Gets the number of the present window, or of the last one: it counts up with each; 0 before the first.</summary>
    public int Window { get; private set; }

    /// <summary>Gets a value indicating whether there is a window.</summary>
    public bool HasWindow { get; private set; }

    /// <summary>Gets a value indicating whether there is a body on some cell server, as far as the gateway has heard.</summary>
    public bool HasBody { get; private set; }

    /// <summary>Gets a value indicating whether somebody sits at the body: there is a window, and its body's cell server has welcomed it.</summary>
    public bool IsPlaying => HasWindow && isWelcomed;

    /// <summary>The player has a new window; one it had is no longer its window.</summary>
    /// <returns>What is to be done.</returns>
    public GatewayDoes Opened()
    {
        Window++;
        (HasWindow, isWelcomed) = (true, false);
        return HasBody ? GatewayDoes.TellBack : GatewayDoes.AskWorld;
    }

    /// <summary>A window is closed, or its line has broken.</summary>
    /// <param name="window">Its number; one older than the present changes nothing.</param>
    /// <returns>What is to be done.</returns>
    public GatewayDoes Closed(int window)
    {
        if (!HasWindow || window != Window)
        {
            return GatewayDoes.Nothing;
        }

        HasWindow = false;
        return HasBody ? GatewayDoes.TellLeft : GatewayDoes.Nothing;
    }

    /// <summary>The body is on another cell server than before, which knows of the window only what the one before knew.</summary>
    /// <returns>What is to be done.</returns>
    public GatewayDoes BodyMoved()
    {
        HasBody = true;
        return !HasWindow ? GatewayDoes.TellLeft : isWelcomed ? GatewayDoes.Nothing : GatewayDoes.TellBack;
    }

    /// <summary>The cell server that has the body says that it is gone.</summary>
    /// <param name="window">
    /// The window that this is the answer to, when the server knew of no body as that one was back; 0 when a body went. An answer to
    /// an older window, or to one that has its welcome since, changes nothing.
    /// </param>
    /// <returns>What is to be done.</returns>
    public GatewayDoes BodyGone(int window = 0)
    {
        if (!HasBody || (window != 0 && (window != Window || isWelcomed)))
        {
            return GatewayDoes.Nothing;
        }

        HasBody = false;
        if (!HasWindow)
        {
            return GatewayDoes.Nothing;
        }

        if (!isWelcomed)
        {
            return GatewayDoes.AskWorld;
        }

        HasWindow = false;
        return GatewayDoes.LetGo;
    }

    /// <summary>The world has let the player in: there is a body.</summary>
    public void Joined() => HasBody = true;

    /// <summary>
    /// Whether something from the player's cell server goes to its window. The first that does is the welcome that carries the
    /// window's own number: what comes before that was meant for an older one. A second welcome of the same window, as when its body
    /// was handed over in that moment and both cell servers heard of the window, is not delivered.
    /// </summary>
    /// <param name="window">The number that it carries; 0 for none.</param>
    /// <returns>Whether it is delivered.</returns>
    public bool Delivers(int window)
    {
        if (!HasWindow || !HasBody || (window == 0) != isWelcomed)
        {
            return false;
        }

        isWelcomed |= window == Window;
        return isWelcomed;
    }
}
