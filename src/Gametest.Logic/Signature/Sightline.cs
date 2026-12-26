namespace Gametest.Logic;

/// <summary>Whether the coarse ground lets a sensor see a mover: a straight line sampled every <see cref="StepCm"/>.</summary>
public static class Sightline
{
    /// <summary>The distance between samples along the line, in centimetres.</summary>
    public const int StepCm = 400;

    private const int EyeCm = 200;
    private const int TargetCm = 150;

    /// <summary>
    /// Whether the line from a sensor to a mover is clear. The eye is 200 cm above the coarse ground at the sensor and
    /// the target 150 cm above it at the mover. The line is sampled every <see cref="StepCm"/>, from the first step after
    /// the sensor to the last step before the mover, and is blocked where the coarse ground is strictly higher than the
    /// line. A distance of one step or less is always clear.
    /// </summary>
    /// <param name="ground">The ground.</param>
    /// <param name="fromXCm">The sensor's x, in centimetres.</param>
    /// <param name="fromZCm">The sensor's z, in centimetres.</param>
    /// <param name="toXCm">The mover's x, in centimetres.</param>
    /// <param name="toZCm">The mover's z, in centimetres.</param>
    /// <returns>True when nothing in between is higher than the line.</returns>
    /// <exception cref="ArgumentOutOfRangeException">A point lies outside the small world.</exception>
    public static bool Clear(Ground ground, int fromXCm, int fromZCm, int toXCm, int toZCm)
    {
        ArgumentNullException.ThrowIfNull(ground);
        var fromGroundCm = ground.CoarseHeightCm(fromXCm, fromZCm);
        var toGroundCm = ground.CoarseHeightCm(toXCm, toZCm);
        long dx = (long)toXCm - fromXCm;
        long dz = (long)toZCm - fromZCm;
        var length = (long)Math.Round(Math.Sqrt((double)((dx * dx) + (dz * dz))), MidpointRounding.AwayFromZero);
        long eyeCm = fromGroundCm + EyeCm;
        long targetCm = toGroundCm + TargetCm;
        for (long along = StepCm; along < length; along += StepCm)
        {
            var x = fromXCm + Interpolate(dx, along, length);
            var z = fromZCm + Interpolate(dz, along, length);
            var lineCm = eyeCm + Interpolate(targetCm - eyeCm, along, length);
            if (ground.CoarseHeightCm((int)x, (int)z) > lineCm)
            {
                return false;
            }
        }

        return true;
    }

    /// <summary>
    /// Whether the line of <see cref="Clear"/> passes a solid thing that stands on the ground: beside it, or over its top
    /// all the way across. A line with an end inside the solid passes it, so that nobody who stands there is hidden.
    /// </summary>
    /// <param name="ground">The ground, or null for level ground.</param>
    /// <param name="fromXCm">The sensor's x, in centimetres.</param>
    /// <param name="fromZCm">The sensor's z, in centimetres.</param>
    /// <param name="toXCm">The mover's x, in centimetres.</param>
    /// <param name="toZCm">The mover's z, in centimetres.</param>
    /// <param name="solid">The solid's ground plan.</param>
    /// <param name="heightCm">How high it stands over the coarse ground at its middle, in centimetres.</param>
    public static bool Passes(Ground? ground, int fromXCm, int fromZCm, int toXCm, int toZCm, Obstacle solid, int heightCm)
    {
        if (solid.Contains(fromXCm, fromZCm) || solid.Contains(toXCm, toZCm)
            || solid.Crossed(fromXCm, fromZCm, toXCm, toZCm) is not { } across)
        {
            return true;
        }

        var eyeCm = HeightAt(ground, fromXCm, fromZCm) + EyeCm;
        var targetCm = HeightAt(ground, toXCm, toZCm) + TargetCm;
        var topCm = HeightAt(ground, (int)(((long)solid.MinXCm + solid.MaxXCm) / 2), (int)(((long)solid.MinZCm + solid.MaxZCm) / 2)) + heightCm;
        var lowestCm = Math.Min(LineAt(across.Enter), LineAt(across.Leave));
        return lowestCm >= topCm;

        double LineAt(double share) => eyeCm + ((targetCm - eyeCm) * share);
    }

    private static double HeightAt(Ground? ground, int xCm, int zCm) => ground?.CoarseHeightCm(xCm, zCm) ?? 0;

    private static long Interpolate(long whole, long part, long of)
    {
        var product = whole * part;
        var half = of / 2;
        return product >= 0 ? (product + half) / of : -((-product + half) / of);
    }
}
