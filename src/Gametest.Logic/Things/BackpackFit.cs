namespace Gametest.Logic.Things;

/// <summary>Whether one more thing fits in a backpack.</summary>
public enum BackpackFit
{
    /// <summary>It fits.</summary>
    Fits = 0,

    /// <summary>It would take the backpack past its weight limit.</summary>
    TooHeavy = 1,

    /// <summary>It would take the backpack past its volume limit.</summary>
    TooBig = 2,
}
