using Gametest.Generators;
using Godot;

namespace Gametest.Client;

/// <summary>
/// The camera of the highland place. It goes round a point at an angle and a distance, as the match's goes round the figure, and never under
/// the ground, nor in the rock or behind it: round the figure's shoulders on the rise and on the way down, and round the silo or its hatch there.
/// </summary>
internal sealed class PlaceCamera
{
    private const float FieldOfViewDegrees = 75;
    private const float NearClipMetres = 0.05f;
    private const float FarMetres = 9_000;
    private const float ZoomPerNotch = 1.12f;
    private const float NearestMetres = 0.5f;
    private const float FurthestMetres = 45;
    private const float LowestDegrees = -35;
    private const float SteepestDegrees = 80;

    // How fast it comes after the figure that walks, of what is left a second.
    private const float Follows = 3.5f;

    private Vector3 pivot;
    private float round;
    private float up;
    private float distance = 5;
    private float shown = 5;
    private Action start = () => { };

    /// <summary>The camera; it is the view's.</summary>
    public Camera3D Node { get; } = new() { Fov = FieldOfViewDegrees, Near = NearClipMetres, Far = FarMetres };

    /// <summary>What it looks at.</summary>
    public Vector3 LooksAt => pivot;

    /// <summary>How far it is from what it looks at: nearer than was asked for where a rock would come between.</summary>
    public float Distance => shown;

    /// <summary>Looks at a point: the way to the camera from there, in degrees from north towards east and up from level, and metres away.</summary>
    public void Look(Vector3 at, float roundDegrees, float upDegrees, float metres)
    {
        (pivot, round, up, distance, shown) = (at, roundDegrees, upDegrees, metres, metres);
        start = () => Look(at, roundDegrees, upDegrees, metres);
    }

    /// <summary>Where it was put last.</summary>
    public void Back() => start();

    /// <summary>Goes with what it looks at.</summary>
    /// <param name="at">Where that is now.</param>
    /// <param name="behindDegrees">The way that is behind it, which the camera comes round to; null where it stays.</param>
    /// <param name="delta">The time since the last frame.</param>
    public void Follow(Vector3 at, float? behindDegrees, double delta)
    {
        var part = 1 - MathF.Exp(-Follows * (float)delta);
        pivot = pivot.Lerp(at, Math.Min(2 * part, 1));
        if (behindDegrees is { } behind)
        {
            round = Mathf.RadToDeg(Mathf.LerpAngle(Mathf.DegToRad(round), Mathf.DegToRad(behind), 0.35f * part));
        }
    }

    /// <summary>Goes round with the mouse.</summary>
    public void Drag(Vector2 pixels)
    {
        round = Mathf.Wrap(round - (pixels.X * (float)CameraSettings.MouseDegreesPerPixel), -180, 180);
        up = Math.Clamp(up + (pixels.Y * (float)CameraSettings.MouseDegreesPerPixel), LowestDegrees, SteepestDegrees);
    }

    /// <summary>Comes nearer, or goes away. Nearer is from where it is, also when a rock has brought it in.</summary>
    public void Zoom(float notches) => distance = Math.Clamp((notches < 0 ? shown : distance) * MathF.Pow(ZoomPerNotch, notches), NearestMetres, FurthestMetres);

    /// <summary>Puts the camera where there is room for it.</summary>
    public void Place(HighlandRoom room)
    {
        var (at, metres) = room.Stand(new System.Numerics.Vector3(pivot.X, pivot.Y, pivot.Z), round, up, distance);
        shown = (float)metres;
        Node.LookAtFromPosition(new Vector3(at.X, at.Y, at.Z), pivot, Vector3.Up);
    }
}
