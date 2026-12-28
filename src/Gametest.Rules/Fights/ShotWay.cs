namespace Gametest.Rules.Fights;

/// <summary>How much of its way a tracer goes, when something solid stands between the two.</summary>
public static class ShotWay
{
    /// <summary>What is seen of one round on its way: the flash is where the muzzle is, whomever it is fired at, and only the tracer needs somewhere to go.</summary>
    /// <param name="sinceMs">For how long it has been fired, in milliseconds.</param>
    /// <param name="hasMuzzle">Whether there is a muzzle to fire it from.</param>
    /// <param name="hasTarget">Whether the target is there.</param>
    /// <returns>Whether the flash is seen, and whether the tracer is.</returns>
    public static (bool Flash, bool Tracer) Round(long sinceMs, bool hasMuzzle, bool hasTarget) =>
        (hasMuzzle && sinceMs is >= 0 and < ShotsShown.FlashMs, hasMuzzle && hasTarget && sinceMs is > 0 and < ShotsShown.FlightMs);

    /// <summary>
    /// What is between is judged from the one player's place to the other's, as the server judges it, and the tracer goes from the
    /// muzzle to the chest. So it ends as far along as the solid begins.
    /// </summary>
    /// <param name="stopsAt">The share of the line between the two where the solid begins (<see cref="Solids.SolidWorld.StopsAt"/>), or null when it is free.</param>
    /// <param name="shooter">Where the shooter stands.</param>
    /// <param name="target">Where the target stands.</param>
    /// <param name="muzzle">Where the muzzle is.</param>
    /// <param name="chest">Where the target's chest is.</param>
    /// <returns>The share of the way from the muzzle to the chest, 0 to 1.</returns>
    public static double Share(double? stopsAt, (double X, double Z) shooter, (double X, double Z) target, (double X, double Z) muzzle, (double X, double Z) chest)
    {
        var (x, z) = (target.X - shooter.X, target.Z - shooter.Z);
        var square = (x * x) + (z * z);
        if (stopsAt is not { } stops || square <= 0)
        {
            return 1;
        }

        var (from, to) = (Along(muzzle), Along(chest));
        return to <= from ? 0 : Math.Clamp((stops - from) / (to - from), 0, 1);

        double Along((double X, double Z) at) => (((at.X - shooter.X) * x) + ((at.Z - shooter.Z) * z)) / square;
    }
}
