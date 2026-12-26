using Gametest.Rules.Protocol;

namespace Gametest.Rules.BotCheck;

/// <summary>How a bot walks: in the west server's crowd, or to and fro across the border.</summary>
public enum WalkPattern
{
    /// <summary>To and fro between x = -180 m and x = -20 m, so the west server goes over its ceiling.</summary>
    Crowd,

    /// <summary>To and fro between x = -30 m and x = +30 m, across the border at x = 0.</summary>
    Cross,

    /// <summary>Round a square loop of 60 m a side centred on the corner (0, 0), where three cell servers meet.</summary>
    Round,

    /// <summary>
    /// The load measurement's crowd: to and fro between x = -180 m and x = -20 m at its own z between 20 m and 180 m, all
    /// inside the one deepest cell of 250 m (cell 3/-1/0, x -250 to 0 m, z 0 to 250 m), so the cell manager cannot split it.
    /// </summary>
    Load,

    /// <summary>To and fro between x = -1780 m and x = -1720 m, outside the outpost's edge and across the border at x = -1750 m, at the z of its start.</summary>
    Town,
}

/// <summary>Which walks a run of bots uses.</summary>
public enum Walk
{
    /// <summary>The crowd in the west server and the crossers over the border at x = 0.</summary>
    Border,

    /// <summary>The crowd in the west server and the rest round the corner of three servers.</summary>
    Corner,

    /// <summary>Every bot crowds in the west server, for the load measurement (measurement 1).</summary>
    Crowd,

    /// <summary>Every bot from the outpost over the border beside it.</summary>
    Town,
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

    /// <summary>The pattern for bot <paramref name="index"/> of <paramref name="count"/>: with <see cref="Walk.Corner"/> the first four fifths crowd, the rest go round; with <see cref="Walk.Crowd"/> all crowd; with <see cref="Walk.Town"/> all go from the outpost over the border beside it.</summary>
    public static WalkPattern PatternOf(int index, int count, Walk walk)
    {
        if (walk is Walk.Crowd or Walk.Town)
        {
            ArgumentOutOfRangeException.ThrowIfNegative(index);
            ArgumentOutOfRangeException.ThrowIfGreaterThanOrEqual(index, count);
            return walk == Walk.Town ? WalkPattern.Town : WalkPattern.Load;
        }

        var pattern = PatternOf(index, count);
        return walk == Walk.Corner && pattern == WalkPattern.Cross ? WalkPattern.Round : pattern;
    }

    /// <summary>
    /// The bots in the order they come: each group once everyone in the one before is welcomed. The world gives its places to
    /// whoever joins first. In the town the last places are of the pairs that try the distress signal (<see cref="BotFall"/>),
    /// where one that cheats does nothing, so there the cheating bots, which are the last ones, come before the others and get
    /// the first places; in the other walks all come at once.
    /// </summary>
    /// <param name="count">The bots of the run.</param>
    /// <param name="cheaters">How many of them cheat.</param>
    /// <param name="walk">The run's walk.</param>
    /// <returns>The groups of indexes, none of them empty.</returns>
    public static IReadOnlyList<IReadOnlyList<int>> Coming(int count, int cheaters, Walk walk)
    {
        ArgumentOutOfRangeException.ThrowIfLessThan(count, 1);
        ArgumentOutOfRangeException.ThrowIfNegative(cheaters);
        ArgumentOutOfRangeException.ThrowIfGreaterThan(cheaters, count);
        var honest = count - cheaters;
        return walk == Walk.Town && cheaters > 0 && honest > 0
            ? [[.. Enumerable.Range(honest, cheaters)], [.. Enumerable.Range(0, honest)]]
            : [[.. Enumerable.Range(0, count)]];
    }

    /// <summary>The state to send at <paramref name="elapsed"/> after the <c>Welcome</c> for bot <paramref name="index"/>, from its <c>Welcome</c> place.</summary>
    public static State At(WalkPattern pattern, int index, State start, TimeSpan elapsed)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(index);
        if (pattern == WalkPattern.Round)
        {
            return Round(index, start, elapsed);
        }

        var (west, east, ownZ) = pattern switch
        {
            WalkPattern.Crowd => (-18000, -2000, (((index * 53) % 41) - 20) * 500),
            WalkPattern.Town => (-178_000, -172_000, start.ZCm),
            WalkPattern.Load => (-18000, -2000, 2000 + (((index * 53) % 33) * 500)),
            _ => (-3000, 3000, (((index * 53) % 9) - 4) * 500),
        };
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

    /// <summary>
    /// The round walk. The bot enters the loop at the point its own offset (0 to 40 m) past the nearest corner, along
    /// the loop's order (-30, -30), (30, -30), (30, 30), (-30, 30) m, by two axis-aligned legs: across the side first,
    /// then along it. From there it goes round, and the offset is what keeps the bots from walking in one file.
    /// </summary>
    private static State Round(int index, State start, TimeSpan elapsed)
    {
        const int half = 3000;
        const int side = 2 * half;
        var corner = start.XCm < 0 ? (start.ZCm < 0 ? 0 : 3) : (start.ZCm < 0 ? 1 : 2);
        var first = (long)corner * side + (((index * 53) % 41) * 100L);
        var entry = LoopPoint(first);
        var walked = Math.Max(0L, elapsed.Ticks) * SpeedCmPerSecond / TimeSpan.TicksPerSecond;

        // Even sides run along x, so the bot crosses in z first; odd sides run along z, so it crosses in x first.
        var xFirst = corner % 2 == 1;
        var (fromA, toA, fromB, toB) = xFirst
            ? (start.XCm, entry.XCm, start.ZCm, entry.ZCm)
            : (start.ZCm, entry.ZCm, start.XCm, entry.XCm);
        var leg = Math.Abs((long)toA - fromA);
        if (walked < leg)
        {
            return Along(fromA, toA, walked, fromB, alongX: xFirst);
        }

        walked -= leg;
        leg = Math.Abs((long)toB - fromB);
        if (walked < leg)
        {
            return Along(fromB, toB, walked, toA, alongX: !xFirst);
        }

        return LoopPoint(first + walked - leg);
    }

    /// <summary>The place <paramref name="distance"/> centimetres round the loop from its corner (-30, -30) m, facing the way it goes.</summary>
    private static State LoopPoint(long distance)
    {
        const int half = 3000;
        const int side = 2 * half;
        var along = distance % (4 * side);
        var into = along % side;
        return (int)(along / side) switch
        {
            0 => Along(-half, half, into, -half, alongX: true),
            1 => Along(-half, half, into, half, alongX: false),
            2 => Along(half, -half, into, half, alongX: true),
            _ => Along(half, -half, into, -half, alongX: false),
        };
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
