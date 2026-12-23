using Gametest.Rules.Camera;
using Godot;

namespace Gametest.Client;

/// <summary>
/// The camera of the view of the carbine in hands. It goes round the figure at an angle and a distance, in one of two ways:
/// as the match's own rig has it, behind the figure, and from there nearer until it goes round the carbine itself; or over
/// the right shoulder, looking where the figure looks. It is never within the figure or what it holds.
/// </summary>
internal sealed class HandsCamera
{
    private const float NearClipMetres = 0.05f;

    // From here and nearer it looks at the carbine, and at the match's distance as the match's does.
    private const float NearestMetres = 0.35f;
    private const float LooksAtCarbineMetres = 1.6f;
    private const float ZoomPerNotch = 1.12f;
    private const float SteepestDegrees = 85f;
    private const float LowestDegrees = -30f;

    // Over the shoulder: the point that it goes round is so far up from the feet and to the right of them, and it looks at
    // what is this far ahead of that point.
    private const float ShoulderUpMetres = 1.68f;
    private const float ShoulderAsideMetres = 0.6f;
    private const float ShoulderAheadMetres = 12f;
    private const double ShoulderPitchDegrees = 7;
    private const double ShoulderDistanceMetres = 1.35;

    // Where it starts: before the figure and to its right, so near that both the figure and what it holds are well seen.
    private const double FrontRoundDegrees = -128;
    private const double FrontUpDegrees = 6;
    private const double FrontDistanceMetres = 1.65;

    // It keeps so far from the figure's skin, looks for room in such steps, and comes back in so fast when there is room.
    private const float SkinMetres = 0.09f;
    private const float StepMetres = 0.02f;
    private const float FarthestStepMetres = 1.2f;
    private const float BackPerSecond = 0.8f;

    private double round;
    private double up;
    private double distance;
    private float pushed;
    private Action start;

    public HandsCamera()
    {
        start = Front;
        Front();
    }

    public Camera3D Node { get; } = new() { Near = NearClipMetres };

    /// <summary>Whether it is over the shoulder.</summary>
    public bool OverShoulder { get; private set; }

    /// <summary>From before the figure and a little to its right.</summary>
    public void Front()
    {
        Look(FrontRoundDegrees, FrontUpDegrees, FrontDistanceMetres);
        start = Front;
    }

    /// <summary>Where the match's camera is.</summary>
    public void AsPlayer()
    {
        Look(0, CameraRig.DefaultPitchDegrees, CameraRig.DefaultDistanceMetres);
        start = AsPlayer;
    }

    /// <summary>To the last of the three places that was gone to.</summary>
    public void Back() => start();

    /// <summary>A little over the right shoulder.</summary>
    public void Shoulder()
    {
        Look(0, ShoulderPitchDegrees, ShoulderDistanceMetres);
        OverShoulder = true;
        start = Shoulder;
    }

    /// <summary>Round the figure: degrees from behind it, degrees up from level, and metres away.</summary>
    public void Look(double asRound, double asUp, double asDistance)
    {
        (round, up, distance) = (asRound, asUp, asDistance);
        OverShoulder = false;
        pushed = 0;
    }

    /// <summary>Goes round with the mouse, as the match's camera does.</summary>
    public void Drag(Vector2 pixels)
    {
        round = Mathf.Wrap(round + (pixels.X * CameraSettings.MouseDegreesPerPixel), -180, 180);
        up = Math.Clamp(up + (pixels.Y * CameraSettings.MouseDegreesPerPixel), LowestDegrees, SteepestDegrees);
    }

    /// <summary>Comes nearer, or goes away.</summary>
    public void Zoom(float notches) => distance = Math.Clamp(
        distance * MathF.Pow(ZoomPerNotch, notches), NearestMetres, CameraSettings.MaxDistanceMetres);

    /// <summary>Puts the camera where it is to be.</summary>
    /// <param name="feet">Where the figure stands.</param>
    /// <param name="heading">Which way it faces, by the match's heading.</param>
    /// <param name="hands">The middle between the hands.</param>
    /// <param name="ground">The ground's height at x and z.</param>
    /// <param name="room">How far a point is from the figure's skin and what it holds; less than nothing within them.</param>
    /// <param name="delta">The time since the last frame.</param>
    public void Place(Vector3 feet, double heading, Vector3 hands, Func<double, double, double> ground, Func<Vector3, float> room, double delta)
    {
        var (from, at) = OverShoulder ? FromShoulder(feet, heading) : FromRig(feet, heading, hands, ground);
        var away = (from - at).Normalized();
        var needed = 0f;
        while (needed < FarthestStepMetres && room(from + (needed * away)) < SkinMetres)
        {
            needed += StepMetres;
        }

        pushed = Math.Max(needed, pushed - (BackPerSecond * (float)delta));
        from += pushed * away;
        from.Y = Math.Max(from.Y, (float)ground(from.X, from.Z) + (2 * NearClipMetres));
        Node.LookAtFromPosition(from, at, Vector3.Up);
    }

    private (Vector3 From, Vector3 At) FromShoulder(Vector3 feet, double heading)
    {
        var turn = Mathf.DegToRad(heading + round);
        var (sin, cos) = ((float)Math.Sin(turn), (float)Math.Cos(turn));
        var tilt = (float)Mathf.DegToRad(up);
        var looks = (new Vector3(sin, 0, -cos) * MathF.Cos(tilt)) + (Vector3.Down * MathF.Sin(tilt));
        var pivot = feet + (Vector3.Up * ShoulderUpMetres) + (new Vector3(cos, 0, sin) * ShoulderAsideMetres);
        return (pivot - (looks * (float)distance), pivot + (looks * ShoulderAheadMetres));
    }

    private (Vector3 From, Vector3 At) FromRig(Vector3 feet, double heading, Vector3 hands, Func<double, double, double> ground)
    {
        var pose = CameraRig.Pose(feet.X, feet.Y, feet.Z, heading, round, up, distance, ground, CameraSettings.GroundClearanceMetres);
        var from = new Vector3((float)pose.X, (float)pose.Y, (float)pose.Z);
        var at = new Vector3((float)pose.LookX, (float)pose.LookY, (float)pose.LookZ);
        var near = 1 - (float)Mathf.SmoothStep(LooksAtCarbineMetres, CameraRig.DefaultDistanceMetres, distance);
        return (from + (near * (hands - feet)), at.Lerp(hands, near));
    }
}
