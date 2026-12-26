namespace Gametest.Rules.Camera;

/// <summary>Where the camera over the shoulder is, in metres.</summary>
/// <param name="HeightMetres">The point that it turns about is so high over the feet.</param>
/// <param name="AsideMetres">And so far to the side.</param>
/// <param name="DistanceMetres">The camera is so far behind that point.</param>
public readonly record struct ShoulderPlace(double HeightMetres, double AsideMetres, double DistanceMetres);

/// <summary>
/// The camera over the shoulder: nearer than the usual one and to one side, and it looks the same way as the usual one does with the same pitch and as far off as that is zoomed, so that the picture does not swing when one goes over to the other. It is a way to
/// look and no more: the server decides what is seen and hit, and does not know of it.
/// </summary>
public static class Shoulder
{
    /// <summary>The key is held when it has been down for so long, in milliseconds.</summary>
    public const long HeldMs = 350;

    /// <summary>The nearest and the farthest that the wheel takes the camera behind the point that it turns about, in metres.</summary>
    public const double NearestMetres = 1.3;

    /// <inheritdoc cref="NearestMetres"/>
    public const double FarthestMetres = 3;

    private const double DegreesToRadians = Math.PI / 180;

    /// <summary>Where the camera is as long as nobody has used the wheel.</summary>
    public static readonly ShoulderPlace AtFirst = new(1.5, 0.5, 1.9);

    /// <summary>
    /// The pose for a body at the given feet, as <see cref="CameraRig.Pose"/> has it for the usual camera.
    /// </summary>
    /// <param name="usualMetres">How far behind the usual camera is zoomed, which decides how steeply it looks down.</param>
    /// <param name="side">1 for over the right shoulder, -1 for the left, and what is between on the way.</param>
    /// <param name="place">Where it is to be.</param>
    public static CameraPose Pose(
        double feetX, double feetY, double feetZ, double headingDegrees, double yawOffsetDegrees,
        double pitchDegrees, double usualMetres, double side, ShoulderPlace place, Func<double, double, double> groundAt, double clearanceMetres)
    {
        ArgumentNullException.ThrowIfNull(groundAt);
        var usual = CameraRig.Pose(0, 0, 0, 0, 0, pitchDegrees, usualMetres, (_, _) => double.NegativeInfinity, 0);
        var down = Math.Atan2(usual.Y - usual.LookY, usual.Z - usual.LookZ);
        var turn = (headingDegrees + yawOffsetDegrees) * DegreesToRadians;
        var (facingX, facingZ) = (Math.Sin(turn), -Math.Cos(turn));
        var aside = side * place.AsideMetres;
        var (aboutX, aboutY, aboutZ) = (feetX - (facingZ * aside), feetY + place.HeightMetres, feetZ + (facingX * aside));
        var (back, up) = (place.DistanceMetres * Math.Cos(down), place.DistanceMetres * Math.Sin(down));
        var (x, z) = (aboutX - (facingX * back), aboutZ - (facingZ * back));
        var y = Math.Max(aboutY + up, groundAt(x, z) + clearanceMetres);
        return new CameraPose(x, y, z, aboutX + (facingX * back), aboutY - up, aboutZ + (facingZ * back));
    }

    /// <summary>A pose on the way from one to another.</summary>
    /// <param name="from">The pose at 0.</param>
    /// <param name="to">The pose at 1.</param>
    /// <param name="share">How much of the way is gone.</param>
    public static CameraPose Between(CameraPose from, CameraPose to, double share)
    {
        double On(double a, double b) => a + ((b - a) * share);
        return new CameraPose(On(from.X, to.X), On(from.Y, to.Y), On(from.Z, to.Z), On(from.LookX, to.LookX), On(from.LookY, to.LookY), On(from.LookZ, to.LookZ));
    }
}

/// <summary>Which camera a player has chosen.</summary>
/// <param name="IsOn">Whether it is the one over the shoulder.</param>
/// <param name="IsLeft">Whether that is the left shoulder.</param>
public readonly record struct ShoulderChoice(bool IsOn, bool IsLeft)
{
    /// <summary>The choice as one word, to be kept.</summary>
    public string Word => (IsOn, IsLeft) switch { (true, true) => "left", (true, false) => "right", (false, true) => "usual-left", _ => "usual" };

    /// <summary>The choice that a word says; the usual camera for any other word.</summary>
    public static ShoulderChoice Of(string? word) => word switch { "left" => new(true, true), "right" => new(true, false), "usual-left" => new(false, true), _ => default };
}

/// <summary>
/// One key for both: a tap goes over to the other camera and back, and holding it changes the shoulder. Held with the usual camera it brings the one over the shoulder, as a tap does, so that no hold is without an answer.
/// </summary>
public sealed class ShoulderKey(ShoulderChoice first)
{
    private long? downAt;
    private bool isAnswered;

    /// <summary>What is chosen now.</summary>
    public ShoulderChoice Choice { get; private set; } = first;

    /// <summary>The key as it is now; asked every frame.</summary>
    /// <returns>Whether the choice was changed by it.</returns>
    public bool Look(bool isDown, long nowMs)
    {
        var before = Choice;
        if (isDown)
        {
            downAt ??= nowMs;
            if (!isAnswered && nowMs - downAt >= Shoulder.HeldMs)
            {
                isAnswered = true;
                Choice = Choice.IsOn ? Choice with { IsLeft = !Choice.IsLeft } : Choice with { IsOn = true };
            }
        }
        else
        {
            if (downAt is not null && !isAnswered)
            {
                Choice = Choice with { IsOn = !Choice.IsOn };
            }

            (downAt, isAnswered) = (null, false);
        }

        return before != Choice;
    }

    /// <summary>The key is no longer this window's: what was begun with it comes to nothing.</summary>
    public void Forget() => (downAt, isAnswered) = (null, false);
}
