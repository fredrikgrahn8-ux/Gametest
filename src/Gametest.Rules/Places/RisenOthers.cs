using Gametest.Logic;
using Gametest.Rules.Protocol;

namespace Gametest.Rules;

/// <summary>
/// Tells when another player, as a client sees it, is in a new place because it stood up where one practises: it is to be drawn there at
/// once, however near that is to where it lay. How its body is comes reliably and where it is does not, so either may come first. Who
/// lies still moves nowhere: a state from elsewhere is the new place, also before it is told that the body is up; and when that is told
/// first, the new place is the first state from elsewhere. Only to be asked in a world where one practises. Not thread-safe.
/// </summary>
public sealed class RisenOthers
{
    private readonly Dictionary<int, Fallen> fallen = [];

    /// <summary>Takes what is told of an other in a snapshot, and says whether it stands in a new place now. True once for each time it stands up.</summary>
    /// <param name="other">The other, as it is told.</param>
    /// <param name="hasMoved">Whether its state is news in this snapshot.</param>
    /// <param name="nowMs">The time, in milliseconds.</param>
    /// <returns>Whether nothing of the way to this state is to be shown.</returns>
    public bool IsNewPlace(Other other, bool hasMoved, long nowMs)
    {
        ArgumentNullException.ThrowIfNull(other);
        var known = fallen.GetValueOrDefault(other.PlayerId);
        if (other.Body != (byte)BodyState.Downed)
        {
            return known is not null && IsUp(other, known, nowMs);
        }

        if (known is null || known.UpAtMs is not null)
        {
            fallen[other.PlayerId] = new Fallen { At = other.State };
            return false;
        }

        if (!hasMoved)
        {
            return false;
        }

        // Who ran as it fell comes some steps further, and is still. After the new place it may walk before it is told that it is up.
        var isNew = known.IsStill && other.State != known.At && !known.IsThere(nowMs);
        known.PlaceAtMs = isNew ? nowMs : known.PlaceAtMs;
        known.IsStill = other.State == known.At;
        known.At = other.State;
        return isNew;
    }

    /// <summary>The other is not shown any more: what comes of it later is of somebody new.</summary>
    /// <param name="playerId">The other's id.</param>
    public void Forget(int playerId) => fallen.Remove(playerId);

    private bool IsUp(Other other, Fallen known, long nowMs)
    {
        known.UpAtMs ??= nowMs;
        var isOver = known.IsThere(nowMs) || nowMs - known.UpAtMs > TrialFacts.PlaceMs;
        var isElsewhere = other.State != known.At;
        if (isOver || isElsewhere)
        {
            fallen.Remove(other.PlayerId);
        }

        return isElsewhere && !isOver;
    }

    private sealed class Fallen
    {
        /// <summary>Where it was last told to be, since it fell.</summary>
        public State At { get; set; }

        /// <summary>Whether it was told to be there twice, and so has come to rest.</summary>
        public bool IsStill { get; set; }

        /// <summary>When it was seen in its new place although its body was still down; null before that.</summary>
        public long? PlaceAtMs { get; set; }

        /// <summary>When its body was first told to be up; null before that.</summary>
        public long? UpAtMs { get; set; }

        /// <summary>Whether it has just been seen in its new place.</summary>
        /// <param name="nowMs">The time, in milliseconds.</param>
        /// <returns>Whether it has.</returns>
        public bool IsThere(long nowMs) => nowMs - PlaceAtMs <= TrialFacts.PlaceMs;
    }
}
