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
    /// <summary>The fastest speed accepted, run speed with a margin, in centimetres a second.</summary>
    public const int MaxSpeedCmPerSecond = 1000;

    /// <summary>The distance between two samples along the line, in centimetres.</summary>
    public const int SampleEveryCm = 50;

    /// <summary>Judges a step from one point to another over some client turns.</summary>
    /// <param name="ground">The ground to judge against.</param>
    /// <param name="fromXCm">The start x, which is not sampled.</param>
    /// <param name="fromZCm">The start z, which is not sampled.</param>
    /// <param name="toXCm">The end x, which is sampled.</param>
    /// <param name="toZCm">The end z, which is sampled.</param>
    /// <param name="elapsedClientTurns">The client turns the step took.</param>
    /// <param name="clientTurnsPerSecond">How many client turns make a second.</param>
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
        IReadOnlyList<Obstacle> obstacles)
    {
        ArgumentNullException.ThrowIfNull(ground);
        ArgumentNullException.ThrowIfNull(obstacles);
        if (elapsedClientTurns == 0)
        {
            return StepVerdict.Stale;
        }

        var dx = (long)toXCm - fromXCm;
        var dz = (long)toZCm - fromZCm;
        var distanceSquared = (dx * dx) + (dz * dz);

        // distance / (elapsed / turnsPerSecond) <= max, squared to stay in integers.
        var allowed = (Int128)MaxSpeedCmPerSecond * elapsedClientTurns;
        var moved = (Int128)distanceSquared * clientTurnsPerSecond * clientTurnsPerSecond;
        if (moved > allowed * allowed)
        {
            return StepVerdict.TooFast;
        }

        var samples = SampleCount(distanceSquared);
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

    // ceil(distance / SampleEveryCm). The square root of a perfect square is exact in a double, and so is the
    // division when it comes out whole, so the ceiling does not round a whole number up.
    internal static long SampleCount(long distanceSquared) =>
        (long)Math.Ceiling(Math.Sqrt(distanceSquared) / SampleEveryCm);

    // The i-th of n evenly spaced points from a start along a delta, in integers.
    internal static int SampleAt(int startCm, long deltaCm, long i, long n) =>
        (int)(startCm + (deltaCm * i / n));
}
