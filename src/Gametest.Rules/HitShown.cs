namespace Gametest.Rules;

/// <summary>What the player is shown of a hit: for how long the line about it is there, and whether the screen that a match begins with must go for it.</summary>
/// <param name="shownMs">How long the line is there, from when it can be read.</param>
public sealed class HitShown(long shownMs)
{
    private long? sinceMs;

    /// <summary>The own condition has come from the server.</summary>
    /// <param name="damage">What the last hit took, 0 without one.</param>
    /// <param name="isDown">Whether the player is down.</param>
    /// <param name="nowMs">The time now.</param>
    /// <returns>Whether it is to be seen at once, whatever covers the match.</returns>
    public bool Strikes(byte damage, bool isDown, long nowMs)
    {
        if (damage > 0)
        {
            sinceMs = nowMs;
        }

        return damage > 0 || isDown;
    }

    /// <summary>One frame more.</summary>
    /// <param name="nowMs">The time now.</param>
    /// <param name="isSeen">Whether the line can be read; until then its time does not begin.</param>
    /// <returns>Whether the line goes in this frame.</returns>
    public bool Goes(long nowMs, bool isSeen)
    {
        if (sinceMs is not { } since)
        {
            return false;
        }

        if (isSeen && nowMs - since < shownMs)
        {
            return false;
        }

        sinceMs = isSeen ? null : nowMs;
        return isSeen;
    }
}
