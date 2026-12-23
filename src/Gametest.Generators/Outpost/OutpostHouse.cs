using System.Numerics;

namespace Gametest.Generators;

/// <summary>A side of a house.</summary>
internal enum OutpostSide
{
    /// <summary>Toward the south.</summary>
    South,

    /// <summary>Toward the east.</summary>
    East,

    /// <summary>Toward the north.</summary>
    North,

    /// <summary>Toward the west.</summary>
    West,
}

/// <summary>
/// A house with four walls round a plot of the plan, from its floor up: the walls with their holes, the ground wall under them, gables, and what sits in the holes. Its own metres go from the plot's
/// south-west corner at its floor: x east, y up and z north.
/// </summary>
internal sealed class OutpostHouse
{
    private const float CornerEdge = 0.03f;

    private readonly OutpostShell shell;
    private readonly float high;
    private readonly float thick;
    private readonly Dictionary<OutpostSide, List<OutpostHole>> holes = [];

    /// <summary>A house on this plot, whose walls are so high and so thick.</summary>
    public OutpostHouse(OutpostShell shell, OutpostPlot plot, float high, float thick)
    {
        (this.shell, this.high, this.thick) = (shell, high, thick);
        (Wide, Deep) = (plot.On.WideCm / 100f, plot.On.DeepCm / 100f);
        Floor = shell.GroundAt(plot.AtXCm / 100.0, plot.AtZCm / 100.0) + 0.06f;
        Corner = new Vector3(plot.On.WestCm / 100f, Floor, plot.On.SouthCm / 100f);
        shell.Frame = Matrix4x4.CreateTranslation(Corner);
    }

    /// <summary>From west to east.</summary>
    public float Wide { get; }

    /// <summary>From south to north.</summary>
    public float Deep { get; }

    /// <summary>How high its floor is.</summary>
    public float Floor { get; }

    /// <summary>Its south-west corner at its floor.</summary>
    public Vector3 Corner { get; }

    /// <summary>A hole in a side, whose middle is so far from the plot's west or south end.</summary>
    public void Hole(OutpostSide side, float middle, float up, float wide, float tall)
    {
        if (!holes.TryGetValue(side, out var all))
        {
            holes[side] = all = [];
        }

        var isBackward = side is OutpostSide.South or OutpostSide.East;
        var length = side is OutpostSide.South or OutpostSide.North ? Wide : Deep;
        all.Add(new OutpostHole((isBackward ? length - middle : middle) - (wide / 2), up, wide, tall));
    }

    /// <summary>The four walls, and the ground wall down into the earth below them.</summary>
    /// <param name="stuff">What they are made of.</param>
    /// <param name="inner">And within; null when nobody sees it.</param>
    /// <param name="footHigh">How high the ground wall goes over the floor.</param>
    /// <param name="footOut">How far it stands out.</param>
    public void Walls(OutpostStuff stuff, OutpostStuff? inner, float footHigh = 0.25f, float footOut = 0.05f)
    {
        foreach (var side in Enum.GetValues<OutpostSide>())
        {
            var (foot, way, length) = At(side);
            shell.Wall(foot + (way * CornerEdge), way, length - (2 * CornerEdge), high, inner is null ? 0 : thick, stuff, inner ?? stuff, [.. Of(side).Select(h => h with { Along = h.Along - CornerEdge })], CornerEdge + (side is OutpostSide.East or OutpostSide.West ? 3 : 0));
            if (inner is null)
            {
                foreach (var hole in Of(side))
                {
                    Reveal(foot, way, hole, stuff);
                }
            }

            // The corner to the side that begins where this ends: a strip that turns the light.
            var (next, nextWay, _) = At((OutpostSide)(((int)side + 3) % 4));
            Strip(next, way, nextWay, stuff);
            Foot(side, footHigh, footOut);
        }
    }

