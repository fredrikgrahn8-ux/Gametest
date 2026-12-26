using static Gametest.Logic.Fights.FightFigures;

namespace Gametest.Logic.Fights;

/// <summary>The lock on the one marked, in hundredths of a percent, 0 to 10 000. A lock outside that is refused.</summary>
public static class FightLock
{
    /// <summary>A full lock.</summary>
    public const int Full = FullHundredths;

    /// <summary>The lock after so many turns have passed: never above <see cref="Full"/>.</summary>
    /// <param name="now">The lock before them.</param>
    /// <param name="sight">How it stands between the two.</param>
    /// <param name="shows">Whether the marked one shows: he moves or has fired lately.</param>
    /// <param name="turns">How many turns have passed.</param>
    /// <param name="figures">The figures of the fight.</param>
    public static int Grown(int now, FightSight sight, bool shows, uint turns, FightFigures figures)
    {
        _ = Within(now, 0, Full, nameof(now));
        return sight switch
        {
            FightSight.Gone => 0,
            FightSight.Still => now,
            FightSight.Clear => (int)Math.Min(Full, now + ((long)turns * (shows ? figures.LockGrows : figures.LockGrowsSlow))),
            _ => throw new ArgumentOutOfRangeException(nameof(sight), sight, "no such sight"),
        };
    }

    /// <summary>The lock one has left when one is hit oneself: never below 0.</summary>
    /// <param name="now">The lock before the hit.</param>
    /// <param name="harmTenths">What the hit does, in tenths of a point, 0 or more.</param>
    /// <param name="figures">The figures of the fight.</param>
    public static int AfterHit(int now, int harmTenths, FightFigures figures)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(harmTenths);
        return (int)Math.Max(0, Within(now, 0, Full, nameof(now)) - ((long)harmTenths * figures.LockLostPerTenth));
    }
}
