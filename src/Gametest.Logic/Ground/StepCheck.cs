namespace Gametest.Logic;

/// <summary>The verdict on one step a client reports.</summary>
public enum StepVerdict
{
    /// <summary>The step is accepted.</summary>
    Taken,

    /// <summary>The step is faster than the speed limit allows.</summary>
    TooFast,

    /// <summary>The line crosses ground nobody can walk on.</summary>
    Impassable,

    /// <summary>The line enters an obstacle.</summary>
    Blocked,

    /// <summary>No client turn has passed, so there is nothing to judge.</summary>
    Stale,
}

/// <summary>A deterministic check of a reported step: its speed, the ground along the line, and the volumes in the way.</summary>
public static class StepCheck
{
    /// <summary>The top speed of a runner, in centimetres a second.</summary>
    public const int TopSpeedCmPerSecond = 800;

    /// <summary>How far above the top speed a step may be, in percent.</summary>
    public const int SpeedMarginPercent = 25;

    /// <summary>The fastest speed accepted: the top speed with its margin, in centimetres a second.</summary>
    public const int LimitCmPerSecond = TopSpeedCmPerSecond * (100 + SpeedMarginPercent) / 100;

    /// <summary>The fastest speed accepted from a mover with a given top speed: the top with its margin, floored.</summary>
    /// <param name="topSpeedCmPerSecond">The mover's top speed in centimetres a second.</param>
    /// <returns>The limit in centimetres a second.</returns>
    public static int LimitFor(int topSpeedCmPerSecond) => topSpeedCmPerSecond * (100 + SpeedMarginPercent) / 100;

    /// <summary>The distance between two samples along the line, in centimetres.</summary>
    public const int SampleEveryCm = 100;

    /// <summary>The most client turns one step may be credited with, a little over 3 seconds at the 15 client turns a second of <c>Protocol.ClientTurnsPerSecond</c>.</summary>
    public const uint MaxStepClientTurns = 50;

    /// <summary>The most client turns a step taken up from a save may be credited with: 20 seconds at 15 client turns a second.</summary>
    public const uint LongestTakeUpClientTurns = 300;

    /// <summary>Judges a step from one point to another over some client turns.</summary>
    /// <param name="ground">The ground to judge against.</param>
    /// <param name="fromXCm">The start x, which is not sampled.</param>
    /// <param name="fromZCm">The start z, which is not sampled.</param>
    /// <param name="toXCm">The end x, which is sampled.</param>
    /// <param name="toZCm">The end z, which is sampled.</param>
    /// <param name="elapsedClientTurns">The client turns the step took.</param>
    /// <param name="clientTurnsPerSecond">How many client turns make a second.</param>
    /// <param name="topSpeedCmPerSecond">The mover's top speed, from 1 to <see cref="TopSpeedCmPerSecond"/>; a load lowers it.</param>
    /// <param name="obstacles">The volumes in the way.</param>
    /// <returns>The verdict, from the first check that fails.</returns>
    public static StepVerdict Check(
        Ground ground,
        int fromXCm,
        int fromZCm,
        int toXCm,
        int toZCm,
        uint elapsedClientTurns,
        int clientTurnsPerSecond,
        int topSpeedCmPerSecond,
        IReadOnlyList<Obstacle> obstacles) =>
        Check(ground, fromXCm, fromZCm, toXCm, toZCm, elapsedClientTurns, clientTurnsPerSecond, topSpeedCmPerSecond, obstacles, MaxStepClientTurns);

