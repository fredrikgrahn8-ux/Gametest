namespace Gametest.Generators;

/// <summary>
/// The rules' ground seen from the silo: the origin is the silo's middle and its height there is 0, as everything that is built round a silo reckons (<see cref="HighlandYard"/>).
/// </summary>
/// <param name="land">The ground.</param>
/// <param name="middle">The silo's middle.</param>
public sealed class LandStead(IHighlandLie land, (double X, double Z) middle) : IHighlandLie
{
    // The silo's feet, from its middle, along x and z.
    private static readonly (double X, double Z)[] Feet =
        [(HighlandStead.LegMetres, HighlandStead.LegMetres), (-HighlandStead.LegMetres, HighlandStead.LegMetres), (HighlandStead.LegMetres, -HighlandStead.LegMetres), (-HighlandStead.LegMetres, -HighlandStead.LegMetres)];

    private readonly double under = land.Drawn(middle.X, middle.Z).Height;

    /// <summary>The height of the ground under its middle.</summary>
    public double Height => under;

    /// <summary>
    /// How far the silo has to be let down for all its feet to be on the ground: it stands on a slope, and the rules know only of its middle. It has sunk a little besides, in all the years.
    /// </summary>
    public double Sunk => HighlandStead.SunkMetres + Math.Max(-Feet.Min(f => Drawn(f.X, f.Z).Height), 0);

    /// <inheritdoc/>
    public (float Height, float RiseX, float RiseZ) Drawn(double x, double z)
    {
        var (height, riseX, riseZ) = land.Drawn(middle.X + x, middle.Z + z);
        return ((float)(height - under), riseX, riseZ);
    }

    /// <inheritdoc/>
    public (float Hollow, float Steep, float Red, float Scree) Lie(double x, double z) => land.Lie(middle.X + x, middle.Z + z);
}

/// <summary>What has happened on the rules' ground: what is left round the silo (<see cref="HighlandMarks"/>), and the old way across all of it (<see cref="LandWay"/>).</summary>
/// <param name="stead">The marks round the silo, from its middle.</param>
/// <param name="chance">The fields of chance.</param>
/// <param name="scars">What came down there once: grass has not come back on the rims.</param>
public sealed class LandHappened(HighlandMarks stead, HighlandField chance, LandScars? scars = null) : IHighlandHappened
{
    // How bare the ground is where a crater's rim is all there, and where its glass lies: as the ground's shader has it.
    private const double RimBares = 0.95;
    private const double GlassBares = 0.7;

    // And behind a row of wind combs, and in it.
    private const double LeeBares = 0.8;
    private const double RowBares = 0.3;

    /// <inheritdoc/>
    public HighlandMark At(double x, double z)
    {
        var there = stead.At(x - LandWay.Silo.X, z - LandWay.Silo.Z);
        // Whole stretches of it are half grown over: as the ground's shader has it.
        var worn = LandWay.Worn(x, z);
        var bare = there.Bare + (worn > 0 ? worn * (0.3 + (0.8 * chance.At(x / 211, z / 211, 3).Y)) : 0);
        var scar = scars?.At(x, z) ?? default;
        bare = Math.Max(bare, Math.Max(RimBares * scar.Rim, GlassBares * scar.Glass));
        var (row, lee) = LandCombs.At(chance, x, z);
        // Not where something else has happened.
        var left = 1 - Math.Clamp((bare - 0.1) / 0.4, 0, 1);
        return there with { Bare = Math.Min(Math.Max(bare, left * Math.Max(LeeBares * lee, RowBares * row)), 1) };
    }
}
