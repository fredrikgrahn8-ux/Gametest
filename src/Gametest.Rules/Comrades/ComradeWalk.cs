using Gametest.Logic;
using Gametest.Logic.Things;

namespace Gametest.Rules;

/// <summary>
/// How the player of a test match's other window walks after the one that is played: along the way that one went, a little
/// to its side, some metres behind, at the pace it had there or has now, whichever is the slower, and at the speed its own
/// load leaves it. It only says which way the window's own player is to walk, as its keys would: the ground, the solid things
/// and the server stop it as they stop anyone. Not thread-safe; it reads no clock.
/// <para>
/// It exists because docs/ai-handover.md, section 7, says that if playing alone at one machine is a chore, that is mended
/// before any feature: without it one person walks every way twice.
/// </para>
/// The figures are the AI's first of 23 December 2026.
/// </summary>
public sealed class ComradeWalk
{
    /// <summary>It stops this many metres behind, along the way.</summary>
    public const double KeepsMetres = 4;

    /// <summary>Standing, it sets off again when it is this many metres behind.</summary>
    public const double SetsOffMetres = 4.8;

    /// <summary>It walks this many metres to the right of the way.</summary>
    public const double AsideMetres = 1.3;

    /// <summary>With no headway for this long it cannot get there, and stops for good.</summary>
    public const long GivesUpMs = 11_000;

    // The way is kept as places a metre apart; within NearMetres of one, it is behind.
    private const double CrumbMetres = 1;
    private const double NearMetres = 1.8;
    private const double HeadwayMetres = 0.5;
    private const int MostCrumbs = 4_000;

    // With no headway: from the first of these it walks in the very steps of the one it follows, from the second well to the
    // right, from the third straight on again, from the fourth well to the left for longer, and from the fifth straight on.
    private static readonly (long FromMs, double Aside, double Turned)[] Tries =
    [
        (0, AsideMetres, 0), (1_200, 0, 0), (2_400, 0, 75), (4_400, 0, 0), (5_400, 0, -75), (9_400, 0, 0),
    ];

    private readonly List<(double X, double Z, Pace Pace)> way = [];
    private (double X, double Z) leader;
    private Pace leads;
    private Pace lastPace = Pace.Walk;
    private bool stands;
    private double nearest = double.MaxValue;
    private long? headwayAtMs;

    /// <summary>Whether it comes along.</summary>
    public bool Comes { get; private set; }

    /// <summary>Whether it stopped because it could not get there.</summary>
    public bool CannotReach { get; private set; }

    /// <summary>How many metres it was from the one it follows, straight over the ground, at the last <see cref="Step"/>.</summary>
    public double MetresBehind { get; private set; }

    /// <summary>It comes along from now, by the places <see cref="Lead"/> gives.</summary>
    public void Come()
    {
        Stay();
        way.Clear();
        (Comes, CannotReach, leads, lastPace) = (true, false, Pace.Still, Pace.Walk);
    }

    /// <summary>It stays where it is.</summary>
    public void Stay() => (Comes, stands, nearest, headwayAtMs) = (false, false, double.MaxValue, null);

    /// <summary>Where the one it follows is now, and at what pace.</summary>
    /// <param name="x">Its x, in metres.</param>
    /// <param name="z">Its z, in metres.</param>
    /// <param name="pace">Its pace.</param>
    public void Lead(double x, double z, Pace pace)
    {
        leader = (x, z);
        leads = pace;
        lastPace = pace == Pace.Still ? lastPace : pace;
        if (way.Count > 0 && Apart(way[^1].X, way[^1].Z, x, z) < CrumbMetres)
        {
            return;
        }

        way.Add((x, z, lastPace));
        if (way.Count > MostCrumbs)
        {
            way.RemoveAt(0);
        }
    }

    /// <summary>Which way to walk now.</summary>
    /// <param name="x">Its own x, in metres.</param>
    /// <param name="z">Its own z, in metres.</param>
    /// <param name="carriedG">What it carries, in grams.</param>
    /// <param name="nowMs">The time, in milliseconds; never less than before.</param>
    /// <returns>The velocity on the ground, x and z in metres a second; zero when it stands.</returns>
    public (double X, double Z) Step(double x, double z, int carriedG, long nowMs)
    {
        if (!Comes || way.Count == 0)
        {
            return (0, 0);
        }

        LeaveBehind(x, z);
        MetresBehind = Apart(x, z, leader.X, leader.Z);
        stands = Left(x, z) <= (stands ? SetsOffMetres : KeepsMetres);
        if (stands)
        {
            (nearest, headwayAtMs) = (double.MaxValue, null);
            return (0, 0);
        }

        var goal = way.Count > 1 ? (way[0].X, way[0].Z) : leader;
        var without = WithoutHeadway(Apart(x, z, goal.Item1, goal.Item2), nowMs);
        if (without >= GivesUpMs)
        {
            Stay();
            CannotReach = true;
            return (0, 0);
        }

        var (_, aside, turned) = Tries.Last(t => without >= t.FromMs);
        return Towards(x, z, goal, aside, turned, SpeedOf(carriedG));
    }

