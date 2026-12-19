namespace Gametest.Logic;

/// <summary>
/// The planet's base numbers (concept 14.2, layer 0). Only the seed for now; the distance to the star, the axial
/// tilt and the rest come with the layers that read them.
/// </summary>
/// <param name="Seed">The seed every layer of the ground is worked out from.</param>
public sealed record PlanetBase(int Seed)
{
    /// <summary>The small world of 4 by 4 km, seed 1.</summary>
    public static PlanetBase SmallWorld { get; } = new(1);
}
