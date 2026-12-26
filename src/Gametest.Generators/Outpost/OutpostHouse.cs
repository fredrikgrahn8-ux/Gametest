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

    /// <summary>
    /// The four walls of a house that a machine has laid in one go, from below the ground up: its corners are as round as was said when it was begun, and so are the corners of its holes.
    /// </summary>
    public void Printed(float holeRound = 0.16f)
    {
        var low = Enum.GetValues<OutpostSide>().Min(LowestAt);
        // It is all of one stuff, and U goes on round it from side to side: what grows and runs on it knows of no corner.
        shell.Coat = shell.Chance(5);
        var gone = 0f;
        for (var i = 0; i < 4; i++)
        {
            var side = (OutpostSide)(3 * i % 4);
            var (foot, way, length) = At(side);
            var @out = Vector3.Cross(way, Vector3.UnitY);
            OutpostHole[] open = [.. Of(side)];
            shell.Wall(foot + (way * round) + (Vector3.UnitY * low), way, (length - (2 * round), high - low, 0), (OutpostStuff.Printed, OutpostStuff.Printed), [.. open.Select(h => h with { Along = h.Along - round, Up = h.Up - low })], gone);
            foreach (var hole in open)
            {
                shell.Hollow(foot + (way * hole.Along) + (Vector3.UnitY * hole.Up), way, @out, new Vector2(hole.Wide, hole.High), holeRound, thick, OutpostStuff.Printed);
            }

            gone += length - (2 * round);
            var (next, nextWay, _) = At((OutpostSide)(((int)side + 3) % 4));
            shell.RoundCorner(next, (way, nextWay), round, (low, high), OutpostStuff.Printed, gone);
            gone += round * MathF.PI / 2;
        }

        shell.Coat = -1;
        Footing(0, OutpostSide.South, OutpostSide.East, OutpostSide.North, OutpostSide.West);
    }

    /// <summary>
    /// What it stands on, as far as one sees it: a low kerb that was cast round it by hand, in lengths, each as high as the ground there asks for; at its doors there is none.
    /// </summary>
    /// <param name="spared">How much of each side's two ends has none, in metres.</param>
    /// <param name="sides">The sides that have one.</param>
    public void Footing(float spared, params ReadOnlySpan<OutpostSide> sides)
    {
        if (shell.Level > 1)
        {
            return;
        }

        const float stands = 0.15f;
        var past = spared > 0 ? 0 : stands;
        foreach (var side in sides)
        {
            var (foot, way, whole) = At(side);
            var length = whole - (2 * spared);
            var @out = Vector3.Cross(way, Vector3.UnitY);
            var count = (int)MathF.Ceiling(length / (shell.IsFine ? 1.7f : 3.4f));
            for (var i = 0; i < count; i++)
            {
                var (from, to) = (spared + (length * i / count) - (i == 0 ? past : 0), spared + (length * (i + 1) / count) + (i == count - 1 ? past : -0.012f));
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
}
