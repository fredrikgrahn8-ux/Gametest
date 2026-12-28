namespace Gametest.Rules.Camera;

/// <summary>Which way the character faces, and which way the camera looks from there.</summary>
/// <param name="HeadingDegrees">The way the character faces.</param>
/// <param name="CameraOffsetDegrees">How far round from that the camera looks.</param>
public readonly record struct Facing(double HeadingDegrees, double CameraOffsetDegrees);

/// <summary>How the camera and the character turn: the camera alone, or the character coming round to where the camera looks.</summary>
public static class TurnAbout
{
    /// <summary>How fast the character comes round to the camera.</summary>
    public const double DegreesPerSecond = 720;

    /// <summary>The camera alone turns. Both angles are given back in (-180, 180].</summary>
    public static Facing Looks(Facing was, double degrees) => new(Wrapped(was.HeadingDegrees), Wrapped(was.CameraOffsetDegrees + degrees));

    /// <summary>The character turns toward the camera, the shorter way, and the camera stays where it looks.</summary>
    public static Facing ComesRound(Facing was, double seconds)
    {
        var offset = Wrapped(was.CameraOffsetDegrees);
        var most = seconds * DegreesPerSecond;
        var turned = Math.Clamp(offset, -most, most);
        return new Facing(Wrapped(was.HeadingDegrees + turned), offset - turned);
    }

    /// <summary>Whether the character is to come round in this frame; asked once a frame.</summary>
    /// <param name="was">What this said the frame before.</param>
    /// <param name="does">What the mouse buttons do.</param>
    /// <param name="staysPut">Whether the character works, or lies there: it is not turned then, and what was under way is over.</param>
    /// <param name="offsetDegrees">How far the camera is round from the character.</param>
    public static bool IsComingRound(bool was, MouseDoes does, bool staysPut, double offsetDegrees) =>
        !staysPut && (does == MouseDoes.Turns || (was && does != MouseDoes.Looks && offsetDegrees != 0));

    private static double Wrapped(double degrees)
    {
        var within = degrees % 360;
        return within > 180 ? within - 360 : within <= -180 ? within + 360 : within;
    }
}
