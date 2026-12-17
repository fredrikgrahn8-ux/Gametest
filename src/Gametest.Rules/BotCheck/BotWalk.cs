using Gametest.Rules.Protocol;

namespace Gametest.Rules.BotCheck;

/// <summary>How a bot walks: in the west server's crowd, or to and fro across the border.</summary>
public enum WalkPattern
{
    /// <summary>To and fro between x = -180 m and x = -20 m, so the west server goes over its ceiling.</summary>
    Crowd,

    /// <summary>To and fro between x = -30 m and x = +30 m, across the border at x = 0.</summary>
    Cross,
}

/// <summary>
/// A bot's walk, as pure arithmetic of the time since its <c>Welcome</c>. From its <c>Welcome</c> place it walks along x
/// into its band, then along z to its own z, then to and fro along x in the band, first west. It walks only along x or
/// along z, at <see cref="SpeedCmPerSecond"/>, so no step is longer than the client's.
/// </summary>
public static class BotWalk
{
    /// <summary>The client's walking speed, 5 m/s.</summary>
    public const int SpeedCmPerSecond = 500;

    /// <summary>The pattern for bot <paramref name="index"/> of <paramref name="count"/>: the first four fifths crowd, the rest cross.</summary>
    public static WalkPattern PatternOf(int index, int count)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(index);
        ArgumentOutOfRangeException.ThrowIfGreaterThanOrEqual(index, count);
        return index < count * 4 / 5 ? WalkPattern.Crowd : WalkPattern.Cross;
    }

    /// <summary>The state to send at <paramref name="elapsed"/> after the <c>Welcome</c> for bot <paramref name="index"/>, from its <c>Welcome</c> place.</summary>
    public static State At(WalkPattern pattern, int index, State start, TimeSpan elapsed)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(index);
        // DRILL 24: the bots stand still.
        if (index >= 0)
        {
            return start;
        }

        var (west, east, ownZ) = pattern == WalkPattern.Crowd
            ? (-18000, -2000, (((index * 53) % 41) - 20) * 500)
            : (-3000, 3000, (((index * 53) % 9) - 4) * 500);
        var entryX = Math.Clamp(start.XCm, west, east);
        var walked = Math.Max(0L, elapsed.Ticks) * SpeedCmPerSecond / TimeSpan.TicksPerSecond;

        // Along x into the band.
        var leg = Math.Abs((long)entryX - start.XCm);
        if (walked < leg)
        {
            return Along(start.XCm, entryX, walked, start.ZCm, alongX: true);
        }

        walked -= leg;

        // Along z to its own z.
        leg = Math.Abs((long)ownZ - start.ZCm);
        if (walked < leg)
        {
            return Along(start.ZCm, ownZ, walked, entryX, alongX: false);
        }

        walked -= leg;

        // West to the band's end, then to and fro.
        leg = entryX - west;
        if (walked < leg)
        {
            return Along(entryX, west, walked, ownZ, alongX: true);
        }

        walked -= leg;
        var width = east - west;
        var lap = walked / width;
        var into = walked % width;
        return lap % 2 == 0
            ? Along(west, east, into, ownZ, alongX: true)
            : Along(east, west, into, ownZ, alongX: true);
    }

    /// <summary>The state <paramref name="walked"/> centimetres from <paramref name="from"/> towards <paramref name="to"/>, facing that way.</summary>
    private static State Along(int from, int to, long walked, int other, bool alongX)
    {
        var sign = Math.Sign(to - from);
        var at = from + (int)(sign * walked);

        // Heading h faces (sin h, -cos h): east (+x) is 90 degrees, west -90, north (-z) 0, south (+z) 180.
        var heading = alongX ? 9000 * sign : (sign > 0 ? 18000 : 0);
        return alongX
            ? new State(at, other, Heading.Normalise(heading))
            : new State(other, at, Heading.Normalise(heading));
    }
}
