using System.Numerics;

namespace Gametest.Rules.Camera;

/// <summary>Whether the camera is in somebody, who is then not drawn: from within, a body is a dark room with holes for eyes. Bodies are not walls: a camera that was kept out of them would start each time that somebody went by.</summary>
public static class CameraInBody
{
    /// <summary>A body with what it carries is so far from its middle to its back, in metres on the ground; and so far one must be from it to see it again, so that nobody comes and goes at the edge.</summary>
    public const double InMetres = 0.45;

    /// <inheritdoc cref="InMetres"/>
    public const double OutMetres = 0.55;

    /// <summary>The crown of the hat is not higher over the feet than this, in metres.</summary>
    public const double HighMetres = 2;

    /// <summary>Whether it is in one who stands there.</summary>
    /// <param name="camera">Where the camera is.</param>
    /// <param name="feet">Where the feet are.</param>
    /// <param name="was">Whether it was so in the picture before.</param>
    public static bool Is(Vector3 camera, Vector3 feet, bool was)
    {
        var way = camera - feet;
        var out_ = was ? OutMetres : InMetres;
        return way.Y > -out_ && way.Y < HighMetres + (was ? OutMetres - InMetres : 0) && (way with { Y = 0 }).Length() < out_;
    }
}
