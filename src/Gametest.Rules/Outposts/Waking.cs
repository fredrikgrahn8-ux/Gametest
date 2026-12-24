using Gametest.Logic.Outposts;

namespace Gametest.Rules;

/// <summary>What it is that one who lay there is up again.</summary>
public enum UpIs
{
    /// <summary>It woke in the outpost.</summary>
    Woken,

    /// <summary>It stands where it was: its server fell before it had saved the fall, and the next one knows nothing of it.</summary>
    AsBefore,
}

/// <summary>
/// Whether one who is no longer down woke, or was never down for the server that has it now: the place says it, and it comes a
/// moment after the word that one is up. It reads no clock. Not thread-safe.
/// </summary>
public sealed class Waking
{
    /// <summary>For how long the place is waited for, in milliseconds.</summary>
    public const long PlaceWithinMs = 2_000;

    private bool isUp;
    private long? standsSinceMs;

    /// <summary>One who lay there is up.</summary>
    public void Up() => (isUp, standsSinceMs) = (true, null);

    /// <summary>It lies there again, and nothing is to be said of its having been up.</summary>
    public void Down() => isUp = false;

    /// <summary>Every frame: what it was, once.</summary>
    /// <param name="xCm">Where it is now, in centimetres.</param>
    /// <param name="zCm">See <paramref name="xCm"/>.</param>
    /// <param name="stands">Whether it stands on its ground there. One who wakes far away may not yet, and that is no reason to give up waiting.</param>
    /// <param name="nowMs">The time, in milliseconds.</param>
    /// <returns>What it was; null while that is not known, and when there is nothing to say.</returns>
    public UpIs? Look(int xCm, int zCm, bool stands, long nowMs)
    {
        if (!isUp)
        {
            return null;
        }

        if (Outpost.ZoneAt(xCm, zCm) == Zone.Town)
        {
            isUp = false;
            return UpIs.Woken;
        }

        if (!stands)
        {
            standsSinceMs = null;
            return null;
        }

        standsSinceMs ??= nowMs;
        if (nowMs - standsSinceMs < PlaceWithinMs)
        {
            return null;
        }

        isUp = false;
        return UpIs.AsBefore;
    }
}
