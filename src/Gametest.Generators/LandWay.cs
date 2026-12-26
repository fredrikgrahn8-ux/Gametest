using Gametest.Logic.Work;

namespace Gametest.Generators;

/// <summary>
/// The old way across the rules' ground: two wheel tracks from the east over the ridge and the plain, down into the valley, past the silo in the south and on to the west. It is seldom driven any more.
/// The ground's shader draws it, and has the same numbers (<c>client/materials/highland.gdshaderinc</c>). In the coordinates that the ground is drawn in, a metre from the rules' own.
/// </summary>
public static class LandWay
{
    /// <summary>How far west and south of the rules' own coordinates the ground is drawn, in metres: <c>GroundView.DrawShift</c> at the match's spacing.</summary>
    public const double Shift = 1;

    /// <summary>The silo's middle as it is drawn.</summary>
    public static readonly (double X, double Z) Silo = ((Logic.Work.Silo.XCm / 100.0) - Shift, (Logic.Work.Silo.ZCm / 100.0) - Shift);

    // It goes past the silo so far south of its middle, and is straight there.
    internal const double Past = -7.3;
    internal const double StraightTo = 9;
    internal const double BendsFrom = 75;

    // It bends in two sizes, each so far to a side and with so many metres to a radian.
    internal const double Large = 26;
    internal const double LargeMetres = 171;
    internal const double Small = 9;
    internal const double SmallMetres = 61;

    /// <summary>How far north the way is, so far east.</summary>
    public static double At(double x)
    {
        var from = x - Silo.X;
        return Silo.Z + Past + (HighlandGround.Smooth(StraightTo, BendsFrom, Math.Abs(from)) * ((Large * Math.Sin(from / LargeMetres)) + (Small * Math.Sin(from / SmallMetres))));
    }

    /// <summary>How far a point is from the middle between the wheels: measured straight north and south, which is near enough where the way is never steep to the east.</summary>
    public static double From(double x, double z) => Math.Abs(z - At(x));

    /// <summary>How worn the ground is at a point by the wheels, 0 to 1.</summary>
    public static double Worn(double x, double z) => 1 - HighlandGround.Smooth(0.12, 0.36, Math.Abs(From(x, z) - HighlandTracks.HalfGauge));
}
