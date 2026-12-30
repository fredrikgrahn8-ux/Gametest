using Gametest.Rules.Protocol;

namespace Gametest.Rules;

/// <summary>
/// Whether the own player holds a mark, as the client sees it: a mark is held while the newest world state has an
/// other with <see cref="Other.Marked"/>, and pending from Tab or a click until a world state shows it, for at most
/// <see cref="PendingForMs"/>. A click on another while one is held leaves the old one shown until then.
/// After a ClearMark, world states that still show the mark (sent before the server cleared it) are ignored until one
/// does not, for at most as long. Not thread-safe.
/// </summary>
public sealed class MarkHeld
{
    /// <summary>A Mark or ClearMark no world state has answered for this many milliseconds is given up.</summary>
    public const long PendingForMs = 1000;

    // The Mark no world state has answered yet: when it was sent, and for whom; 0 for the nearest, as Tab asks.
    private (long AtMs, int Whom)? sentMark;
    private long? clearSentAtMs;

    /// <summary>The marked other in the newest world state, with its lock; null when there is none.</summary>
    public Other? Target { get; private set; }

    /// <summary>True while a mark is held or pending at <paramref name="nowMs"/>.</summary>
    public bool Holds(long nowMs) => Target is not null || IsPending(nowMs);

    /// <summary>
    /// Whom a shot that goes at <paramref name="nowMs"/> is fired at; 0 when nobody is marked, and while a mark is asked for and not answered. The server
    /// has a click before the shot that comes after it, so whoever is still shown as marked is then most likely not the one, and it tells itself who was.
    /// </summary>
    /// <param name="nowMs">The time.</param>
    public int FiredAt(long nowMs) => ShotTarget(nowMs)?.PlayerId ?? 0;

    /// <summary>
    /// Whom a shot that goes at <paramref name="nowMs"/> can be judged by before the server has it: by where they stand. Null when nobody is marked, and while a
    /// mark is asked for and not answered, for the reason of <see cref="FiredAt"/>: the server alone says then what comes of it.
    /// </summary>
    /// <param name="nowMs">The time.</param>
    public Other? ShotTarget(long nowMs) => IsPending(nowMs) ? null : Target;

    /// <summary>Tab at <paramref name="nowMs"/>: the message to send, ClearMark when a mark is held or pending, else Mark.</summary>
    public IMessage Press(long nowMs)
    {
        if (LetGo(nowMs) is { } clear)
        {
            return clear;
        }

        clearSentAtMs = null;
        sentMark = (nowMs, 0);
        return new Mark();
    }

    /// <summary>Esc at <paramref name="nowMs"/>: what Tab does with a mark that is held or pending, and nothing without one: it never marks.</summary>
    /// <returns>The message to send, or null when there is no mark.</returns>
    public ClearMark? LetGo(long nowMs)
    {
        if (!Holds(nowMs))
        {
            return null;
        }

        Target = null;
        sentMark = null;
        clearSentAtMs = nowMs;
        return new ClearMark();
    }

    /// <summary>
    /// A click on another player at <paramref name="nowMs"/>: the message that marks that one, also when another is held;
    /// null for the one asked for last within <see cref="PendingForMs"/>, or, when nothing is asked for, the one that is held.
    /// Where one is held and another asked for, a click on the held one is so a mark again.
    /// </summary>
    /// <param name="playerId">Whom; never 0, which is nobody and as a <see cref="Mark"/> the nearest.</param>
    /// <param name="nowMs">The time.</param>
    public Mark? Click(int playerId, long nowMs)
    {
        ArgumentOutOfRangeException.ThrowIfZero(playerId);

        // While an ask is pending, the one asked for is the one that will be held.
        var newest = IsPending(nowMs) ? sentMark?.Whom : Target?.PlayerId;
        if (newest == playerId)
        {
            return null;
        }

        clearSentAtMs = null;
        sentMark = (nowMs, playerId);
        return new Mark(playerId);
    }

    /// <summary>Takes the others of a world state newer than any before, received at <paramref name="atMs"/>.</summary>
    public void Take(IEnumerable<Other> others, long atMs)
    {
        ArgumentNullException.ThrowIfNull(others);
        var marked = others.FirstOrDefault(o => o.Marked);
        if (clearSentAtMs is { } cleared && atMs - cleared < PendingForMs && marked is not null)
        {
            return;
        }

        clearSentAtMs = null;
        Target = marked;

        // A world state that shows another than the one clicked was sent before the server had the click: no answer to it. One that
        // shows the one clicked is taken for the answer. After 7, 8 and 7 again within a moment it can be older than the last click, and
        // a state can then show 8 once more: for that one state the frame is round 8, and the next mends it.
        if (marked is not null && sentMark is { } sent && (sent.Whom == 0 || sent.Whom == marked.PlayerId))
        {
            sentMark = null;
        }
    }

    private bool IsPending(long nowMs) => sentMark is { } sent && nowMs - sent.AtMs < PendingForMs;
}
