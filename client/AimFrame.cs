using Gametest.Rules.Gui;
using Godot;

namespace Gametest.Client;

/// <summary>Where the frame of one who aims stands round a player, and the corners round a thing that is marked; and how high what is said over the player must be to be clear of it.</summary>
internal static class AimFrame
{
    private const float PlayerMetres = 1.9f;
    private const float Air = 0.12f;
    private const float Width = 0.75f;
    private const float LeastPixels = 24f;

    // Nearer to the camera's own plane than this, in metres, nothing is reckoned in the picture.
    private const float NearMetres = 0.05f;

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

    /// <summary>The frame round boxes as the camera sees them, cut off at the window; empty where none of them is before the camera and in the window.</summary>
    /// <param name="camera">The camera.</param>
    /// <param name="boxes">The boxes, which have one frame together.</param>
    /// <param name="window">The window's size.</param>
    public static Rect2 Round(Camera3D camera, IEnumerable<PointedBox> boxes, Vector2 window)
    {
        ArgumentNullException.ThrowIfNull(camera);
        ArgumentNullException.ThrowIfNull(boxes);
        Rect2? whole = null;
        foreach (var at in boxes.SelectMany(b => Before(camera, b)).Select(p => camera.UnprojectPosition(p)))
        {
            whole = whole?.Expand(at) ?? new Rect2(at, Vector2.Zero);
        }

        if (whole is not { } seen || !new Rect2(Vector2.Zero, window).Intersects(seen, true))
        {
            return default;
        }

        var small = (new Vector2(LeastPixels, LeastPixels) - seen.Size).Max(Vector2.Zero) / 2;
        return Within(seen.GrowIndividual(small.X, small.Y, small.X, small.Y).Grow(Math.Min(seen.Size.X, seen.Size.Y) * Air), window);
    }

    // The ends of a box's edges; of one that goes past the camera, as far as it is before it.
    private static IEnumerable<Vector3> Before(Camera3D camera, PointedBox box)
    {
        var (sin, cos) = MathF.SinCos(box.TurnDegrees * MathF.PI / 180);
        Vector3[] sides = [new Vector3(cos, 0, sin) * box.WideMetres / 2, Vector3.Up * box.HighMetres / 2, new Vector3(-sin, 0, cos) * box.DeepMetres / 2];
        var middle = new Vector3(box.Middle.X, box.Middle.Y, box.Middle.Z);
        float DepthOf(Vector3 at) => (at - camera.GlobalPosition).Dot(-camera.GlobalBasis.Z);
        foreach (var along in sides)
        {
            var (one, other) = (sides.First(s => s != along), sides.Last(s => s != along));
            foreach (var edge in new[] { one + other, one - other, other - one, -one - other })
            {
                var (from, to) = (middle + edge - along, middle + edge + along);
                var (near, far) = DepthOf(from) < DepthOf(to) ? (from, to) : (to, from);
                if (DepthOf(far) < NearMetres)
                {
                    continue;
                }

                yield return far;
                yield return DepthOf(near) >= NearMetres ? near : near.Lerp(far, (NearMetres - DepthOf(near)) / (DepthOf(far) - DepthOf(near)));
            }
        }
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
