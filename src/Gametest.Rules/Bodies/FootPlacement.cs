namespace Gametest.Rules.Bodies;

/// <summary>Where a standing body's hips and feet go on uneven ground.</summary>
/// <param name="HipDrop">How far the hips go down, in metres, 0 to <see cref="FootPlacement.MaxHipDrop"/>.</param>
/// <param name="LeftRaise">
/// How far the left foot is lifted above where the lowered hips would put it, in metres, 0 to
/// <see cref="FootPlacement.MaxRaise"/>; null where its ground is unknown, so the foot stays as animated.
/// </param>
/// <param name="RightRaise">The same for the right foot.</param>
public readonly record struct FootPlaced(double HipDrop, double? LeftRaise, double? RightRaise);

/// <summary>
/// Feet on the ground: from the height the body is drawn standing at and the ground heights under its two feet, how far
/// the hips drop and how far each foot is lifted.
/// <para>
/// The hips drop by the lower foot's difference below the standing height, so that foot reaches its ground, at most
/// <see cref="MaxHipDrop"/>; a body never stands higher than drawn. Each foot is then lifted from the lowered standing
/// height up to its own ground, at most <see cref="MaxRaise"/>. A foot whose ground is unknown (NaN) is neither lifted
/// nor counted for the drop; an unknown standing height places nothing.
/// </para>
/// </summary>
public static class FootPlacement
{
    /// <summary>The most the hips go down, in metres.</summary>
    public const double MaxHipDrop = 0.5;

    /// <summary>The most a foot is lifted above the lowered standing height, in metres.</summary>
    public const double MaxRaise = 0.5;

    /// <summary>
    /// A body drawn more than this, in metres, above the ground under it is in the air (before it first stands, or in a
    /// fall): its feet are not put on the ground, which would stretch its legs down to it.
    /// </summary>
    public const double AirborneAbove = 0.6;

    /// <summary>
    /// Whether a body drawn standing at <paramref name="standing"/> is in the air over <paramref name="ground"/>, both in
    /// metres: more than <see cref="AirborneAbove"/> over it. An unknown height (NaN) is not in the air.
    /// </summary>
    public static bool Airborne(double standing, double ground) => standing - ground > AirborneAbove;

    /// <summary>The drop and the lifts for a body drawn at <paramref name="standing"/> with its feet over the given ground heights, all in metres.</summary>
    public static FootPlaced Place(double standing, double left, double right)
    {
        if (double.IsNaN(standing))
        {
            return new FootPlaced(0, null, null);
        }

        var lowest = Math.Min(Known(left, standing), Known(right, standing));
        var drop = Math.Clamp(standing - lowest, 0, MaxHipDrop);
        var lowered = standing - drop;
        return new FootPlaced(drop, Raise(left, lowered), Raise(right, lowered));
    }

    private static double Known(double ground, double otherwise) => double.IsNaN(ground) ? otherwise : ground;

    private static double? Raise(double ground, double lowered) =>
        double.IsNaN(ground) ? null : Math.Clamp(ground - lowered, 0, MaxRaise);
}
