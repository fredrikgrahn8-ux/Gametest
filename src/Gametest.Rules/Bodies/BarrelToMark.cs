namespace Gametest.Rules.Bodies;

/// <summary>
/// How whoever aims has the barrel at the mark. The barrel is in the shoulder, some way to the right of the figure's middle, and it is the middle that is turned to the mark: the figure turns a little past it, to the left. And
/// the mark is seldom as high as the barrel: the weapon is raised or lowered to it.
/// </summary>
/// <param name="Left">How far to the left past the mark the figure turns, in degrees.</param>
/// <param name="Up">How far the barrel is raised, in degrees; less than nought is down.</param>
/// <remarks>It is only what is drawn: whether a shot hits is the server's.</remarks>
public readonly record struct BarrelToMark(double Left, double Up)
{
    /// <summary>So far past it the figure turns at the most: at the mark's side the barrel would be turned away from it.</summary>
    public const double MostLeft = 6;

    /// <summary>So far the barrel is raised or lowered at the most.</summary>
    public const double MostUp = 12;

    /// <summary>For a mark there.</summary>
    /// <param name="besideMetres">How far to the right of the figure's middle the barrel's line goes past it.</param>
    /// <param name="overMetres">How much higher the mark is than the barrel's line where that goes past the figure's middle: with a level barrel, than the muzzle.</param>
    /// <param name="metres">How far off the mark is, along the ground.</param>
    public static BarrelToMark Of(double besideMetres, double overMetres, double metres) =>
        new(Math.Clamp(Degrees(besideMetres, metres), 0, MostLeft), Math.Clamp(Degrees(overMetres, metres), -MostUp, MostUp));

    // The angle of nothing at no distance is nought, and never not a number.
    private static double Degrees(double aside, double metres) => Math.Atan2(aside, metres) * 180 / Math.PI;
}
