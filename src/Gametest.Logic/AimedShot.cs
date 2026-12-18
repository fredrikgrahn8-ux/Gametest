namespace Gametest.Logic;

/// <summary>The rules of the aimed shot: when it can be fired, what it does, and what it gives away.</summary>
public static class AimedShot
{
    /// <summary>The distance in centimetres within which a shot can be fired.</summary>
    public const int RangeCm = 10000;

    /// <summary>The server turns that must pass between two shots from the same shooter.</summary>
    public const int CooldownTurns = 30;

    /// <summary>The damage of a shot at a full lock.</summary>
    public const int MaxDamage = 40;

    /// <summary>The tenths a hit costs the target's own lock on the shooter, if it holds one.</summary>
    public const int LockLossOnHit = 300;

    /// <summary>The server turns after a shot during which the shooter shows as running.</summary>
    public const int ShowsForTurns = 50;

    /// <summary>
    /// The damage at this lock quality (tenths of a percent): <see cref="MaxDamage"/> times quality over
    /// <see cref="SensorLock.Full"/>, integer division. A negative quality is refused.
    /// </summary>
    public static int Damage(int quality)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(quality);
        return (int)((long)MaxDamage * quality / SensorLock.Full);
    }

    /// <summary>
    /// Whether a shot can be fired: the target is marked, within <see cref="RangeCm"/>, at least
    /// <see cref="CooldownTurns"/> turns have passed since the last shot, and the shooter is not downed.
    /// A shooter who has never shot passes <see cref="int.MaxValue"/> as the turns since the last shot.
    /// </summary>
    public static bool CanFire(bool hasMark, int distanceCm, int turnsSinceLastShot, BodyState shooter)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(distanceCm);
        ArgumentOutOfRangeException.ThrowIfNegative(turnsSinceLastShot);
        return hasMark
            && distanceCm <= RangeCm
            && turnsSinceLastShot >= CooldownTurns
            && shooter != BodyState.Downed;
    }

    /// <summary>The lock quality left after a hit: <see cref="LockLossOnHit"/> less, and not below 0.</summary>
    public static int LockAfterHit(int quality)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(quality);
        return Math.Max(0, quality - LockLossOnHit);
    }

    /// <summary>
    /// How the shooter is seen by others: as running for <see cref="ShowsForTurns"/> turns after a shot, otherwise as
    /// measured. A shooter who has never shot passes <see cref="int.MaxValue"/> as the turns since the last shot.
    /// </summary>
    public static Movement Shown(Movement measured, int turnsSinceLastShot)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(turnsSinceLastShot);
        return turnsSinceLastShot < ShowsForTurns ? Movement.Running : measured;
    }
}