    /// <summary>The upper end of a house under its roof, from the walls' tops to the ridge.</summary>
    /// <param name="side">Which.</param>
    /// <param name="ridge">How high the ridge is over the floor.</param>
    /// <param name="stuff">What it is made of.</param>
    /// <param name="ridgeAt">How far along it from the west or the south the ridge is; the middle when it is not said.</param>
    /// <param name="hole">A window or a door in it: how far from the west or the south its middle is, how high up, how wide and how high.</param>
    /// <param name="ends">How high it is over the walls at its west or south end and at its other: nothing when it is not said.</param>
    public void Gable(OutpostSide side, float ridge, OutpostStuff stuff, float? ridgeAt = null, (float Middle, float Up, float Wide, float High)? hole = null, (float First, float Last) ends = default)
    {
        var (foot, way, length) = At(side);
        var peak = side is OutpostSide.South or OutpostSide.East ? length - (ridgeAt ?? (length / 2)) : ridgeAt ?? (length / 2);
        var @out = Vector3.Cross(way, Vector3.UnitY);
        var (start, end) = side is OutpostSide.South or OutpostSide.East ? (high + ends.Last, high + ends.First) : (high + ends.First, high + ends.Last);
        float Top(float along) => along < peak ? start + ((ridge - start) * along / peak) : peak >= length ? ridge : end + ((ridge - end) * (length - along) / (length - peak));
        Vector3 On(float along, float up) => foot + (way * along) + (Vector3.UnitY * up);
        var isBoards = stuff == OutpostStuff.Timber;
        List<float> cuts = [0, peak, length];
        var (left, right) = (0f, 0f);
        if (hole is { } h)
        {
            var middle = side is OutpostSide.South or OutpostSide.East ? length - h.Middle : h.Middle;
            (left, right) = (middle - (h.Wide / 2), middle + (h.Wide / 2));
            cuts.AddRange([left, right]);
        }

        cuts = [.. cuts.Distinct().Order()];
        var own = shell.Chance(4);
        for (var i = 0; i + 1 < cuts.Count; i++)
        {
            var (a, b) = (cuts[i], cuts[i + 1]);
            if (hole is { } hollow && a > left - 1e-4f && b < right + 1e-4f)
            {
                Boards(a, b, _ => high, _ => hollow.Up);
                Boards(a, b, _ => hollow.Up + hollow.High, Top);
            }
            else
            {
                Boards(a, b, _ => high, Top);
            }
        }

        if (hole is { } open)
        {
            Reveal(foot, way, new OutpostHole(left, open.Up, open.Wide, open.High), stuff);
        }

        // A board over each joint: so the wall has a depth of its own.
        for (var at = 0.18f; isBoards && shell.IsFine && at < length - 0.1f; at += 0.36f)
        {
            var low = high;
            if (hole is { } gap && at > left - 0.05f && at < right + 0.05f)
            {
                Batten(at, high, gap.Up - 0.08f);
                low = gap.Up + gap.High + 0.08f;
            }

            Batten(at, low, Top(at) - 0.05f);
        }

        void Batten(float at, float from, float to)
        {
            if (to - from > 0.05f)
            {
                var foot_ = On(at, from) + (0.011f * @out);
                shell.Beam(foot_, foot_ + (Vector3.UnitY * (to - from)), 0.055f, 0.022f, OutpostStuff.Beam, 0.004f, @out);
            }
        }

        void Boards(float a, float b, Func<float, float> low, Func<float, float> top)
        {
            var corners = new List<Vector3> { On(a, low(a)), On(b, low(b)) };
            if (top(b) - low(b) > 1e-3f)
            {
                corners.Add(On(b, top(b)));
            }

            if (top(a) - low(a) > 1e-3f)
            {
                corners.Add(On(a, top(a)));
            }

            if (corners.Count > 2)
            {
                shell.Flat([.. corners], stuff, new Vector2(a, low(a)), 0, own, isBoards ? Vector3.UnitY : way);
            }
        }
    }

    /// <summary>A side's left end as one sees it from outside, which way it goes, and how long it is.</summary>
    public (Vector3 Foot, Vector3 Way, float Length) At(OutpostSide side) => side switch
    {
        OutpostSide.South => (new(Wide, 0, 0), -Vector3.UnitX, Wide),
        OutpostSide.East => (new(Wide, 0, Deep), -Vector3.UnitZ, Deep),
        OutpostSide.North => (new(0, 0, Deep), Vector3.UnitX, Wide),
        _ => (Vector3.Zero, Vector3.UnitZ, Deep),
    };

