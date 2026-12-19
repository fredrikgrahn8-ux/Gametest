namespace Gametest.Rules.Camera;

/// <summary>Where the camera is and what it looks at, in metres.</summary>
public readonly record struct CameraPose(double X, double Y, double Z, double LookX, double LookY, double LookZ);

/// <summary>
/// The pure math behind the third-person camera. The camera looks at the point 1.2 m above the feet and 2 m ahead of
/// them, and sits on a line from the feet, backwards and up by the pitch. The defaults reproduce the fixed camera
/// (4 m behind, 2 m up).
/// </summary>
public static class CameraRig
{
    private const double LookHeightMetres = 1.2;
    private const double LookAheadMetres = 2;
    private const double DegreesToRadians = Math.PI / 180;

    /// <summary>The pitch of the fixed camera: atan2(2, 4), in degrees.</summary>
    public static double DefaultPitchDegrees { get; } = Math.Atan2(2, 4) / DegreesToRadians;

    /// <summary>The distance of the fixed camera from the feet: the square root of 20, in metres.</summary>
    public static double DefaultDistanceMetres { get; } = Math.Sqrt(20);

    /// <summary>
    /// The pose for a body at the given feet, facing <paramref name="headingDegrees"/> plus
    /// <paramref name="yawOffsetDegrees"/>. The camera is lifted to at least <paramref name="clearanceMetres"/> above
    /// <paramref name="groundAt"/> (x and z in metres, height in metres); the look-at is not moved.
    /// </summary>
    public static CameraPose Pose(
        double feetX, double feetY, double feetZ, double headingDegrees, double yawOffsetDegrees,
        double pitchDegrees, double distanceMetres, Func<double, double, double> groundAt, double clearanceMetres)
    {
        var turn = (headingDegrees + yawOffsetDegrees) * DegreesToRadians;
        var facingX = Math.Sin(turn);
        var facingZ = -Math.Cos(turn);
        var pitch = pitchDegrees * DegreesToRadians;
        var back = distanceMetres * Math.Cos(pitch);
        var x = feetX - facingX * back;
        var z = feetZ - facingZ * back;
        var y = Math.Max(feetY + distanceMetres * Math.Sin(pitch), groundAt(x, z) + clearanceMetres);
        return new CameraPose(
            x, y, z,
            feetX + facingX * LookAheadMetres, feetY + LookHeightMetres, feetZ + facingZ * LookAheadMetres);
    }

    /// <summary>Holds <paramref name="value"/> between <paramref name="min"/> and <paramref name="max"/>.</summary>
    public static double Clamp(double value, double min, double max) => Math.Min(Math.Max(value, min), max);

    /// <summary>Moves the yaw offset toward zero by <paramref name="degreesPerSecond"/> and stops at zero.</summary>
    public static double ReturnTowardZero(double yawOffsetDegrees, double degreesPerSecond, double seconds)
    {
        var step = degreesPerSecond * seconds;
        return yawOffsetDegrees > 0
            ? Math.Max(0, yawOffsetDegrees - step)
            : Math.Min(0, yawOffsetDegrees + step);
    }
}
