namespace Gametest.Logic.Work;

/// <summary>The silo's figures that are not times: how worn its lock is and how thick its casing's wall.</summary>
/// <param name="LockWearPercent">How worn the lock is, 0 to 100.</param>
/// <param name="CasingWallMm">How thick the casing's wall is, in millimetres, at least 1.</param>
public sealed record SiloNumbers(int LockWearPercent, int CasingWallMm)
{
    /// <summary>How worn the lock is, in percent.</summary>
    public int LockWearPercent { get; } = LockWearPercent is >= 0 and <= 100
        ? LockWearPercent
        : throw new ArgumentOutOfRangeException(nameof(LockWearPercent), LockWearPercent, "a percentage is 0 to 100");

    /// <summary>How thick the casing's wall is, in millimetres.</summary>
    public int CasingWallMm { get; } = CasingWallMm >= 1
        ? CasingWallMm
        : throw new ArgumentOutOfRangeException(nameof(CasingWallMm), CasingWallMm, "a wall is at least 1 mm");
}
