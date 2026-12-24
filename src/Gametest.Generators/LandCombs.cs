namespace Gametest.Generators;

/// <summary>
/// Where the wind combs stand: a growth of the highland that lives on what the wind carries, fog and the dust of the rocks, and takes no more from the ground than its foothold. Each is a stiff fan turned across the
/// wind. A row of them takes all that there is out of the wind, and behind it lies what they dropped, and nothing can grow for a stretch; then comes the next row. So the steppe is striped across the wind, and
/// one sees it from far off. The ground's shader has the same (<c>combs_here</c> in <c>highland.gdshaderinc</c>): whoever changes one changes the other.
/// </summary>
public static class LandCombs
{
    /// <summary>From one row to the next along the wind, in metres.</summary>
    public const double RowMetres = 13;

    /// <summary>The way that the wind goes, east and north, with the length one.</summary>
    public static (double X, double Z) Wind { get; } = (0.92 / Math.Sqrt((0.92 * 0.92) + (0.39 * 0.39)), 0.39 / Math.Sqrt((0.92 * 0.92) + (0.39 * 0.39)));

    /// <summary>How surely a place lies in a row, and in the bare stretch behind one, 0 to 1.</summary>
    /// <param name="chance">The fields of chance.</param>
    /// <param name="x">The place.</param>
    /// <param name="z">The place.</param>
    public static (double Row, double Lee) At(HighlandField chance, double x, double z)
    {
        ArgumentNullException.ThrowIfNull(chance);
        var region = HighlandGround.Smooth(0.47, 0.56, chance.At((x / 470) + 0.37, (z / 470) + 0.37, 1).Z);
        if (region <= 0)
        {
            return (0, 0);
        }

        var along = (((0.92 * x) + (0.39 * z)) / RowMetres) + (2.4 * chance.At(x / 97, z / 97, 1).X);
        var phase = along - Math.Floor(along);
        return (region * (HighlandGround.Smooth(0, 0.04, phase) - HighlandGround.Smooth(0.17, 0.24, phase)), region * HighlandGround.Smooth(0.17, 0.26, phase) * (1 - HighlandGround.Smooth(0.35, 0.62, phase)));
    }
}
