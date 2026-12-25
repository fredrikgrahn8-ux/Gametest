namespace Gametest.Generators;

/// <summary>
/// What the hills leave of the sun where the own player is, from frame to frame. <see cref="LandHorizon"/> says it for one place and one hour; near the land's end it can be another by a third half a metre farther on. So it
/// goes over to its new value in some tenths of a second, as many at every frame rate; but one who has been put somewhere else has the light of that place at once.
/// </summary>
/// <param name="horizon">What stands in the sun's way.</param>
public sealed class SunLeft(LandHorizon horizon)
{
    /// <summary>In so long two thirds of the way are gone, and in three times as long all but a twentieth.</summary>
    public const double GlideSeconds = 0.15;

    // Farther than this in one frame nobody goes: he has been put somewhere else. Loose cloth has the same number (LooseCloth.LeapMetres, in the rules, which are not known here).
    internal const double LeapMetres = 3;

    // How far one walks, and how much the sun moves, in degrees, before it is looked up anew.
    private const double LooksEveryMetres = 0.5;
    private const double LooksEveryDegrees = 0.02;

    // The sun goes a degree in half a minute: when it has gone more in one frame, it is another hour that is shown, or the giant instead.
    private const double LeapDegrees = 1;

    private (double X, double Z, double Degrees)? before;
    private (double X, double Z, double Degrees) looked;
    private double to = 1;

    /// <summary>What is left just now, 0 to 1.</summary>
    public double Now { get; private set; } = 1;

    /// <summary>One frame more.</summary>
    /// <param name="x">The place, in the coordinates that the ground is drawn in.</param>
    /// <param name="z">See <paramref name="x"/>.</param>
    /// <param name="toSun">The way to the sun: x, up and z, of length one.</param>
    /// <param name="degrees">How high it is that the ground casts shadows from; from <see cref="LandGround.SteepDegrees"/> up nothing is in its way.</param>
    /// <param name="seconds">The time since the last frame.</param>
    public double Follow(double x, double z, (double East, double Up, double North) toSun, double degrees, double seconds)
    {
        var isLeap = before is not { } last || !(Metres(last) <= LeapMetres) || !(Math.Abs(last.Degrees - degrees) <= LeapDegrees);
        before = (x, z, degrees);
        if (isLeap || Metres(looked) >= LooksEveryMetres || Math.Abs(looked.Degrees - degrees) >= LooksEveryDegrees)
        {
            looked = (x, z, degrees);
            to = degrees >= LandGround.SteepDegrees ? 1 : horizon.Leave(x, z, toSun.East, toSun.Up, toSun.North);
        }

        Now = isLeap ? to : to + ((Now - to) * Math.Exp(-seconds / GlideSeconds));
        return Now;

        double Metres((double X, double Z, double Degrees) from) => Math.Sqrt(((x - from.X) * (x - from.X)) + ((z - from.Z) * (z - from.Z)));
    }

    /// <summary>It has not been followed for a while, as when another look is shown: what comes next is taken at once.</summary>
    public void Forget() => before = null;
}
