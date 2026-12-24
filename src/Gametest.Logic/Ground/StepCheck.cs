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

    /// <summary>How deep into an obstacle's side the straight line of a step may go and still be a step round its corner, in centimetres; less for a thin one.</summary>
    public const int CornerCm = 15;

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
    /// <param name="obstacles">The volumes in the way; one the step starts inside is not.</param>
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
    /// <param name="obstacles">The volumes in the way; one the step starts inside is not.</param>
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
        for (var i = 1L; i <= samples && passable; i++)
        {
            var x = SampleAt(fromXCm, dx, i, samples);
            var z = SampleAt(fromZCm, dz, i, samples);
            passable = ground.Passable(x, z);
        }

        if (!passable)
        {
            return StepVerdict.Impassable;
        }

        return InTheWay(obstacles, fromXCm, fromZCm, toXCm, toZCm) ? StepVerdict.Blocked : StepVerdict.Taken;
    }

    // Whether the step ends in an obstacle or goes through one. One it starts inside is not in its way, so nobody is stuck
    // there. The line may cut a corner by CornerCm: it is drawn between two places sent, and the way walked went round. A
    // corner that another obstacle covers has no way round it, and is not cut at all.
    private static bool InTheWay(IReadOnlyList<Obstacle> obstacles, int fromXCm, int fromZCm, int toXCm, int toZCm)
    {
        for (var i = 0; i < obstacles.Count; i++)
        {
            var obstacle = obstacles[i];
            if (obstacle.Contains(fromXCm, fromZCm))
            {
                continue;
            }

            var thinnest = Math.Min((long)obstacle.MaxXCm - obstacle.MinXCm, (long)obstacle.MaxZCm - obstacle.MinZCm);
            if (obstacle.Contains(toXCm, toZCm)
                || obstacle.Crossed(fromXCm, fromZCm, toXCm, toZCm, -Math.Min(CornerCm, thinnest / 4.0)) is not null
                || (obstacle.Crossed(fromXCm, fromZCm, toXCm, toZCm) is not null && CutsACoveredCorner(obstacles, i, fromXCm, fromZCm, toXCm, toZCm)))
            {
                return true;
            }
        }

        return false;
    }

    // Of an obstacle that the line crosses beside its middle, whether another covers one of the corners on the side cut off.
    private static bool CutsACoveredCorner(IReadOnlyList<Obstacle> obstacles, int crossed, int fromXCm, int fromZCm, int toXCm, int toZCm)
    {
        var o = obstacles[crossed];
        var middle = SideOf(((double)o.MinXCm + o.MaxXCm) / 2, ((double)o.MinZCm + o.MaxZCm) / 2);
        foreach (var (x, z) in new[] { (o.MinXCm, o.MinZCm), (o.MinXCm, o.MaxZCm), (o.MaxXCm, o.MinZCm), (o.MaxXCm, o.MaxZCm) })
        {
            if (SideOf(x, z) != middle && obstacles.Where((other, i) => i != crossed && other.Contains(x, z)).Any())
            {
                return true;
            }
        }

        return false;

        int SideOf(double x, double z) =>
            Math.Sign((((double)toXCm - fromXCm) * (z - fromZCm)) - (((double)toZCm - fromZCm) * (x - fromXCm)));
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
