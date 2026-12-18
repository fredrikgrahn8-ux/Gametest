namespace Gametest.Logic;

/// <summary>The lock rule: how fast a mark's lock builds, and how high it can go. Quality is in tenths of a percent.</summary>
public static class SensorLock
{
    /// <summary>A full lock, 100 %, in tenths of a percent.</summary>
    public const int Full = 1000;

    /// <summary>The distance in centimetres within which another player can be marked.</summary>
    public const int MarkRangeCm = 10000;

    /// <summary>The distance in centimetres within which every target can be locked to full.</summary>
    public const int CloseRangeCm = 3000;

    /// <summary>How many tenths the lock moves in one server turn: 5 for a still target, 10 walking, 25 running.</summary>
    public static int RatePerTurn(Movement target) => target switch
    {
        Movement.Still => 5,
        Movement.Walking => 10,
        Movement.Running => 25,
        _ => throw new ArgumentOutOfRangeException(nameof(target)),
    };

    /// <summary>
    /// The highest lock in tenths: full within close range; beyond it 400 for a still target, 700 for a walking one,
    /// and full for a running one. A negative distance is refused.
    /// </summary>
    public static int Ceiling(Movement target, int distanceCm)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(distanceCm);
        if (distanceCm <= CloseRangeCm)
        {
            return Full;
        }

        return target switch
        {
            Movement.Still => 400,
            Movement.Walking => 700,
            Movement.Running => Full,
            _ => throw new ArgumentOutOfRangeException(nameof(target)),
        };
    }

    /// <summary>
    /// One turn of the lock: moves the quality toward the ceiling by the rate and never past it. A quality outside
    /// 0 to 1000 or a negative distance is refused.
    /// </summary>
    public static int Step(int quality, Movement target, int distanceCm) =>
        Step(quality, target, distanceCm, HelmetKind.Simple);

    /// <summary>
    /// One turn of the lock on a target wearing this helmet: as the three-argument step, with the helmet's rate. A
    /// quality outside 0 to 1000 or a negative distance is refused.
    /// </summary>
    public static int Step(int quality, Movement target, int distanceCm, HelmetKind helmet)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(quality);
        ArgumentOutOfRangeException.ThrowIfGreaterThan(quality, Full);
        var ceiling = Ceiling(target, distanceCm);
        var rate = Helmet.RatePerTurn(helmet, target);
        return quality < ceiling
            ? Math.Min(quality + rate, ceiling)
            : Math.Max(quality - rate, ceiling);
    }

    /// <summary>Whether another player at this distance can be marked. A negative distance is refused.</summary>
    public static bool InMarkRange(int distanceCm)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(distanceCm);
        return distanceCm <= MarkRangeCm;
    }
}
