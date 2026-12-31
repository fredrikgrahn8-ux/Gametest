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
        var topCm = TopCm(ground, solid, heightCm);
        var lowestCm = Math.Min(LineAt(across.Enter), LineAt(across.Leave));
        return lowestCm >= topCm;

        double LineAt(double share) => eyeCm + ((targetCm - eyeCm) * share);
    }

    /// <summary>
    /// Whether a solid thing is passed from the one end and from the other: <see cref="Passes"/>, and the same with the two
    /// changed about, so that it is the lower of their two lines that counts.
    /// </summary>
    /// <param name="ground">The ground, or null for level ground.</param>
    /// <param name="fromXCm">The one's x, in centimetres.</param>
    /// <param name="fromZCm">The one's z, in centimetres.</param>
    /// <param name="toXCm">The other's x, in centimetres.</param>
    /// <param name="toZCm">The other's z, in centimetres.</param>
    /// <param name="solid">The solid's ground plan.</param>
    /// <param name="heightCm">How high it stands over the coarse ground at its middle, in centimetres.</param>
    /// <param name="endsInside">
    /// Whether an end inside the solid, and below its top there, is a crossing as any other. When not, a line with an end
    /// inside passes it.
    /// </param>
    public static bool PassesBothWays(
        Ground? ground, int fromXCm, int fromZCm, int toXCm, int toZCm, Obstacle solid, int heightCm, bool endsInside) =>
        (!endsInside && (solid.Contains(fromXCm, fromZCm) || solid.Contains(toXCm, toZCm)))
        || PassesBothWays(
            fromXCm, fromZCm, toXCm, toZCm, HeightAt(ground, fromXCm, fromZCm), HeightAt(ground, toXCm, toZCm), solid, TopCm(ground, solid, heightCm));

    /// <summary>
    /// Where the coarse ground first stops the line of <see cref="Clear"/>, from the one end or from the other: the lower of
    /// their two lines counts. The places where it is asked are counted from the end with the smaller x, and if x is the same
    /// from the smaller z, whoever asks, so that both have the same answer.
    /// </summary>
    /// <param name="ground">The ground.</param>
    /// <param name="fromXCm">The one's x, in centimetres.</param>
    /// <param name="fromZCm">The one's z, in centimetres.</param>
    /// <param name="toXCm">The other's x, in centimetres.</param>
    /// <param name="toZCm">The other's z, in centimetres.</param>
    /// <returns>The share of the line from the first place to the first where the ground is higher; null when it is clear both ways.</returns>
    /// <exception cref="ArgumentOutOfRangeException">A point lies outside the small world.</exception>
    public static double? GroundStopsAt(Ground ground, int fromXCm, int fromZCm, int toXCm, int toZCm)
    {
        ArgumentNullException.ThrowIfNull(ground);
        var turned = fromXCm > toXCm || (fromXCm == toXCm && fromZCm > toZCm);
        if (turned)
        {
            (fromXCm, fromZCm, toXCm, toZCm) = (toXCm, toZCm, fromXCm, fromZCm);
        }

        long fromGroundCm = ground.CoarseHeightCm(fromXCm, fromZCm);
        long toGroundCm = ground.CoarseHeightCm(toXCm, toZCm);
        var fallCm = toGroundCm - fromGroundCm;
        const int downCm = EyeCm - TargetCm;

        // Neither line is anywhere lower than at the lower of its two ends, so what is no higher than this is under both, and most of the ground is.
        var lowestCm = Math.Min(fromGroundCm, toGroundCm) + TargetCm;
        long dx = (long)toXCm - fromXCm;
        long dz = (long)toZCm - fromZCm;
        var length = (long)Math.Round(Math.Sqrt((double)((dx * dx) + (dz * dz))), MidpointRounding.AwayFromZero);
        double? stopsAt = null;
        for (long along = StepCm; along < length; along += StepCm)
        {
            var heightCm = ground.CoarseHeightCm((int)(fromXCm + Interpolate(dx, along, length)), (int)(fromZCm + Interpolate(dz, along, length)));
            if (heightCm <= lowestCm
                || (heightCm <= fromGroundCm + EyeCm + Interpolate(fallCm - downCm, along, length)
                    && heightCm <= toGroundCm + EyeCm + Interpolate(-fallCm - downCm, length - along, length)))
            {
                continue;
            }

            // The first from the one end is the last from the other.
            if (!turned)
            {
                return (double)along / length;
            }

            stopsAt = 1 - ((double)along / length);
        }

        return stopsAt;
    }

    /// <summary><see cref="PassesBothWays(Ground?, int, int, int, int, Obstacle, int, bool)"/> with every end inside counted, for places between the whole centimetres and heights that are known.</summary>
    /// <param name="fromX">The one's x, in centimetres.</param>
    /// <param name="fromZ">The one's z, in centimetres.</param>
    /// <param name="toX">The other's x, in centimetres.</param>
    /// <param name="toZ">The other's z, in centimetres.</param>
    /// <param name="fromGroundCm">How high the ground is under the one, in centimetres.</param>
    /// <param name="toGroundCm">How high it is under the other, in centimetres.</param>
    /// <param name="solid">The solid's ground plan.</param>
    /// <param name="topCm">How high its top is (<see cref="TopCm"/>), in centimetres.</param>
    internal static bool PassesBothWays(
        double fromX, double fromZ, double toX, double toZ, double fromGroundCm, double toGroundCm, Obstacle solid, double topCm)
    {
        return solid.Crossed(fromX, fromZ, toX, toZ) is not { } across || Math.Min(LowerAt(across.Enter), LowerAt(across.Leave)) >= topCm;

        // The line falls from the eye to the target, so nearest to either end the other's is the lower.
        double LowerAt(double share) =>
            fromGroundCm + ((toGroundCm - fromGroundCm) * share) + TargetCm + ((EyeCm - TargetCm) * Math.Min(share, 1 - share));
    }

    /// <summary>
    /// Whether one who moves straight from where he stands to a place close by comes through nothing of a solid thing that is
    /// higher than what he is seen by.
    /// </summary>
    /// <param name="fromX">Where he stands, in centimetres.</param>
    /// <param name="fromZ">The same along z.</param>
    /// <param name="asideX">How far he moves along x, in centimetres.</param>
    /// <param name="asideZ">How far along z.</param>
    /// <param name="groundCm">How high the ground is where he stands, in centimetres.</param>
    /// <param name="solid">The solid's ground plan.</param>
    /// <param name="topCm">How high its top is (<see cref="TopCm"/>), in centimetres.</param>
    internal static bool StepPasses(double fromX, double fromZ, double asideX, double asideZ, double groundCm, Obstacle solid, double topCm) =>
        groundCm + TargetCm >= topCm || solid.Crossed(fromX, fromZ, fromX + asideX, fromZ + asideZ) is null;

    /// <summary>How high a solid's top is, in the world's centimetres: over the coarse ground at its middle.</summary>
    internal static double TopCm(Ground? ground, Obstacle solid, int heightCm) =>
        HeightAt(ground, (int)(((long)solid.MinXCm + solid.MaxXCm) / 2), (int)(((long)solid.MinZCm + solid.MaxZCm) / 2)) + heightCm;

    /// <summary>How high the coarse ground is at a place, in centimetres: 0 when it is level.</summary>
    internal static double HeightAt(Ground? ground, int xCm, int zCm) => ground?.CoarseHeightCm(xCm, zCm) ?? 0;

    private static long Interpolate(long whole, long part, long of)
    {
        var product = whole * part;
        var half = of / 2;
        return product >= 0 ? (product + half) / of : -((-product + half) / of);
    }
}
