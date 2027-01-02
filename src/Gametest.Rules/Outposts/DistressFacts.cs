using Gametest.Logic.Outposts;
using Gametest.Logic.Things;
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

    /// <summary>How long a call that was sent is waited for before it is taken for lost, in milliseconds.</summary>
    public const long AnswerMs = 2_000;

    private DistressNow? now;
    private long nowAtMs;
    private long? heldSinceMs;
    private bool wasDown;
    private long? sentAtMs;
    private long? lostFromMs;

    /// <summary>How it is with the player.</summary>
    public DistressState State => (DistressState)(now?.State ?? 0);

    /// <summary>Whether the server has told of it at all: only a world with the signal does.</summary>
    public bool IsTold => now is not null;

    /// <summary>Whether the player lies there, in a world with the signal: then E is the signal's and nothing else's.</summary>
    public bool IsDown => State != DistressState.Up;

    /// <summary>What the turns left are of, in server turns; 0 when the player is up.</summary>
    public int TurnsWhole => now?.TurnsWhole ?? 0;

    /// <summary>When the player woke in the outpost, in milliseconds; null when it has not.</summary>
    public long? WokeAtMs { get; private set; }

    /// <summary>Where the player's own backpack lies, the last it left, in centimetres; null when none does.</summary>
    public (int XCm, int ZCm)? Own => now is { Backpack: > 0 } n ? (n.XCm, n.ZCm) : null;

    /// <summary>The id of that backpack; 0 when none lies anywhere.</summary>
    public int OwnId => now?.Backpack ?? 0;

    /// <summary>The backpack within reach, whoever left it; null when none is.</summary>
    public BackpackNear? Near { get; private set; }

    /// <summary>What came of the last press at a backpack, and when, in milliseconds; null before the first.</summary>
    public (Emptied What, long AtMs)? Taken { get; private set; }

    /// <summary>
    /// What stopped the rest at that press, of the two that want room: it is said for as long as the press is news, and is kept from the first
    /// picture where it is so in the bag, which comes behind the word of what was taken. Null while there is none, and it is asked of the bag as it is.
    /// </summary>
    public BackpackFit? NoMore { get; private set; }

    /// <summary>Once a picture: what more ore the bag lacks now, by the server's count of it (<see cref="Gui.GuiMatch.WhyNoMoreOre"/>).</summary>
    /// <param name="noMore">Why no more goes in; it fits while more does.</param>
    public void LookAtBag(BackpackFit noMore)
    {
        if (NoMore is null && Taken is { What: var told } && ((EmptiedStays)told.Stays).HasFlag(EmptiedStays.Room) && (noMore != BackpackFit.Fits || told.What != (byte)EmptiedWhat.Took))
        {
            NoMore = noMore == BackpackFit.NoSlot ? BackpackFit.NoSlot : BackpackFit.TooHeavy;
        }
    }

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
                (Taken, NoMore) = ((emptied, nowMs), null);
                break;
        }
    }

    /// <summary>The server turns left until the player wakes; 0 when it is up, and when it is due and the ledger has not booked it yet.</summary>
    /// <param name="nowMs">The time, in milliseconds.</param>
    /// <returns>The turns.</returns>
    public int TurnsLeft(long nowMs) =>
        now is null ? 0 : (int)Math.Max(0, now.TurnsLeft - ((nowMs - nowAtMs) / TurnClock.TurnMilliseconds));

    /// <summary>
    /// Looks at E, every frame: held for <see cref="DistressSignal.HoldSeconds"/> while the player lies there and the server has
    /// not said that it has called, it is the call. A key that was down already when the player fell counts from when it is let
    /// go and pressed again, and so does one that has just called: a call may be lost with the cell server it was sent to, and
    /// a new hold sends it again. The server counts the first that it gets.
    /// </summary>
    /// <param name="down">Whether the key is down, and this window's.</param>
    /// <param name="nowMs">The time, in milliseconds.</param>
    /// <returns>The call to send, once a hold; else null.</returns>
    public CallForHelp? Key(bool down, long nowMs)
    {
        var pressed = down && !wasDown;
        wasDown = down;
        if (!down || State != DistressState.Down)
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

        (heldSinceMs, sentAtMs, lostFromMs) = (null, nowMs, nowMs + AnswerMs);
        return new CallForHelp();
    }

    /// <summary>Whether a call has just been sent and nobody has said yet that it is down, or has called, since.</summary>
    /// <param name="nowMs">The time, in milliseconds.</param>
    /// <returns>True until the server speaks, and for <see cref="AnswerMs"/> at most.</returns>
    public bool IsCalling(long nowMs) => State == DistressState.Down && sentAtMs is { } sent && nowMs - sent < AnswerMs;

    /// <summary>
    /// Whether the last call was lost with the cell server it was sent to, so that it takes a new hold: nobody has answered it, and
    /// that another server says since that the player is down is no answer; or it was answered, and that server fell before it
    /// had saved it, so that the next one says that the player is just down again.
    /// </summary>
    /// <param name="nowMs">The time, in milliseconds.</param>
    /// <returns>True from <see cref="AnswerMs"/> after the call, or at once when it was answered, until the next is sent or the player is no longer just down.</returns>
    public bool WasLost(long nowMs) => State == DistressState.Down && nowMs >= lostFromMs;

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
            (heldSinceMs, lostFromMs) = (null, State == DistressState.Called && told.State == (byte)DistressState.Down ? nowMs : null);
        }

        (now, nowAtMs, sentAtMs) = (told, nowMs, null);
    }
}
