using Gametest.Rules.Protocol;

namespace Gametest.Rules;

/// <summary>
/// Whether the own player holds a mark, as the client sees it: a mark is held while the newest world state has an
/// other with <see cref="Other.Marked"/>, and pending from Tab until a world state shows it, for at most
/// <see cref="PendingForMs"/>. After a ClearMark, world states that still show the mark (sent before the server
/// cleared it) are ignored until one does not, for at most as long. Not thread-safe.
/// </summary>
public sealed class MarkHeld
{
    /// <summary>A Mark or ClearMark no world state has answered for this many milliseconds is given up.</summary>
    public const long PendingForMs = 1000;

    private long? markSentAtMs;
    private long? clearSentAtMs;

    /// <summary>The marked other in the newest world state, with its lock; null when there is none.</summary>
    public Other? Target { get; private set; }

    /// <summary>True while a mark is held or pending at <paramref name="nowMs"/>.</summary>
    public bool Holds(long nowMs) =>
        Target is not null || (markSentAtMs is { } sent && nowMs - sent < PendingForMs);

    /// <summary>Tab at <paramref name="nowMs"/>: the message to send, ClearMark when a mark is held or pending, else Mark.</summary>
    public IMessage Press(long nowMs)
    {
        if (Holds(nowMs))
        {
            Target = null;
            markSentAtMs = null;
            clearSentAtMs = nowMs;
            return new ClearMark();
        }

        clearSentAtMs = null;
        markSentAtMs = nowMs;
        return new Mark();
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
        if (marked is not null)
        {
            markSentAtMs = null;
        }
    }
}
