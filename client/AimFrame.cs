using Godot;

namespace Gametest.Client;

/// <summary>Where the frame of one who aims stands round a player, and how high what is said over the player must be to be clear of it.</summary>
internal static class AimFrame
{
    private const float PlayerMetres = 1.9f;
    private const float Air = 0.12f;
    private const float Width = 0.75f;
    private const float LeastPixels = 24f;

    // For the frame's own line, and for what reaches under the letters' line.
    private const float ClearPixels = 4f;

    /// <summary>The frame round a player as the camera sees them, in the window's pixels.</summary>
    /// <param name="camera">The camera, which has the player before it.</param>
    /// <param name="feet">Where the player stands.</param>
    public static Rect2 Round(Camera3D camera, Vector3 feet)
    {
        ArgumentNullException.ThrowIfNull(camera);
        var (foot, head) = (camera.UnprojectPosition(feet), camera.UnprojectPosition(feet + new Vector3(0, PlayerMetres, 0)));
        var height = Math.Max(LeastPixels, foot.Y - head.Y);
        return new Rect2(foot - new Vector2(height * Width / 2, height), new Vector2(height * Width, height)).Grow(height * Air);
    }

    /// <summary>
    /// As much of a frame as there is room for in the window: it is cut off at the edge, as the player is, and not moved from them. Of one who is
    /// wholly outside, a little stands at the edge nearest to them.
    /// </summary>
    /// <param name="frame">The frame.</param>
    /// <param name="window">The window's size.</param>
    public static Rect2 Within(Rect2 frame, Vector2 window)
    {
        var least = new Vector2(LeastPixels, LeastPixels);
        var from = frame.Position.Clamp(Vector2.Zero, window - least);
        return new Rect2(from, frame.End.Clamp(least, window) - from);
    }

    /// <summary>How many of the window's pixels a place over a player must be raised for the frame to be clear of it; less than 0 for as much as it is clear already.</summary>
    /// <param name="camera">The camera.</param>
    /// <param name="feet">Where the player stands.</param>
    /// <param name="place">The place over the player.</param>
    public static float Lift(Camera3D camera, Vector3 feet, Vector3 place)
    {
        ArgumentNullException.ThrowIfNull(camera);
        return camera.IsPositionBehind(feet) || camera.IsPositionBehind(place) ? 0 : camera.UnprojectPosition(place).Y - Round(camera, feet).Position.Y + ClearPixels;
    }
}
