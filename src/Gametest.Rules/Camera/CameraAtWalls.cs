using System.Numerics;

namespace Gametest.Rules.Camera;

/// <summary>
/// The camera with something solid behind the player. It is never in what is solid nor on its other side, so it comes in; and before it has come in so far that the player's own head fills the picture, it goes up over the player, along the wall,
/// as far as it must to have room again. It stays in the upright plane through the player that it was in and looks the same way over the ground: what is ahead stays ahead. With nothing in the way it is exactly where it was wanted.
/// </summary>
public sealed class CameraAtWalls
{
    /// <summary>So much room the camera is to have from the player's head, in metres; with less it goes up. Zoomed in nearer than that it needs no more than it had.</summary>
    public const double EnoughMetres = 1.8;

    /// <summary>So far from what is solid it keeps to every side, in metres: farther than the corners of the nearest that it draws.</summary>
    public const double AsideMetres = 0.15;

    /// <summary>The farthest that it goes up, in degrees from level: a little past straight over the head, for what sticks out from a wall over one who stands close to it.</summary>
    public const double SteepestDegrees = 104;

    // Up at once, but not in one picture; and down again as gently as it goes out.
    private const double UpDegreesPerSecond = 300;
    private const double DownDegreesPerSecond = 90;

    // Over the player it looks farther ahead than it was to, so that the land is seen as far as it goes; but while the player works nearer, so that the hands are seen. In shares of the way from the player to what it was to look at.
    private const double LooksFarther = 0.4;
    private const double LooksNearer = 0.5;
    private const double TurnsToWorkSeconds = 0.5;

    // But never so far ahead that the player's own hat goes out of the picture: this place on its front, from the point that is the head, stays a little over the picture's lower edge. The match's camera sees 75 degrees from the lower edge to the upper.
    private const double HatOverMetres = 0.3;
    private const double HatAheadMetres = 0.12;
    private const double HatFromMiddleDegrees = 36.3;

    // Of the way to what is close beside the head, so much is gone.
    private const double ShareBeside = 0.8;

    private const int Tries = 10;
    private const int Halvings = 5;

    // So much more than it must it may be lifted, in degrees.
    private const double Slack = 1;
    private const double DegreesToRadians = Math.PI / 180;

    private readonly CameraReach reach = new();
    private double stands;
    private double lifted;
    private double atWork;

    /// <summary>How much of the way between two places is free, 0 to 1.</summary>
    public delegate double Sight(Vector3 from, Vector3 to);

    /// <summary>Where the camera is now.</summary>
    /// <param name="wanted">Where it would be with nothing in the way.</param>
    /// <param name="head">The player's head, that it is always to have in sight.</param>
    /// <param name="sight">What is solid.</param>
    /// <param name="works">Whether the player works with the hands.</param>
    /// <param name="seconds">How long the picture took.</param>
    public CameraPose Of(CameraPose wanted, Vector3 head, Sight sight, bool works, double seconds)
    {
        ArgumentNullException.ThrowIfNull(sight);
        atWork = Toward(atWork, works ? 1 : 0, seconds / TurnsToWorkSeconds);
        var arm = new Arm(head, new Vector3((float)wanted.X, (float)wanted.Y, (float)wanted.Z) - head, sight);
        var room = arm.Room(0);
        var enough = Math.Min(arm.Metres, EnoughMetres);
        var to = room >= enough ? 0 : arm.Lift(enough, stands);
        stands = to;
        lifted = Toward(lifted, to, seconds * (to > lifted ? UpDegreesPerSecond : DownDegreesPerSecond));
        if (lifted > 0)
        {
            // Over the player it has no more room than it needs: it is not to look down from the top of the wall.
            room = Math.Min(arm.Room(lifted), EnoughMetres);
        }

        var metres = reach.Of(arm.Metres, room, seconds);
        return lifted <= 0 && metres >= arm.Metres ? wanted : Looking(wanted, head, arm.At(lifted, metres), lifted <= 0 ? 0 : lifted / arm.Most);
    }

    private static double Toward(double from, double to, double step) => to > from ? Math.Min(to, from + step) : Math.Max(to, from - step);

    private static double Smooth(double share) => share * share * (3 - (2 * share));

