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

    // A board's breadth in the picture of the planks.
    private const float BoardWide = 0.3f;

    private readonly OutpostShell shell;
    private readonly float high;
    private readonly float thick;
    private readonly float round;
    private readonly Dictionary<OutpostSide, List<OutpostHole>> holes = [];

    /// <summary>A house on this plot, whose walls are so high and so thick, and whose corners are so round.</summary>
    public OutpostHouse(OutpostShell shell, OutpostPlot plot, float high, float thick, float round = CornerEdge)
    {
        (this.shell, this.high, this.thick, this.round) = (shell, high, thick, round);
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

    /// <summary>
    /// The four walls of a house that a machine has laid in one go, from below the ground up: its corners are as round as was said when it was begun, and so are the corners of its holes.
    /// </summary>
    public void Printed(float holeRound = 0.16f)
    {
        var low = Enum.GetValues<OutpostSide>().Min(LowestAt);
        var own = shell.Chance(5);
        foreach (var side in Enum.GetValues<OutpostSide>())
        {
            var (foot, way, length) = At(side);
            var @out = Vector3.Cross(way, Vector3.UnitY);
            OutpostHole[] open = [.. Of(side)];
            shell.Wall(foot + (way * round) + (Vector3.UnitY * low), way, length - (2 * round), high - low, 0, OutpostStuff.Printed, OutpostStuff.Printed, [.. open.Select(h => h with { Along = h.Along - round, Up = h.Up - low })], round);
            foreach (var hole in open)
            {
                shell.Hollow(foot + (way * hole.Along) + (Vector3.UnitY * hole.Up), way, @out, new Vector2(hole.Wide, hole.High), holeRound, thick, OutpostStuff.Printed);
            }

            var (next, nextWay, _) = At((OutpostSide)(((int)side + 3) % 4));
            shell.RoundCorner(next, way, nextWay, round, (low, high), OutpostStuff.Printed, own);
        }

        Footing(OutpostSide.South, OutpostSide.East, OutpostSide.North, OutpostSide.West);
    }

    /// <summary>
    /// What it stands on, as far as one sees it: a low kerb that was cast round it by hand, in lengths, each as high as the ground there asks for; at its doors there is none.
    /// </summary>
    public void Footing(params ReadOnlySpan<OutpostSide> sides)
    {
        if (shell.Level > 1)
        {
            return;
        }

        const float stands = 0.15f;
        foreach (var side in sides)
        {
            var (foot, way, length) = At(side);
            var @out = Vector3.Cross(way, Vector3.UnitY);
            var count = (int)MathF.Ceiling(length / (shell.IsFine ? 1.7f : 3.4f));
            for (var i = 0; i < count; i++)
            {
                var (from, to) = ((length * i / count) - (i == 0 ? stands : 0), (length * (i + 1) / count) + (i == count - 1 ? stands : -0.012f));
                foreach (var (a, b) in Beside(side, from, to))
                {
                    var (first, last) = (Ground(a), Ground(b));
                    // So much over the ground, and never as high as a knee over where that is lowest.
                    var top = Math.Min(Math.Max(first, last) + 0.13f, Math.Min(first, last) + 0.4f);
                    var before = shell.Frame;
                    shell.Frame = new Matrix4x4(way.X, 0, way.Z, 0, 0, 1, 0, 0, @out.X, 0, @out.Z, 0, foot.X, 0, foot.Z, 1) * before;
                    shell.Box(new(a, Math.Min(first, last) - 0.35f, -0.05f), new(b, top, stands), OutpostStuff.Cast, 0.03f, 0);
                    shell.Frame = before;
                }
            }

            float Ground(float at)
            {
                var there = Corner + foot + (way * at) + (@out * stands);
                return shell.GroundAt(there.X, there.Z) - Floor;
            }
        }
    }

    // What of a length is not before a door, or before anything else that goes down to the floor.
    private List<(float From, float To)> Beside(OutpostSide side, float from, float to)
    {
        List<(float From, float To)> left = [(from, to)];
        foreach (var hole in Of(side).Where(h => h.Up < 0.3f))
        {
            var (west, east) = (hole.Along - 0.1f, hole.Along + hole.Wide + 0.1f);
            left = [.. left.SelectMany(p => new[] { (p.From, To: Math.Min(p.To, west)), (From: Math.Max(p.From, east), p.To) }).Where(p => p.Item2 - p.Item1 > 0.12f).Distinct()];
        }

        return left;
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
        // As one sees it from outside two of the sides run the other way.
        var isBackward = side is OutpostSide.South or OutpostSide.East;
        var peak = ridgeAt ?? (length / 2);
        var line = isBackward
            ? new Rake(foot, way, length, high + ends.Last, ridge, high + ends.First, length - peak)
            : new Rake(foot, way, length, high + ends.First, ridge, high + ends.Last, peak);
        OutpostHole? open = hole is { } h ? new OutpostHole((isBackward ? length - h.Middle : h.Middle) - (h.Wide / 2), h.Up, h.Wide, h.High) : null;
        float[] cuts = [.. new[] { 0, line.Peak, length }.Concat(open is { } o ? [o.Along, o.Along + o.Wide] : []).Distinct().Order()];
        var own = shell.Chance(4);
        for (var i = 0; i + 1 < cuts.Length; i++)
        {
            var (from, to) = (cuts[i], cuts[i + 1]);
            if (open is { } hollow && from > hollow.Along - 1e-4f && to < hollow.Along + hollow.Wide + 1e-4f)
            {
                Boards(line, (from, to), high, _ => hollow.Up, stuff, own);
                Boards(line, (from, to), hollow.Up + hollow.High, line.Top, stuff, own);
            }
            else
            {
                Boards(line, (from, to), high, line.Top, stuff, own);
            }
        }

        if (open is { } reveal)
        {
            Reveal(foot, way, reveal, stuff);
        }

        if (stuff == OutpostStuff.Timber && shell.IsFine)
        {
            Battens(line, open ?? new OutpostHole(-9, 0, 0, 0));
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

    /// <summary>One upright piece of a gable, from a level line up to what is over it.</summary>
    private void Boards(Rake line, (float From, float To) part, float low, Func<float, float> top, OutpostStuff stuff, float own)
    {
        var (from, to) = part;
        List<Vector3> corners = [line.On(from, low), line.On(to, low)];
        corners.AddRange(new[] { to, from }.Where(at => top(at) - low > 1e-3f).Select(at => line.On(at, top(at))));
        if (corners.Count > 2)
        {
            // Boards stand, and the joints of all pieces are where those of the first are.
            var isBoards = stuff == OutpostStuff.Timber;
            shell.Flat([.. corners], stuff, isBoards ? new Vector2(low, -from) : new Vector2(from, low), 0, own, isBoards ? Vector3.UnitY : line.Way);
        }
    }

    /// <summary>A narrow board over each joint, but not over a window: so the wall has a depth of its own.</summary>
    private void Battens(Rake line, OutpostHole hole)
    {
        for (var at = BoardWide; at < line.Length - 0.1f; at += BoardWide)
        {
            var isAtHole = at > hole.Along - 0.05f && at < hole.Along + hole.Wide + 0.05f;
            if (isAtHole)
            {
                Batten(line, at, high, hole.Up - 0.08f);
            }

            Batten(line, at, isAtHole ? hole.Up + hole.High + 0.08f : high, line.Top(at) - 0.05f);
        }
    }

    private void Batten(Rake line, float at, float from, float to)
    {
        if (to - from > 0.05f)
        {
            var @out = Vector3.Cross(line.Way, Vector3.UnitY);
            var foot = line.On(at, from) + (0.011f * @out);
            shell.Beam(foot, foot + (Vector3.UnitY * (to - from)), 0.055f, 0.022f, OutpostStuff.Beam, 0.004f, @out);
        }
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

    /// <summary>How far down a side has to go to be in the ground all along.</summary>
    private float LowestAt(OutpostSide side)
    {
        var (foot, way, length) = At(side);
        var low = -1f;
        for (var at = 0f; at <= length; at += 0.5f)
        {
            var here = Corner + foot + (way * at);
            low = Math.Min(low, shell.GroundAt(here.X, here.Z) - Floor - 0.4f);
        }

        return low;
    }

    /// <summary>The ground wall under one side: down below the ground wherever that is, and no higher at a door.</summary>
    private void Foot(OutpostSide side, float up, float @out)
    {
        var (foot, way, length) = At(side);
        var low = LowestAt(side);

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

    /// <summary>A gable's upper line, from its left end over the ridge to its right.</summary>
    private sealed record Rake(Vector3 Foot, Vector3 Way, float Length, float Start, float Ridge, float End, float Peak)
    {
        /// <summary>How high it is, so far along.</summary>
        public float Top(float along)
        {
            if (along < Peak)
            {
                return Start + ((Ridge - Start) * along / Peak);
            }

            return Peak >= Length ? Ridge : End + ((Ridge - End) * (Length - along) / (Length - Peak));
        }

        /// <summary>A point of the wall.</summary>
        public Vector3 On(float along, float up) => Foot + (Way * along) + (Vector3.UnitY * up);
    }
}
