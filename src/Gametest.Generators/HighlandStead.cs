namespace Gametest.Generators;

/// <summary>What stands on the highland place's level middle, and how it is turned; in metres from its middle, x east and z north.</summary>
public static class HighlandStead
{
    /// <summary>How far the silo is turned round the upright, in degrees: one hatch is then to the south-south-west, where the sun is from noon till dusk.</summary>
    public const double SiloTurn = -70;

    /// <summary>How deep its feet have sunk into the ground in the years that it has stood.</summary>
    public const double SunkMetres = 0.045;

    /// <summary>From the silo's middle to its legs, along each of its own two ways.</summary>
    public const double LegMetres = 1.37;

    /// <summary>The way out of that hatch, 200 degrees from north towards east; the other hatch is on the other side.</summary>
    public const double HatchEast = -0.3420201433;

    /// <summary>See <see cref="HatchEast"/>.</summary>
    public const double HatchNorth = -0.9396926208;

    /// <summary>The two crates that were put down before the hatch: where, how they are turned in radians, and how far out they reach.</summary>
    public static IReadOnlyList<(double X, double Z, double Turn, double Reach)> Crates { get; } = [(1.55, -3.05, 0.52, 0.52), (2.35, -4.35, -0.42, 0.52)];

    /// <summary>How deep they have been set down in the soft earth, and how far each leans, in radians, since one corner went deeper.</summary>
    public const double CrateSunkMetres = 0.028;

    /// <summary>See <see cref="CrateSunkMetres"/>.</summary>
    public const double CrateLeans = 0.03;

    /// <summary>A point in the silo's own two ways: out of the hatch, and across.</summary>
    internal static (double Out, double Across) Own(double x, double z) => ((x * HatchEast) + (z * HatchNorth), (x * HatchNorth) - (z * HatchEast));
}