    /// <summary>From another place the same way over the ground, at what is as high as before and as far ahead of the player; farther or nearer the more it is lifted.</summary>
    private CameraPose Looking(CameraPose wanted, Vector3 head, Vector3 at, double lift)
    {
        var (aheadX, aheadZ) = (wanted.LookX - wanted.X, wanted.LookZ - wanted.Z);
        var length = Math.Sqrt((aheadX * aheadX) + (aheadZ * aheadZ));
        if (length < 1e-6)
        {
            return wanted with { X = at.X, Y = at.Y, Z = at.Z };
        }

        (aheadX, aheadZ) = (aheadX / length, aheadZ / length);
        double Ahead(double x, double z) => ((x - head.X) * aheadX) + ((z - head.Z) * aheadZ);
        var farther = Smooth(Math.Clamp(lift, 0, 1)) * (LooksFarther - ((LooksFarther + LooksNearer) * Smooth(atWork)));
        var far = (Ahead(wanted.LookX, wanted.LookZ) * (1 + farther)) - Ahead(at.X, at.Z);
        if (lift > 0)
        {
            // So steeply down it looks at the least.
            var least = (Math.Atan2(at.Y - head.Y - HatOverMetres, HatAheadMetres - Ahead(at.X, at.Z)) / DegreesToRadians) - HatFromMiddleDegrees;
            far = least <= 0 ? far : Math.Min(far, (at.Y - wanted.LookY) / Math.Tan(least * DegreesToRadians));
        }

        return new CameraPose(at.X, at.Y, at.Z, at.X + (aheadX * far), wanted.LookY, at.Z + (aheadZ * far));
    }

    /// <summary>The straight line from the head to where the camera is wanted, and the same line lifted.</summary>
    private readonly struct Arm
    {
        private readonly Vector3 head;
        private readonly Sight sight;
        private readonly Vector3 back;
        private readonly double level;

        public Arm(Vector3 head, Vector3 way, Sight sight)
        {
            (this.head, this.sight, Metres) = (head, sight, way.Length());
            var flat = way with { Y = 0 };
            back = flat.LengthSquared() < 1e-6f ? Vector3.Zero : Vector3.Normalize(flat);
            level = Math.Atan2(way.Y, flat.Length()) / DegreesToRadians;
        }

        public double Metres { get; }

        /// <summary>The most that it can be lifted, in degrees.</summary>
        public double Most => SteepestDegrees - level;

        public Vector3 Way(double lift)
        {
            var up = (level + lift) * DegreesToRadians;
            return (back * (float)Math.Cos(up)) + (Vector3.UnitY * (float)Math.Sin(up));
        }

        /// <summary>The least that it is to be lifted to have so much room; where it has that nowhere, where it has most. Who stands still is asked for no more than whether that is so still.</summary>
        public double Lift(double enough, double before)
        {
            var most = Most;
            if (most <= 0 || back == Vector3.Zero)
            {
                return 0;
            }

            if (before > Slack && before <= most && Room(before) >= enough && Room(before - Slack) < enough)
            {
                return before;
            }

            var (best, bestRoom) = (0.0, Room(0));
            for (var i = 1; i <= Tries && bestRoom < enough; i++)
            {
                var lift = most * i / Tries;
                var room = Room(lift);
                if (room > bestRoom)
                {
                    (best, bestRoom) = (lift, room);
                }
            }

            return bestRoom < enough ? best : Least(Math.Max(0, best - (most / Tries)), best, enough);
        }

        /// <summary>The place so far from the head. What was let pass as a post at the whole length of the way, and from there is none, is not between.</summary>
        public Vector3 At(double lift, double metres)
        {
            var way = Way(lift);
            var free = sight(head, head + (way * (float)metres));
            return head + (way * (float)(free >= 1 ? metres : Math.Max(0, (free * metres) - CameraReach.KeepsMetres)));
        }

        /// <summary>How far it can go from the head this way: it stops before what is solid, and so does what is beside it.</summary>
        public double Room(double lift)
        {
            var way = Way(lift);
            var side = Vector3.Normalize(Vector3.Cross(back == Vector3.Zero ? Vector3.UnitX : back, Vector3.UnitY)) * (float)AsideMetres;
            var over = Vector3.Normalize(Vector3.Cross(side, way)) * (float)AsideMetres;
            var room = Room(way, Vector3.Zero);
            foreach (var aside in new[] { side, -side, over, -over })
            {
                room = Math.Min(room, Room(way, aside));
            }

            return room;
        }

        private double Room(Vector3 way, Vector3 aside)
        {
            // Where the head itself is nearer to it than the camera keeps, no more room is asked for there than there is.
            var beside = aside == Vector3.Zero ? 1 : sight(head, head + aside);
            var from = beside >= 1 ? head + aside : head + (aside * (float)(ShareBeside * beside));
            var far = Metres + CameraReach.KeepsMetres;
            var free = sight(from, from + (way * (float)far));
            return free >= 1 ? Metres : Math.Max(0, (free * far) - CameraReach.KeepsMetres);
        }

        private double Least(double few, double most, double enough)
        {
            for (var i = 0; i < Halvings; i++)
            {
                var middle = (few + most) / 2;
                (few, most) = Room(middle) >= enough ? (few, middle) : (middle, most);
            }

            return most;
        }
    }
}
