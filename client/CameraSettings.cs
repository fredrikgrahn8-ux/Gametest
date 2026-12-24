using Gametest.Rules.Camera;

namespace Gametest.Client;

/// <summary>
/// The settings of the match's third-person camera. These are the AI's first figures, chosen on 19 December 2026; the
/// owner changes them by playing. The default pitch and distance are not here: they are today's camera, from
/// <see cref="Gametest.Rules.Camera.CameraRig"/>.
/// </summary>
public static class CameraSettings
{
    /// <summary>The nearest the camera comes to the feet, in metres.</summary>
    public const double MinDistanceMetres = 2;

    /// <summary>The farthest the camera goes from the feet, in metres.</summary>
    public const double MaxDistanceMetres = 12;

    /// <summary>How far one step of <c>zoom_in</c> or <c>zoom_out</c> moves the camera, in metres.</summary>
    public const double ZoomStepMetres = 0.5;

    /// <summary>The lowest pitch, in degrees: the camera nearly level with the feet. On flat ground the clearance lift makes anything lower the same as this.</summary>
    public const double MinPitchDegrees = -5;

    /// <summary>The highest pitch, in degrees: the camera over the character, looking down.</summary>
    public const double MaxPitchDegrees = 60;

    /// <summary>How far one pixel of mouse motion turns or tilts, in degrees.</summary>
    public const double MouseDegreesPerPixel = 0.2;

    /// <summary>How fast a fully pushed right stick turns or tilts, in degrees a second.</summary>
    public const double StickDegreesPerSecond = 150;

    /// <summary>The least height of the camera over the drawn ground under it, in metres.</summary>
    public const double GroundClearanceMetres = 0.3;

    /// <summary>How high over the feet the point is that the camera is always to have in sight, past walls and roofs, in metres.</summary>
    public const float HeadMetres = 1.5f;

    /// <summary>How fast the camera comes back behind the character when <c>free_look</c> is let go, in degrees a second.</summary>
    public const double FreeLookReturnDegreesPerSecond = 360;

    /// <summary>The camera over the shoulder as it is at first: the point it turns about is this high, this far to the side, and the camera this far behind it, in metres.</summary>
    public static readonly ShoulderPlace OverShoulder = new(1.5, 0.5, 1.9);

    /// <summary>The nearest and the farthest that <c>zoom_in</c> and <c>zoom_out</c> take it behind that point, in metres.</summary>
    public const double MinShoulderMetres = 1.3;

    /// <inheritdoc cref="MinShoulderMetres"/>
    public const double MaxShoulderMetres = 3;

    /// <summary>How far one step of them goes there, in metres.</summary>
    public const double ShoulderStepMetres = 0.2;

    /// <summary>How long it takes to go over from one camera to the other, or from shoulder to shoulder, in seconds.</summary>
    public const double ShoulderSeconds = 0.25;
}
