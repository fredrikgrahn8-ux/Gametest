using Gametest.Logic.Outposts;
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
/// <param name="SecondsHere">The seconds that it takes where the player stands, 0 for at once; <see cref="NoCard"/> while no card is up.</param>
/// <param name="SecondsLeft">The seconds until the player is gone, or null while nothing counts.</param>
/// <param name="Held">How far the key has been held, 0 to 1.</param>
/// <param name="ReadyInSeconds">The seconds until one who has just come back works and shoots again, 0 for everybody else.</param>
public sealed record GuiLeaving(int SecondsHere, int? SecondsLeft, double Held, int ReadyInSeconds)
{
    /// <summary>The <see cref="SecondsHere"/> of one who has only just come back, and has not asked for the way out.</summary>
    public const int NoCard = -1;
}

/// <summary>
/// What a client knows of its way out: what the server said last, whether the card is up, and how far the key has been held. In a
/// world without the rule the server never tells of it, and then there is no card. It reads no clock. Not thread-safe.
/// </summary>
public sealed class LeavingFacts
{
    /// <summary>How long an ask that was sent is waited for before it is taken for lost, in milliseconds.</summary>
    public const long AnswerMs = 2_000;

    private LeavingNow? now;
    private bool stays;
    private bool wasDown;
    private long? heldSinceMs;
    private long? askedAtMs;
    private long lookedAtMs;

    /// <summary>Whether the card is up and nothing counts yet.</summary>
    public bool IsUp { get; private set; }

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
    public void Escape()
    {
        if (now is not { SecondsHere: >= 0 })
        {
            return;
        }

        stays = Counts || askedAtMs is not null;
        var shows = !stays && !IsUp;
        Close();
        IsUp = shows;
    }

    /// <summary>The card goes: a click, a step, or the player is down. What counts goes on counting.</summary>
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
            : ready > 0 ? new(GuiLeaving.NoCard, null, 0, ready)
            : null;
    }

    private static int SecondsTo(uint at, uint turn) => at > turn ? (int)Math.Ceiling((at - turn) * TurnClock.TurnMilliseconds / 1_000.0) : 0;
}
