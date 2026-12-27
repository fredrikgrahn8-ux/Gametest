namespace Gametest.Logic.Things;

/// <summary>Whether one more thing fits in a backpack.</summary>
public enum BackpackFit
{
    /// <summary>It fits.</summary>
    Fits = 0,

    /// <summary>It would take the backpack past its weight limit.</summary>
    TooHeavy = 1,

    /// <summary>Every slot is taken, and none that is begun has room for it.</summary>
    NoSlot = 2,
}
