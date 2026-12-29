using Gametest.Logic.Outposts;
using Gametest.Rules.Camera;
using Gametest.Rules.Protocol;

namespace Gametest.Rules.Gui;

/// <summary>What the client sends for the way out in a frame.</summary>
public enum LeavingDoes
{
    /// <summary>Nothing.</summary>
    Nothing,

    /// <summary>The ask to log out.</summary>
    Ask,

    /// <summary>That the player stays.</summary>
    Stay,
}

/// <summary>What is left to a window that has no connection, when it offers the way back in.</summary>
public enum GuiOut
{
    /// <summary>The player has logged out.</summary>
    LoggedOut,

    /// <summary>The line was lost.</summary>
    Lost,
}

/// <summary>The way out as it stands (<see cref="LeavingFacts"/>).</summary>
/// <param name="SecondsHere">The seconds that it takes where the player stands, 0 for at once; null while no card is up, for one who has only just come back.</param>
/// <param name="SecondsLeft">The seconds until the player is gone, or null while nothing counts.</param>
/// <param name="Held">How far the key has been held, 0 to 1.</param>
/// <param name="ReadyInSeconds">The seconds until one who has just come back works and shoots again, 0 for everybody else.</param>
public sealed record GuiLeaving(int? SecondsHere, int? SecondsLeft, double Held, int ReadyInSeconds);

/// <summary>
/// What a client knows of its way out: what the server said last, whether the card is up, and how far the key has been held. In a
/// world without the rule the server never tells of it, and then there is no card. It reads no clock. Not thread-safe.
/// </summary>
public sealed class LeavingFacts
{
    /// <summary>How long an ask that was sent is waited for before it is taken for lost, in milliseconds.</summary>
    public const long AnswerMs = 2_000;

    // The presses that do nothing in the world: they change how one walks, what one sees or which window has the keys, or are the
    // machine's own, as the volume and the picture of the screen, which reach the game all the same. Esc and Start are Escape's
    // own. The gamepad's are those that stand for the same (project.godot): Back is F1, and the shoulders are not among them.
    private static readonly HashSet<string> quiet = new(StringComparer.Ordinal)
    {
        "Shift", "Ctrl", "Alt", "Meta", "Escape", "WheelUp", "WheelDown", "WheelLeft", "WheelRight",
        "Volumeup", "Volumedown", "Volumemute", "Mediaplay", "Mediastop", "Mediaprevious", "Medianext", "Mediarecord", "Print", "Sysreq",
        "PadStart", "PadBack", "PadLeftStick", "PadB", "PadDpadUp", "PadDpadDown",
    };

    private LeavingNow? now;
    private bool stays;
    private bool wasDown;
    private long? heldSinceMs;
    private long? askedAtMs;
    private long lookedAtMs;

    /// <summary>Whether the card is up and nothing counts yet.</summary>
    public bool IsUp { get; private set; }

    /// <summary>Whether Esc is the way out's own now: the card is up, it counts, or the ask is made and not answered.</summary>
    public bool TakesEscape => IsUp || Counts || askedAtMs is not null;

    private bool Counts => now is { SecondsHere: >= 0, LeavesAt: > 0 };

    /// <summary>Takes what the server says. The card goes when it begins to count, and for one who is down.</summary>
    /// <param name="now">The message.</param>
    public void Take(LeavingNow now)
    {
        ArgumentNullException.ThrowIfNull(now);
        this.now = now;
        if (Counts || now.SecondsHere < 0)
        {
            Close();
        }
    }

    /// <summary>The key Esc: it shows the card and takes it away, and once the ask is made it says that the player stays.</summary>
    /// <param name="hasPlace">Whether the screen has a place for the card; without one it is not shown.</param>
    public void Escape(bool hasPlace = true)
    {
        if (now is not { SecondsHere: >= 0 })
        {
            return;
        }

        stays = Counts || askedAtMs is not null;
        var shows = !stays && !IsUp && hasPlace;
        Close();
        IsUp = shows;
    }

