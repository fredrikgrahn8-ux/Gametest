using Gametest.Rules.Protocol;

namespace Gametest.Rules;

/// <summary>
/// What a client knows of a fall where one practises: the newest the server said (<see cref="TrialNow"/>), how long is left, what
/// hit and by whom, and when all were whole again. Figures and no words. It reads no clock. Not thread-safe.
/// </summary>
public sealed class TrialFacts
{
    /// <summary>For how long the place that goes with standing up is waited for, in milliseconds.</summary>
    public const long PlaceMs = 2_000;

    private TrialNow? now;
    private long nowAtMs;
    private long? upAtMs;

    // It has been told that it is up, and nothing has said since that its body is.
    private bool isBodyBehind;

    /// <summary>Whether the server has told of it at all: only a world where one practises does.</summary>
    public bool IsTold => now is not null;

    /// <summary>How it stands; <see cref="TrialState.Whole"/> before it is told.</summary>
    public TrialState State => (TrialState)(now?.State ?? 0);

    /// <summary>What the player fell by, while it lies there.</summary>
    public TrialHit What => (TrialHit)(now?.What ?? 0);

    /// <summary>The place number of who shot it, while it lies there; 0 when that is not known.</summary>
    public byte By => now?.By ?? 0;

    /// <summary>When all were whole again after a fall, in milliseconds; null before that, and from the next fall on.</summary>
    public long? WholeAtMs { get; private set; }

    /// <summary>Takes a message from the server; one that is not of this changes nothing.</summary>
    /// <param name="message">The message.</param>
    /// <param name="nowMs">The time, in milliseconds.</param>
    public void Take(IMessage message, long nowMs)
    {
        if (message is not TrialNow told)
        {
            return;
        }

        var lay = State == TrialState.Down;
        if (told.State == (byte)TrialState.Down)
        {
            // Told so again it is the same fall, and another cell server than the one it fell on does not know what the first one said.
            // Of a new fall nothing is known yet: nothing is said of a shot to one who is up.
            told = told with { What = told.What == 0 ? (byte)What : told.What, By = told.By == 0 ? By : told.By };
            (upAtMs, isBodyBehind) = (null, false);
        }
        else if (lay)
        {
            (upAtMs, isBodyBehind) = (nowMs, true);
        }

        WholeAtMs = told.State != (byte)TrialState.Whole ? null
            : State != TrialState.Whole ? nowMs
            : WholeAtMs;
        (now, nowAtMs) = (told, nowMs);
    }

    /// <summary>
    /// Whether the player lies there. How its body is comes with the positions, which may be lost or late, and before or after the word
    /// that it is up; its new place comes with that word. So it lies until it is told, and then no longer, whatever a condition from
    /// before says. It falls by whichever says so first. Before anything is told the body is gone by alone.
    /// </summary>
    /// <param name="bodyIsDown">Whether the newest condition is that of one who is down.</param>
    /// <returns>Whether it lies there.</returns>
    public bool Lies(bool bodyIsDown)
    {
        isBodyBehind &= bodyIsDown;
        return State == TrialState.Down || (bodyIsDown && !isBodyBehind);
    }

    /// <summary>The seconds left until the player stands up, or until all are whole, rounded up.</summary>
    /// <param name="nowMs">The time, in milliseconds.</param>
    /// <returns>The seconds, never below 0.</returns>
    public int SecondsLeft(long nowMs) =>
        now is null ? 0 : (int)Math.Max(0, ((now.TurnsLeft * (long)TurnClock.TurnMilliseconds) - (nowMs - nowAtMs) + 999) / 1_000);

    /// <summary>
    /// Whether a put-back that comes now is the new place of one who has just stood up, and no step taken back. True once after it
    /// lay there, and for <see cref="PlaceMs"/> at most: to be asked once for each put-back that is taken, and for no other.
    /// </summary>
    /// <param name="nowMs">The time, in milliseconds.</param>
    /// <returns>True once.</returns>
    public bool TakesNewPlace(long nowMs)
    {
        var takes = nowMs - upAtMs <= PlaceMs;
        upAtMs = null;
        return takes;
    }
}
