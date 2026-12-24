using Gametest.Generators;
using Gametest.Logic.Outposts;
using Godot;

namespace Gametest.Client;

/// <summary>A place that the outpost is looked at from.</summary>
/// <param name="Word">Its name on the bench and in the album.</param>
/// <param name="Stands">Where the figure stands, east and north in metres from the town's middle.</param>
/// <param name="Faces">What it faces.</param>
/// <param name="Round">The way from it to the camera, in degrees from north towards east.</param>
/// <param name="Up">And up from level.</param>
/// <param name="Metres">How far off.</param>
internal sealed record OutpostSpot(string Word, Vector2 Stands, Vector2 Faces, float Round, float Up, float Metres);

/// <summary>
/// One who visits the outpost: where the figure stands, what the camera looks at from there, and the way in from the gate. The camera goes round the figure's shoulders, and never under the ground nor through a wall.
/// </summary>
internal sealed class OutpostVisit(PlaceFigure figure, PlaceCamera camera, PlaceGround ground)
{
    private const float ShouldersMetres = 1.55f;
    private const float ZoomPerNotch = 1.12f;
    private const float NearestMetres = 0.6f;
    private const float FurthestMetres = 60;
    private const float OverGroundMetres = 0.25f;

    // The way in: from outside the gate, past the board, over the yard and to the counter.
    private static readonly (double X, double Z)[] WayIn =
        [(66, -25.5), (54, -24), (42, -21.6), (34, -19.5), (30, -17.4), (22, -13), (12, -6), (3, 3), (-3, 11), (-5, 14.6)];

    private float round;
    private float up;
    private float distance = 5;
    private Vector3 looksAt;
    private bool follows;
    private Action start = () => { };

    /// <summary>The places.</summary>
    public static IReadOnlyList<OutpostSpot> Spots { get; } =
    [
        new("at-the-gate", new(63, -25.6f), new(54, -24), 97, 9, 4.6f),
        new("in-the-yard", new(17, -11), new(0, 6), 131, 9, 4.6f),
        new("at-the-board", new(30, -15.2f), new(30.4f, -13), 194, 6, 4.2f),
        new("at-the-counter", new(-5, 14.4f), new(-5, 17), 160, -3, 3.4f),
        new("at-the-lockers", new(-15.4f, -20.3f), new(-18, -20.3f), 76, 0, 3.9f),
        new("coming-home", new(210, -98), new(0, 0), 107, 6, 4.6f),
        new("from-the-silo", new(560, -250), new(0, 0), 113, 6, 4.6f),
    ];

    /// <summary>A point on the way in, so much of it.</summary>
    public static (double X, double Z) OnWayIn(double share)
    {
        var length = 0.0;
        for (var i = 0; i + 1 < WayIn.Length; i++)
        {
            length += Between(i);
        }

        var left = Math.Clamp(share, 0, 1) * length;
        for (var i = 0; i + 1 < WayIn.Length; i++)
        {
            var part = Between(i);
            if (left <= part || i + 2 == WayIn.Length)
            {
                var t = Math.Min(left / part, 1);
                return (WayIn[i].X + (t * (WayIn[i + 1].X - WayIn[i].X)), WayIn[i].Z + (t * (WayIn[i + 1].Z - WayIn[i].Z)));
            }

            left -= part;
        }

        return WayIn[^1];

        static double Between(int i) => Math.Sqrt(Math.Pow(WayIn[i + 1].X - WayIn[i].X, 2) + Math.Pow(WayIn[i + 1].Z - WayIn[i].Z, 2));
    }

    /// <summary>Goes to one of the places.</summary>
    public void Go(OutpostSpot spot)
    {
        figure.Stand(new Vector3(spot.Stands.X, 0, spot.Stands.Y), new Vector3(spot.Faces.X - spot.Stands.X, 0, spot.Faces.Y - spot.Stands.Y), HoldPose.AtRest);
        follows = true;
        Look(Shoulders(), spot.Round, spot.Up, spot.Metres);
    }

    /// <summary>Walks in from outside the gate to the counter; or stops, when it walks.</summary>
    public void WalkIn()
    {
        if (figure.Walks)
        {
            figure.Walk(false);
            return;
        }

        figure.StandOnPath(0, HoldPose.AtRest);
        follows = true;
        Look(Shoulders(), Mathf.RadToDeg(figure.Turn) - 10, 10, 4.6f);
        figure.Walk(true);
    }

    /// <summary>Looks at a point from a way and a distance, and stays there.</summary>
    public void LookFrom(Vector3 at, float roundDegrees, float upDegrees, float metres)
    {
        follows = false;
        Look(at, roundDegrees, upDegrees, metres);
    }

    /// <summary>Where it was put last.</summary>
    public void Back() => start();

    /// <summary>Goes round with the mouse.</summary>
    public void Drag(Vector2 pixels)
    {
        round = Mathf.Wrap(round - (pixels.X * (float)CameraSettings.MouseDegreesPerPixel), -180, 180);
        up = Math.Clamp(up + (pixels.Y * (float)CameraSettings.MouseDegreesPerPixel), -35, 80);
    }

    /// <summary>Comes nearer, or goes away.</summary>
    public void Zoom(float notches) => distance = Math.Clamp(distance * MathF.Pow(ZoomPerNotch, notches), NearestMetres, FurthestMetres);

    /// <summary>One frame more.</summary>
    public void Move(double delta)
    {
        figure.Move(delta);
        if (follows)
        {
            var part = 1 - MathF.Exp(-3.5f * (float)delta);
            looksAt = looksAt.Lerp(Shoulders(), Math.Min(2 * part, 1));
            if (figure.Walks)
            {
                round = Mathf.RadToDeg(Mathf.LerpAngle(Mathf.DegToRad(round), figure.Turn, 0.35f * part));
            }
        }

        var (sinRound, cosRound) = MathF.SinCos(Mathf.DegToRad(round));
        var (sinUp, cosUp) = MathF.SinCos(Mathf.DegToRad(up));
        var way = new Vector3(sinRound * cosUp, sinUp, cosRound * cosUp);
        var free = Free(way);
        var from = looksAt + (free * way);
        from.Y = Math.Max(from.Y, ground.OnGround(from).Y + OverGroundMetres);
        // The light asks the camera what it looks at and from how far.
        camera.Look(looksAt, round, up, free);
        camera.Node.LookAtFromPosition(from, looksAt, Vector3.Up);
    }

    /// <summary>How far the camera can go out that way before a wall is in its way.</summary>
    private float Free(Vector3 way)
    {
        const float step = 0.1f;
        const float inside = 0.25f;
        if (!OutpostPlan.HasRoom(100 * looksAt.X, 100 * looksAt.Z, 20))
        {
            return distance;
        }

        for (var metres = step; metres < distance; metres += step)
        {
            var at = looksAt + (way * metres);
            var over = at.Y - ground.OnGround(at).Y;
            if (OutpostPlan.Solids.Any(s => s.HighCm / 100f > over && s.On.From(100 * at.X, 100 * at.Z) < 100 * inside))
            {
                return Math.Max(metres - step, NearestMetres);
            }
        }

        return distance;
    }

    private void Look(Vector3 at, float roundDegrees, float upDegrees, float metres)
    {
        (looksAt, round, up, distance) = (at, roundDegrees, upDegrees, metres);
        start = () => Look(at, roundDegrees, upDegrees, metres);
    }

    private Vector3 Shoulders() => figure.Node.Position + (ShouldersMetres * Vector3.Up);
}