    /// <summary>Judges a step from one point to another over some client turns, crediting at most a given number of them.</summary>
    /// <param name="ground">The ground to judge against.</param>
    /// <param name="fromXCm">The start x, which is not sampled.</param>
    /// <param name="fromZCm">The start z, which is not sampled.</param>
    /// <param name="toXCm">The end x, which is sampled.</param>
    /// <param name="toZCm">The end z, which is sampled.</param>
    /// <param name="elapsedClientTurns">The client turns the step took.</param>
    /// <param name="clientTurnsPerSecond">How many client turns make a second.</param>
    /// <param name="topSpeedCmPerSecond">The mover's top speed, from 1 to <see cref="TopSpeedCmPerSecond"/>.</param>
    /// <param name="obstacles">The volumes in the way.</param>
    /// <param name="maxClientTurns">The most client turns credited, from 1 to <see cref="LongestTakeUpClientTurns"/>.</param>
    /// <returns>The verdict, from the first check that fails.</returns>
    public static StepVerdict Check(
        Ground ground,
        int fromXCm,
        int fromZCm,
        int toXCm,
        int toZCm,
        uint elapsedClientTurns,
        int clientTurnsPerSecond,
        int topSpeedCmPerSecond,
        IReadOnlyList<Obstacle> obstacles,
        uint maxClientTurns)
    {
        ArgumentNullException.ThrowIfNull(ground);
        ArgumentNullException.ThrowIfNull(obstacles);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(clientTurnsPerSecond);
        ArgumentOutOfRangeException.ThrowIfLessThan(topSpeedCmPerSecond, 1);
        ArgumentOutOfRangeException.ThrowIfGreaterThan(topSpeedCmPerSecond, TopSpeedCmPerSecond);
        ArgumentOutOfRangeException.ThrowIfLessThan(maxClientTurns, 1u);
        ArgumentOutOfRangeException.ThrowIfGreaterThan(maxClientTurns, LongestTakeUpClientTurns);
        if (elapsedClientTurns == 0)
        {
            return StepVerdict.Stale;
        }

        var dx = (long)toXCm - fromXCm;
        var dz = (long)toZCm - fromZCm;

        // No credited step can be longer than the limit times maxClientTurns seconds, so a longer one is refused
        // before any squaring, which keeps every product below inside Int128 over the whole int range.
        var longestStepCm = (long)LimitCmPerSecond * maxClientTurns;
        if (Math.Abs(dx) > longestStepCm || Math.Abs(dz) > longestStepCm)
        {
            return StepVerdict.TooFast;
        }

        var distanceSquared = (dx * dx) + (dz * dz);

        // distance / (credited turns / turnsPerSecond) <= limit, squared to stay in integers.
        var credited = Math.Min(elapsedClientTurns, maxClientTurns);
        var allowed = (Int128)LimitFor(topSpeedCmPerSecond) * credited;
        var moved = (Int128)distanceSquared * clientTurnsPerSecond * clientTurnsPerSecond;
        if (moved > allowed * allowed)
        {
            return StepVerdict.TooFast;
        }

        // A step of no length still samples its end point, so standing on bad ground is refused.
        var samples = Math.Max(1, SampleCount(distanceSquared));
        var passable = true;
        var blocked = false;
        for (var i = 1L; i <= samples && passable; i++)
        {
            var x = SampleAt(fromXCm, dx, i, samples);
            var z = SampleAt(fromZCm, dz, i, samples);
            passable = ground.Passable(x, z);
            blocked |= passable && Inside(obstacles, x, z);
        }

        if (!passable)
        {
            return StepVerdict.Impassable;
        }

        return blocked ? StepVerdict.Blocked : StepVerdict.Taken;
    }

    private static bool Inside(IReadOnlyList<Obstacle> obstacles, int xCm, int zCm)
    {
        for (var i = 0; i < obstacles.Count; i++)
        {
            if (obstacles[i].Contains(xCm, zCm))
            {
                return true;
            }
        }

        return false;
    }

    // ceil(distance / SampleEveryCm): the least n whose (n * SampleEveryCm)^2 reaches the squared distance,
    // found by bisection in integers.
    internal static long SampleCount(long distanceSquared)
    {
        var low = 0L;
        var high = 1L << 20;
        while (low < high)
        {
            var mid = (low + high) / 2;
            if (mid * SampleEveryCm * mid * SampleEveryCm >= distanceSquared)
            {
                high = mid;
            }
            else
            {
                low = mid + 1;
            }
        }

        return low;
    }

    // The i-th of n evenly spaced points from a start along a delta, in integers.
    internal static int SampleAt(int startCm, long deltaCm, long i, long n) =>
        (int)(startCm + (deltaCm * i / n));
}