    /// <summary>A heading turned towards the way walked, at most half a turn a second.</summary>
    /// <param name="heading">The heading now, in degrees.</param>
    /// <param name="step">The velocity from <see cref="Step"/>.</param>
    /// <param name="seconds">The time since the last turn.</param>
    /// <returns>The new heading, from 0 to 360 degrees; the same when it stands.</returns>
    public static double Turned(double heading, (double X, double Z) step, double seconds)
    {
        if (Math.Abs(step.X) + Math.Abs(step.Z) < 0.01)
        {
            return heading;
        }

        // Heading h faces (sin h, -cos h) on the ground.
        var wanted = Math.Atan2(step.X, -step.Z) * 180 / Math.PI;
        var off = Math.IEEERemainder(wanted - heading, 360);
        var most = 180 * seconds;
        var turned = (heading + Math.Clamp(off, -most, most)) % 360;
        return turned < 0 ? turned + 360 : turned;
    }

    private static double Apart(double x1, double z1, double x2, double z2) => Math.Sqrt(((x1 - x2) * (x1 - x2)) + ((z1 - z2) * (z1 - z2)));

    private (double X, double Z) Towards(double x, double z, (double X, double Z) goal, double aside, double turned, double speed)
    {
        // The way's own direction at the goal, whose right is where it walks beside it.
        var next = way.Count > 2 ? (way[1].X, way[1].Z) : leader;
        var (alongX, alongZ) = (next.Item1 - goal.X, next.Item2 - goal.Z);
        var along = Math.Sqrt((alongX * alongX) + (alongZ * alongZ));
        if (along > 0.1)
        {
            goal = (goal.X - (alongZ / along * aside), goal.Z + (alongX / along * aside));
        }

        var (dx, dz) = (goal.X - x, goal.Z - z);
        var far = Math.Sqrt((dx * dx) + (dz * dz));
        if (far < 0.01)
        {
            return (0, 0);
        }

        var (sin, cos) = Math.SinCos(turned * Math.PI / 180);
        return (((dx * cos) - (dz * sin)) / far * speed, ((dx * sin) + (dz * cos)) / far * speed);
    }

    // The slower of the pace the other had at this place and the one it has now; standing, it has none to hurry by.
    private double SpeedOf(int carriedG)
    {
        var there = way[0].Pace;
        var pace = leads == Pace.Still || there < leads ? there : leads;
        var empty = pace switch
        {
            Pace.Creep => FootSpeeds.CreepCmPerSecond,
            Pace.Run => FootSpeeds.RunCmPerSecond,
            _ => FootSpeeds.WalkCmPerSecond,
        };
        return CarriedLoad.SpeedCmPerSecond(empty, carriedG) / 100.0;
    }

    private void LeaveBehind(double x, double z)
    {
        var passed = way.FindLastIndex(c => Apart(c.X, c.Z, x, z) < NearMetres);
        if (passed >= 0 && way.Count > 1)
        {
            way.RemoveRange(0, Math.Min(passed + 1, way.Count - 1));
            (nearest, headwayAtMs) = (double.MaxValue, null);
        }
    }

    private double Left(double x, double z)
    {
        var straight = Apart(x, z, leader.X, leader.Z);
        if (straight <= KeepsMetres || way.Count == 1)
        {
            return straight;
        }

        var left = Apart(x, z, way[0].X, way[0].Z) + Apart(way[^1].X, way[^1].Z, leader.X, leader.Z);
        for (var i = 1; i < way.Count; i++)
        {
            left += Apart(way[i - 1].X, way[i - 1].Z, way[i].X, way[i].Z);
        }

        return left;
    }

    private long WithoutHeadway(double metres, long nowMs)
    {
        if (headwayAtMs is not { } at || metres < nearest - HeadwayMetres)
        {
            (nearest, headwayAtMs) = (metres, nowMs);
            return 0;
        }

        return nowMs - at;
    }
}