    /// <summary>
    /// Any press but Esc: once the ask is made it says that the player stays, whatever else it does. Not one that does nothing in
    /// the world: Shift, Ctrl and Alt, the keys F1 and on, the wheel, the volume and Print Screen.
    /// </summary>
    /// <param name="button">The key's or the button's name as the engine has it, the gamepad's with "Pad" before it.</param>
    public void Press(string button)
    {
        ArgumentNullException.ThrowIfNull(button);
        if ((Counts || askedAtMs is not null) && !quiet.Contains(button) && !(button is ['F', _, ..] && button.Skip(1).All(char.IsAsciiDigit)))
        {
            Close();
            stays = true;
        }
    }

    /// <summary>A press of a mouse button is one of these only where something comes of it, on a window: to turn the view is to look round, and one leaves all the same.</summary>
    /// <param name="does">What the press does.</param>
    public void Press(MouseDoes does)
    {
        if (does == MouseDoes.OnWindow)
        {
            Press("Left");
        }
    }

    /// <summary>
    /// Whether the server lets one who has come back shoot yet, as it asks itself (<c>Cell.Fire</c>): a shot is of the coming turn.
    /// </summary>
    /// <param name="turn">The server's turn.</param>
    /// <returns>True for one who has not come back.</returns>
    public bool MayShoot(uint turn) => now is null || turn + 1 >= now.ReadyAt;

    /// <summary>The card goes: a step, the backpack is opened, or the player is down. What counts goes on counting.</summary>
    public void Close() => (IsUp, heldSinceMs, askedAtMs) = (false, null, null);

    /// <summary>
    /// Looks at E, every frame. Held for <see cref="LogOut.HoldSeconds"/> from a press that was made with the card up, it is the
    /// ask, once: a key that was down already, for work or for a door, counts for nothing until it is let go and pressed again.
    /// </summary>
    /// <param name="eDown">Whether the key is down, and this window's.</param>
    /// <param name="nowMs">The time, in milliseconds.</param>
    /// <returns>What to send.</returns>
    public LeavingDoes Key(bool eDown, long nowMs)
    {
        var pressed = eDown && !wasDown;
        (wasDown, lookedAtMs) = (eDown, nowMs);
        askedAtMs = nowMs - askedAtMs < AnswerMs ? askedAtMs : null;
        if (stays)
        {
            stays = false;
            return LeavingDoes.Stay;
        }

        heldSinceMs = !IsUp || !eDown ? null : pressed && askedAtMs is null ? nowMs : heldSinceMs;
        if (heldSinceMs is null || Held < 1)
        {
            return LeavingDoes.Nothing;
        }

        (heldSinceMs, askedAtMs) = (null, nowMs);
        return LeavingDoes.Ask;
    }

    // It stands at its end from the ask to the answer, so that the card does not go back to its beginning meanwhile.
    private double Held => askedAtMs is not null ? 1
        : heldSinceMs is { } since ? Math.Clamp((lookedAtMs - since) / (LogOut.HoldSeconds * 1_000.0), 0, 1) : 0;

    /// <summary>What the screen needs of it.</summary>
    /// <param name="turn">The server's turn.</param>
    /// <returns>The state, or null when there is nothing to say.</returns>
    public GuiLeaving? State(uint turn)
    {
        if (now is null)
        {
            return null;
        }

        var ready = SecondsTo(now.ReadyAt, turn);
        return Counts ? new(now.SecondsHere, SecondsTo(now.LeavesAt, turn), 0, ready)
            : IsUp ? new(now.SecondsHere, null, Held, ready)
            : ready > 0 ? new(null, null, 0, ready)
            : null;
    }

    private static int SecondsTo(uint at, uint turn) => at > turn ? (int)Math.Ceiling((at - turn) * TurnClock.TurnMilliseconds / 1_000.0) : 0;
}
