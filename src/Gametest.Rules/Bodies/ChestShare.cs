namespace Gametest.Rules.Bodies;

/// <summary>How much of the legs' turn the chest takes, by where the weapon is: the nearer to the eye, the less, for the arms and the eye are to stay on it.</summary>
/// <param name="Of">So much of the legs' turn.</param>
/// <param name="Most">And so many degrees at the most.</param>
/// <remarks>No source was found for how far the shoulders follow the hips of who goes sideways with a weapon: these are chosen, and judged by eye.</remarks>
public readonly record struct ChestShare(double Of, double Most)
{
    /// <summary>With the weapon let down, on the back, or with a tool in the hands.</summary>
    public static readonly ChestShare AtRest = new(0.4, 36);

    /// <summary>With the butt in the shoulder, and not at the eye.</summary>
    public static readonly ChestShare Ready = new(0.2, 15);

    /// <summary>With the sight before the eye. At a fourth, and 20 degrees, the left arm was stretched nearly straight and the eye came off the sight.</summary>
    public static readonly ChestShare Aiming = new(0.12, 10);

    /// <summary>The one that goes with how the weapon is held.</summary>
    /// <param name="aims">Whether the weapon is at the eye.</param>
    /// <param name="isShouldered">Whether its butt is in the shoulder.</param>
    public static ChestShare For(bool aims, bool isShouldered) => aims ? Aiming : isShouldered ? Ready : AtRest;
}
