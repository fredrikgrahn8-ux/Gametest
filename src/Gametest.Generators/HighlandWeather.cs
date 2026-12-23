namespace Gametest.Generators;

/// <summary>
/// The shadows of clouds that go over the highland place: the same arithmetic as <c>sun_over</c> in <c>client/materials/highland.gdshaderinc</c>, so that what is lit by the
/// sun itself, as the silo and the figure are, is dimmed together with the ground that it stands on.
/// </summary>
public static class HighlandWeather
{
    /// <summary>How fast the shadows go, in metres a second along x and z: with the wind.</summary>
    public static readonly (double X, double Z) Speed = (6.9, 2.9);

    /// <summary>How much of the sun is left at a point, 0 to 1.</summary>
    /// <param name="chance">The fields of chance.</param>
    /// <param name="x">The point.</param>
    /// <param name="z">The point.</param>
    /// <param name="gone">How far the shadows have gone, along x and z.</param>
    /// <param name="take">How much of the sun the thickest cloud takes.</param>
    public static double Left(HighlandField chance, double x, double z, (double X, double Z) gone, double take)
    {
        ArgumentNullException.ThrowIfNull(chance);
        return 1 - (take * HighlandGround.Smooth(0.56, 0.74, chance.At((x - gone.X) / 540, (z - gone.Z) / 540, 1).X));
    }
}
