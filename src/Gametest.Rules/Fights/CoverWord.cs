using Gametest.Logic.Places;

namespace Gametest.Rules.Fights;

/// <summary>
/// The word for how somebody is covered, so that it can be read: another word than the one that stands must have been so for
/// <see cref="StandsForMs"/> before it takes its place, or it would flicker for whoever walks along an edge. The first one about another is said
/// at once. Who reckons how one is covered is nothing to it. It reads no clock. Not thread-safe.
/// </summary>
public sealed class CoverWord
{
    /// <summary>For how long a new answer must have been the same before it is said, in milliseconds.</summary>
    public const long StandsForMs = 200;

    private int about;
    private Covered said;
    private Covered next;
    private long nextSinceMs;

    /// <summary>What is said now.</summary>
    /// <param name="now">How he is covered now.</param>
    /// <param name="about">Whom it is about or against, by the player's id; 0 for nobody.</param>
    /// <param name="nowMs">The time, on any clock that only goes forward.</param>
    public Covered Look(Covered now, int about, long nowMs)
    {
        if (about != this.about)
        {
            (this.about, said, next, nextSinceMs) = (about, now, now, nowMs);
        }
        else if (now != next)
        {
            (next, nextSinceMs) = (now, nowMs);
        }
        else if (nowMs - nextSinceMs >= StandsForMs)
        {
            said = now;
        }

        return said;
    }
}
