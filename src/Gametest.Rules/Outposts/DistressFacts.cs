using Gametest.Logic.Outposts;
using Gametest.Rules.Protocol;

namespace Gametest.Rules;

/// <summary>
/// What a client knows of its own distress signal: the newest the server said, how long is left, how far the key has been held
/// and where its backpack lies. Figures and no words; those are <see cref="DistressText"/>'s, and the new screen's own. It reads
/// no clock. Not thread-safe.
/// </summary>
public sealed class DistressFacts
{
    /// <summary>How long the waking, and what came of an emptying, is news, in milliseconds.</summary>
    public const long NewsMs = 8_000;

    private DistressNow? now;
    private long nowAtMs;
    private long? heldSinceMs;
    private bool wasDown;
    private bool hasCalled;

    /// <summary>How it is with the player.</summary>
    public DistressState State => (DistressState)(now?.State ?? 0);

    /// <summary>Whether the player lies there, in a world with the signal: then E is the signal's and nothing else's.</summary>
    public bool IsDown => State != DistressState.Up;

    /// <summary>What the turns left are of, in server turns; 0 when the player is up.</summary>
    public int TurnsWhole => now?.TurnsWhole ?? 0;

    /// <summary>When the player woke in the outpost, in milliseconds; null when it has not.</summary>
    public long? WokeAtMs { get; private set; }

    /// <summary>Where the player's own backpack lies, the last it left, in centimetres; null when none does.</summary>
    public (int XCm, int ZCm)? Own => now is { Backpack: > 0 } n ? (n.XCm, n.ZCm) : null;

    /// <summary>The backpack within reach, whoever left it; null when none is.</summary>
    public BackpackNear? Near { get; private set; }

    /// <summary>What came of the last press at a backpack, and when, in milliseconds; null before the first.</summary>
    public (Emptied What, long AtMs)? Taken { get; private set; }

    /// <summary>Takes a message from the server; one that is not of this changes nothing.</summary>
    /// <param name="message">The message.</param>
    /// <param name="nowMs">The time, in milliseconds.</param>
    public void Take(IMessage message, long nowMs)
    {
        switch (message)
        {
            case DistressNow told:
                Take(told, nowMs);
                break;
            case BackpackNear near:
                Near = near.Backpack > 0 ? near : null;
                break;
            case Emptied emptied:
                Taken = (emptied, nowMs);
                break;
        }
    }

    /// <summary>The server turns left until the player wakes; 0 when it is up, and when it is due and the ledger has not booked it yet.</summary>
    /// <param name="nowMs">The time, in milliseconds.</param>
    /// <returns>The turns.</returns>
    public int TurnsLeft(long nowMs) =>
        now is null ? 0 : (int)Math.Max(0, now.TurnsLeft - ((nowMs - nowAtMs) / TurnClock.TurnMilliseconds));

    /// <summary>
    /// Looks at E, every frame: held for <see cref="DistressSignal.HoldSeconds"/> while the player lies there and has not called, it
    /// is the call. A key that was down already when the player fell counts from when it is let go and pressed again.
    /// </summary>
    /// <param name="down">Whether the key is down, and this window's.</param>
    /// <param name="nowMs">The time, in milliseconds.</param>
    /// <returns>The call to send, once; else null.</returns>
    public CallForHelp? Key(bool down, long nowMs)
    {
        var pressed = down && !wasDown;
        wasDown = down;
        if (!down || State != DistressState.Down || hasCalled)
        {
            heldSinceMs = null;
            return null;
        }

        if (pressed)
        {
            heldSinceMs = nowMs;
        }

        if (HoldShare(nowMs) < 1)
        {
            return null;
        }

        (heldSinceMs, hasCalled) = (null, true);
        return new CallForHelp();
    }

    /// <summary>How far the hold has come, 0 to 1.</summary>
    /// <param name="nowMs">The time, in milliseconds.</param>
    /// <returns>The share.</returns>
    public double HoldShare(long nowMs) =>
        heldSinceMs is { } since ? Math.Clamp((nowMs - since) / (DistressSignal.HoldSeconds * 1_000.0), 0, 1) : 0;

    // One who comes back after closing the window is told that it is down, or up: only from down to up is it a waking.
    private void Take(DistressNow told, long nowMs)
    {
        if (IsDown && told.State == (byte)DistressState.Up)
        {
            WokeAtMs = nowMs;
        }

        if (told.State != (byte)State)
        {
            (heldSinceMs, hasCalled) = (null, false);
        }

        (now, nowAtMs) = (told, nowMs);
    }
}
