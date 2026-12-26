using Gametest.Logic;

namespace Gametest.Rules.Solids;

/// <summary>
/// How the own body goes round a solid thing: it is kept <see cref="BodyRadiusCm"/> clear of the solid the server judges by
/// (<see cref="StepCheck"/>), and slides along its side instead of stopping. The clearance is the body's own half width, and
/// it is also why an honest player is never put back at a corner: the server judges the straight line between two states
/// sent, which cuts a corner the body went round by less than that.
/// </summary>
public static class SolidGuard
{
    /// <summary>The own body's radius, in centimetres: the capsule's in client/Match.tscn.</summary>
    public const double BodyRadiusCm = 30;

    /// <summary>
    /// Where a body that would go from one place to another comes to stand. Beside every solid that is the place it would
    /// go to; else as far as one of the two axes takes it, the longer way first; else where it was. A solid it already
    /// stands inside is not in its way, and one nearer than its radius lets it go anywhere but nearer.
    /// </summary>
    /// <param name="solids">The solids.</param>
    /// <param name="fromX">Its x before, in centimetres.</param>
    /// <param name="fromZ">Its z before, in centimetres.</param>
    /// <param name="toX">The x it would go to, in centimetres.</param>
    /// <param name="toZ">The z it would go to, in centimetres.</param>
    public static (double X, double Z) Keep(IReadOnlyList<Obstacle> solids, double fromX, double fromZ, double toX, double toZ)
    {
        ArgumentNullException.ThrowIfNull(solids);
        var to = (X: toX, Z: toZ);
        foreach (var solid in solids)
        {
            to = Beside(solid, (fromX, fromZ), to);
        }

        return to;
    }

    private static (double X, double Z) Beside(Obstacle solid, (double X, double Z) from, (double X, double Z) to)
    {
        var apart = Math.Max(
            Math.Max(solid.MinXCm - from.X, from.X - solid.MaxXCm),
            Math.Max(solid.MinZCm - from.Z, from.Z - solid.MaxZCm));
        var clear = Math.Min(BodyRadiusCm, apart);
        if (apart < 0 || Free(to))
        {
            return to;
        }

        (double X, double Z)[] along = [(to.X, from.Z), (from.X, to.Z)];
        if (Math.Abs(to.X - from.X) < Math.Abs(to.Z - from.Z))
        {
            Array.Reverse(along);
        }

        return Free(along[0]) ? along[0] : Free(along[1]) ? along[1] : from;

        bool Free((double X, double Z) place) => solid.Crossed(from.X, from.Z, place.X, place.Z, clear) is null;
    }
}
