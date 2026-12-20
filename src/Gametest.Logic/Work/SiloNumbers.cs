namespace Gametest.Logic.Work;

/// <summary>The silo's figures that are not times: how worn its lock is.</summary>
/// <param name="LockWearPercent">How worn the lock is, 0 to 100.</param>
public sealed record SiloNumbers(int LockWearPercent)
{
    /// <summary>How worn the lock is, in percent.</summary>
    public int LockWearPercent { get; } = LockWearPercent is >= 0 and <= 100
        ? LockWearPercent
        : throw new ArgumentOutOfRangeException(nameof(LockWearPercent), LockWearPercent, "a percentage is 0 to 100");
}
