using System.Numerics;

namespace Gametest.Rules.Camera;

/// <summary>
/// The camera with something solid behind the player. It is never in what is solid, and never stays on its other side, so it comes in; what is thin, as a post, it lets stand between. And before it has come in so far that the player's own head fills the picture, it goes up over the player, along the wall,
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

    // But never so far ahead that the player's own hat goes out of the picture: this place on it, a little before its middle, from the point that is the head, stays a little over the picture's lower edge. The match's camera sees 75 degrees from the lower edge to the upper.
    private const double HatOverMetres = 0.3;
    private const double HatAheadMetres = 0.05;
    private const double EdgeDegrees = 36.3;

    // And the hat gives way to the land: the ground so far ahead of the player is always in at the upper edge, for someone may stand there. The point that is the head is so high over the feet.
    private const double LandMetres = 16;
    private const double HeadMetres = 1.5;

    // Who has looked up so far from the usual, in degrees, sees as far up as with nothing in the way; and over the player it is so when it is lifted by this share of the most.
    private const double LooksUpDegrees = 25;
    private const double LooksUpWhenLifted = 0.25;

    private const double LeastAhead = 0.2;

    // What is thin is less broad than so many times the metres that the camera keeps aside, or less high: by the rules too what is broader hides who stands behind it. And beside it one sees so much farther, in metres.
    private const int ThinSteps = 4;
    private const double Farther = 0.5;

    // So near it there is to be nothing where it stands, in metres.
    private const double ClearMetres = 0.1;

    // For the sake of a post where it is to stand it comes no nearer than by this, in metres.
    private const double MostNearer = 1.2;

    // Who is far out goes no farther round than this in one picture, in metres.
    private const double MostRound = 0.25;

    // Past straight over the head the player is behind the camera: under a roof, where it has room enough nowhere, only so many metres more are worth that.
    private const double WorthPassing = 0.2;

    private const int Tries = 10;
    private const int Halvings = 5;

    // So much more than it must it may be lifted, in degrees.
    private const double Slack = 1;
    private const double DegreesToRadians = Math.PI / 180;

    private readonly CameraReach reach = new();
    private double stands;
    private double lifted;
    private double metres;
    private double atWork;

    /// <summary>How much of the way between two places is free, 0 to 1.</summary>
    public delegate double Sight(Vector3 from, Vector3 to);

    /// <summary>Where the camera is now.</summary>
    /// <param name="wanted">Where it would be with nothing in the way.</param>
    /// <param name="head">The player's head, that it is always to have in sight.</param>
    /// <param name="sight">What is solid.</param>
    /// <param name="isIn">Whether a place is inside something, where the sight sees only its sides.</param>
    /// <param name="works">Whether the player works with the hands.</param>
    /// <param name="seconds">How long the picture took.</param>
    /// <param name="pitchDegrees">The pitch that the player has chosen: over the player too one looks up with it as far as the horizon.</param>
    public CameraPose Of(CameraPose wanted, Vector3 head, Sight sight, Predicate<Vector3> isIn, bool works, double seconds, double pitchDegrees)
    {
        ArgumentNullException.ThrowIfNull(sight);
        ArgumentNullException.ThrowIfNull(isIn);
        atWork = Toward(atWork, works ? 1 : 0, seconds / TurnsToWorkSeconds);
        var arm = new Arm(head, new Vector3((float)wanted.X, (float)wanted.Y, (float)wanted.Z) - head, sight, isIn);
        var room = arm.Room(0);
        var enough = Math.Min(arm.Metres, EnoughMetres);
        var to = room >= enough ? 0 : arm.Lift(enough, stands);
        stands = to;
        var most = MostRound / Math.Max(metres, MostRound) / DegreesToRadians;
        lifted = Toward(lifted, to, Math.Min(seconds < 0.1 ? most : 180, seconds * (to > lifted ? UpDegreesPerSecond : DownDegreesPerSecond)));
        if (lifted > 0)
        {
            // Over the player it has no more room than it needs: it is not to look down from the top of the wall.
            room = Math.Min(arm.Room(lifted), EnoughMetres);
        }

        var way = arm.Way(lifted);
        metres = reach.Of(arm.Metres, room, m => arm.MayStand(way, m), seconds);
        return lifted <= 0 && metres >= arm.Metres ? wanted : Looking(wanted, head, arm.Outside(way, metres), lifted <= 0 ? 0 : lifted / arm.Most, pitchDegrees);
    }

    private static double Toward(double from, double to, double step) => to > from ? Math.Min(to, from + step) : Math.Max(to, from - step);

    private static double Smooth(double share) => share * share * (3 - (2 * share));

    /// <summary>From another place the same way over the ground, at what is as high as before and as far ahead of the player; farther or nearer the more it is lifted.</summary>
    private CameraPose Looking(CameraPose wanted, Vector3 head, Vector3 at, double lift, double pitchDegrees)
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
        // It may be to look at what is under it, such as one who lies there, and still does not turn round.
        var far = Math.Max(LeastAhead, (Ahead(wanted.LookX, wanted.LookZ) * (1 + farther)) - Ahead(at.X, at.Z));
        if (lift <= 0)
        {
            return new CameraPose(at.X, at.Y, at.Z, at.X + (aheadX * far), wanted.LookY, at.Z + (aheadZ * far));
        }

        // How steeply down it looks: at the least so that the hat is in, but never so that the land is not.
        var over = at.Y - head.Y;
        var down = Down(at.Y - wanted.LookY, far);
        down = Math.Max(down, Math.Min(Down(over - HatOverMetres, HatAheadMetres - Ahead(at.X, at.Z)) - EdgeDegrees, Down(over + HeadMetres, LandMetres - Ahead(at.X, at.Z)) + EdgeDegrees));
        var up = Smooth(Math.Clamp((CameraRig.DefaultPitchDegrees - pitchDegrees) / LooksUpDegrees, 0, 1)) * Smooth(Math.Clamp(lift / LooksUpWhenLifted, 0, 1));
        down += (Down(wanted.Y - wanted.LookY, length) - down) * up;
        return new CameraPose(at.X, at.Y, at.Z, at.X + (aheadX * far), at.Y - (far * Math.Tan(down * DegreesToRadians)), at.Z + (aheadZ * far));
    }

    private static double Down(double metres, double ahead) => Math.Atan2(metres, ahead) / DegreesToRadians;

    /// <summary>The straight line from the head to where the camera is wanted, and the same line lifted.</summary>
    private readonly struct Arm
    {
        private readonly Vector3 head;
        private readonly Sight sight;
        private readonly Predicate<Vector3> isIn;
        private readonly Vector3 back;
        private readonly double level;

        public Arm(Vector3 head, Vector3 way, Sight sight, Predicate<Vector3> isIn)
        {
            (this.head, this.sight, this.isIn, Metres) = (head, sight, isIn, way.Length());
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
                if (room > bestRoom + (level + lift > 90 ? WorthPassing : 0))
                {
                    (best, bestRoom) = (lift, room);
                }
            }

            return bestRoom < enough ? best : Least(Math.Max(0, best - (most / Tries)), best, enough);
        }

        /// <summary>How far it can go from the head this way: it stops before what is solid, and so does what is beside it. Where it is not lifted it goes past what is thin.</summary>
        public double Room(double lift)
        {
            var way = Way(lift);
            var (side, over) = Axes(way);
            // Where there is something so near beside the head there is no way of its own there, and none is asked for.
            Span<double> free = [Free(way, Vector3.Zero, Metres), Free(way, side, Metres), Free(way, -side, Metres), Free(way, over, Metres), Free(way, -over, Metres)];
            var least = free[0];
            var from = Vector3.Zero;
            for (var i = 1; i < free.Length; i++)
            {
                if (free[i] < least)
                {
                    (least, from) = (free[i], (i < 3 ? side : over) * (i % 2 == 1 ? 1 : -1));
                }
            }

            if (least >= Metres)
            {
                // It is let past a post, but not to stand in one.
                return lift > 0 || MayStand(way, Metres) ? Metres : Nearer(way, Metres, Math.Max(0, Metres - MostNearer));
            }

            // What was let pass as a post at the whole length of the way, and from nearer is none, is not between.
            var nearer = sight(head, head + (way * (float)least));
            var room = nearer < 1 ? Math.Max(0, (nearer * least) - CameraReach.KeepsMetres) : least;
            if (lift > 0)
            {
                return room;
            }

            var past = Math.Max(Past(way, from, side, least), Past(way, from, over, least));
            foreach (var one in free)
            {
                past = one > least + Farther ? Math.Min(past, one) : past;
            }

            return past > room ? Nearer(way, past, room) : room;
        }

        // The farthest that it may stand in no more than so far from the head, and not nearer than is said.
        private double Nearer(Vector3 way, double most, double least)
        {
            while (most > least && !MayStand(way, most))
            {
                most -= ClearMetres;
            }

            return Math.Max(most, least);
        }

        /// <summary>The place so far from the head, or if that is in a post the place just before it.</summary>
        public Vector3 Outside(Vector3 way, double metres)
        {
            var nearer = metres;
            while (nearer > metres - MostNearer && isIn(head + (way * (float)nearer)))
            {
                nearer -= ClearMetres;
            }

            return head + (way * (float)Math.Max(0, nearer));
        }

        /// <summary>Whether it stands clear of everything so far this way.</summary>
        public bool MayStand(Vector3 way, double metres)
        {
            var at = head + (way * (float)metres);
            var (side, over) = Axes(way);
            const float Corner = (float)(ClearMetres / AsideMetres);
            return !isIn(at) && IsClear(at, side) && IsClear(at, over) && IsClear(at, way * (float)AsideMetres) && IsClear(at, (side + over) * Corner) && IsClear(at, (side - over) * Corner);
        }

        private bool IsClear(Vector3 at, Vector3 by) => sight(at, at + by) >= 1 && sight(at, at - by) >= 1;

        // To the side of the way, and over it, as far as it keeps from what is there.
        private (Vector3 Side, Vector3 Over) Axes(Vector3 way)
        {
            var side = Vector3.Normalize(Vector3.Cross(back == Vector3.Zero ? Vector3.UnitX : back, Vector3.UnitY));
            return (side * (float)AsideMetres, Vector3.Normalize(Vector3.Cross(side, way)) * (float)AsideMetres);
        }

        // How far it is free past the thing that is in the way there, if that is thin: on both sides of it, and those are near each other. Otherwise 0.
        private double Past(Vector3 way, Vector3 from, Vector3 aside, double room)
        {
            var (one, metres) = Beside(way, from, aside, room);
            if (one >= ThinSteps)
            {
                return 0;
            }

            var (other, others) = Beside(way, from, -aside, room);
            return one + other <= ThinSteps ? Math.Min(metres, others) : 0;
        }

        // After how many steps to the side it is free farther than there, and how far.
        private (int Steps, double Metres) Beside(Vector3 way, Vector3 from, Vector3 aside, double room)
        {
            for (var i = 1; i < ThinSteps; i++)
            {
                var free = Free(way, from + (aside * i), 0);
                if (free > room + Farther)
                {
                    return (i, free);
                }
            }

            return (ThinSteps, 0);
        }

        // How far it is free from beside the head, or as far as is said where that is not free itself.
        private double Free(Vector3 way, Vector3 aside, double orElse)
        {
            if (aside != Vector3.Zero && sight(head, head + aside) < 1)
            {
                return orElse;
            }

            var far = Metres + CameraReach.KeepsMetres;
            var free = sight(head + aside, head + aside + (way * (float)far));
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