    /// <summary>
    /// The frame of what sits in a hole or on a side: x along the side as one sees it from outside, from the middle that was given, y up from the floor, and z out of the wall.
    /// </summary>
    public Matrix4x4 On(OutpostSide side, float middle)
    {
        var (foot, way, length) = At(side);
        var at = foot + (way * (side is OutpostSide.South or OutpostSide.East ? length - middle : middle));
        var @out = Vector3.Cross(way, Vector3.UnitY);
        return new Matrix4x4(way.X, way.Y, way.Z, 0, 0, 1, 0, 0, @out.X, @out.Y, @out.Z, 0, at.X, at.Y, at.Z, 1) * Matrix4x4.CreateTranslation(Corner);
    }

    private List<OutpostHole> Of(OutpostSide side) => holes.TryGetValue(side, out var all) ? all : [];

    /// <summary>The four sides of a hole in a wall that has no inner side.</summary>
    private void Reveal(Vector3 foot, Vector3 way, OutpostHole hole, OutpostStuff stuff)
    {
        var @in = -Vector3.Cross(way, Vector3.UnitY) * thick;
        var (a, b, c) = (foot + (way * hole.Along) + (Vector3.UnitY * hole.Up), way * hole.Wide, Vector3.UnitY * hole.High);
        shell.Flat([a, a + b, a + b + @in, a + @in], stuff, runs: 1);
        shell.Flat([a + c + b, a + c, a + c + @in, a + c + b + @in], stuff, runs: 1);
        shell.Flat([a, a + @in, a + @in + c, a + c], stuff, runs: 0.3f);
        shell.Flat([a + b + @in, a + b, a + b + c, a + b + c + @in], stuff, runs: 0.3f);
    }

    private void Strip(Vector3 corner, Vector3 way, Vector3 next, OutpostStuff stuff)
    {
        var (out_, nextOut) = (Vector3.Cross(way, Vector3.UnitY), Vector3.Cross(next, Vector3.UnitY));
        var (a, b) = (corner - (way * CornerEdge), corner + (next * CornerEdge));
        var own = shell.Chance(5);
        var first = shell.Point(a, out_, way, default, stuff, own, high);
        shell.Point(b, nextOut, next, new Vector2(CornerEdge, 0), stuff, own, high);
        shell.Point(b + (Vector3.UnitY * high), nextOut, next, new Vector2(CornerEdge, high), stuff, own, 0);
        shell.Point(a + (Vector3.UnitY * high), out_, way, new Vector2(0, high), stuff, own, 0);
        shell.Four(first, first + 1, first + 2, first + 3, false);
    }

    /// <summary>The ground wall under one side: down below the ground wherever that is, and no higher at a door.</summary>
    private void Foot(OutpostSide side, float up, float @out)
    {
        var (foot, way, length) = At(side);
        var low = -1f;
        for (var at = 0f; at <= length; at += 0.5f)
        {
            var here = Corner + foot + (way * at);
            low = Math.Min(low, shell.GroundAt(here.X, here.Z) - Floor - 0.4f);
        }

        // Where a door goes down to the floor there is none of it over that.
        var doors = Of(side).Where(h => h.Up < up).OrderBy(h => h.Along).ToArray();
        var from = -@out;
        var off = Vector3.Cross(way, Vector3.UnitY) * @out;
        foreach (var door in doors.Append(new OutpostHole(length + @out, 0, 0, 0)))
        {
            Piece(from, door.Along, up);
            if (door.Wide > 0)
            {
                Piece(door.Along, door.Along + door.Wide, 0);
            }

            from = door.Along + door.Wide;
        }

        void Piece(float a, float b, float top)
        {
            var (start, end) = (foot + (way * a), foot + (way * b));
            var least = Vector3.Min(Vector3.Min(start, end), Vector3.Min(start + off, end + off));
            var most = Vector3.Max(Vector3.Max(start, end), Vector3.Max(start + off, end + off));
            shell.Box(least with { Y = low }, most with { Y = top }, OutpostStuff.Cast, 0.02f);
        }
    }
}
