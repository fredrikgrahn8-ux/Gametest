namespace Gametest.Generators;

/// <summary>
/// A piece of rock with nothing but flat sides and sharp edges between them, as frost and its own weight have broken it: a body that is round about its middle in the
/// sense that a line from there meets its surface once. It is cut by planes, and what is left on one side of a cut is again such a piece, so that the pieces of
/// one rock fit each other.
/// </summary>
internal sealed class HighlandFracture
{
    private const double Near = 1e-6;

    private readonly List<Vec[]> sides;

    private HighlandFracture(List<Vec[]> sides) => this.sides = sides;

    /// <summary>The sides, each with its corners in order, counter-clockwise seen from outside.</summary>
    public IReadOnlyList<Vec[]> Sides => sides;

    /// <summary>The middle of its corners.</summary>
    public Vec Middle
    {
        get
        {
            var (sum, count) = (new Vec(0, 0, 0), 0);
            foreach (var corner in sides.SelectMany(s => s))
            {
                (sum, count) = (sum + corner, count + 1);
            }

            return sum * (1.0 / count);
        }
    }

    /// <summary>A box between two corners.</summary>
    public static HighlandFracture Box(Vec least, Vec most)
    {
        Vec At(int i) => new((i & 1) == 0 ? least.X : most.X, (i & 2) == 0 ? least.Y : most.Y, (i & 4) == 0 ? least.Z : most.Z);
        int[][] around = [[0, 4, 6, 2], [1, 3, 7, 5], [0, 1, 5, 4], [2, 6, 7, 3], [0, 2, 3, 1], [4, 5, 7, 6]];
        return new HighlandFracture([.. around.Select(s => s.Select(At).ToArray())]);
    }

    /// <summary>How far it reaches along a way, from the least to the most.</summary>
    public (double From, double To) Along(Vec way)
    {
        var (from, to) = (double.PositiveInfinity, double.NegativeInfinity);
        foreach (var side in sides)
        {
            foreach (var corner in side)
            {
                var at = corner.Dot(way);
                (from, to) = (Math.Min(from, at), Math.Max(to, at));
            }
        }

        return (from, to);
    }

    /// <summary>What is left of it behind a plane, or null when nothing is.</summary>
    /// <param name="way">The way that the plane faces, of length one; what lies that way is taken off.</param>
    /// <param name="at">How far along that way the plane is.</param>
    public HighlandFracture? Behind(Vec way, double at)
    {
        var (left, rim) = (new List<Vec[]>(), new List<(Vec From, Vec To)>());
        foreach (var side in sides)
        {
            var kept = new List<Vec>();
            var (leaves, enters) = ((Vec?)null, (Vec?)null);
            for (var i = 0; i < side.Length; i++)
            {
                var (a, b) = (side[i], side[(i + 1) % side.Length]);
                var (before, after) = (a.Dot(way) - at, b.Dot(way) - at);
                if (before <= Near)
                {
                    kept.Add(a);
                }

                if (before <= Near != after <= Near)
                {
                    // Always reckoned from the same end, so that the two sides that share an edge get the same point.
                    var forth = before < after;
                    var (low, high, from, to) = forth ? (before, after, a, b) : (after, before, b, a);
                    var met = from + ((to - from) * Math.Clamp(low / (low - high), 0, 1));
                    kept.Add(met);
                    if (before <= Near)
                    {
                        leaves = met;
                    }
                    else
                    {
                        enters = met;
                    }
                }
            }

            if (kept.Count > 2)
            {
                left.Add([.. kept]);
            }

            if (leaves is { } o && enters is { } n)
            {
                rim.Add((o, n));
            }
        }

        if (left.Count < 3)
        {
            return null;
        }

        if (rim.Count > 2 && Closed(rim, way) is { } cut)
        {
            left.Add(cut);
        }

        return new HighlandFracture(left);
    }

    /// <summary>It moved.</summary>
    public HighlandFracture Moved(Vec by) => new([.. sides.Select(s => s.Select(c => c + by).ToArray())]);

    /// <summary>Its triangles, each side for itself, so that every edge is sharp: three corners and the way that the side looks.</summary>
    public void AddTo(Action<Vec, Vec, Vec, Vec> triangle)
    {
        foreach (var side in sides)
        {
            // The side's own way, from all of its corners: some may lie very close.
            var way = new Vec(0, 0, 0);
            for (var i = 1; i + 1 < side.Length; i++)
            {
                way += (side[i] - side[0]).Cross(side[i + 1] - side[0]);
            }

            if (way.Length() < 1e-9)
            {
                continue;
            }

            way = way.Unit();
            for (var i = 1; i + 1 < side.Length; i++)
            {
                triangle(side[0], side[i], side[i + 1], way);
            }
        }
    }

    /// <summary>The same as a mesh, each side for itself.</summary>
    public Mesh ToMesh()
    {
        var builder = new MeshBuilder();
        AddTo((a, b, c, way) =>
        {
            int Corner(Vec at) => builder.Vertex((float)at.X, (float)at.Y, (float)at.Z, (float)way.X, (float)way.Y, (float)way.Z);
            var (one, two, three) = (Corner(a), Corner(b), Corner(c));
            builder.Triangle(one, two, three);
        });
        return builder.Build();
    }

    /// <summary>The new side in a cut, from the pieces of its rim: round the middle of them, for it has no hollows.</summary>
    private static Vec[]? Closed(List<(Vec From, Vec To)> rim, Vec way)
    {
        var middle = rim.Aggregate(new Vec(0, 0, 0), (sum, r) => sum + r.From + r.To) * (0.5 / rim.Count);
        var one = (Math.Abs(way.Y) < 0.9 ? new Vec(0, 1, 0) : new Vec(1, 0, 0)).Cross(way).Unit();
        var other = way.Cross(one);
        var corners = rim.SelectMany(r => new[] { r.From, r.To }).Select(p => (Point: p, Turn: Math.Atan2((p - middle).Dot(other), (p - middle).Dot(one)))).OrderBy(p => p.Turn).Select(p => p.Point);
        var side = new List<Vec>();
        foreach (var corner in corners)
        {
            if (side.Count == 0 || (corner - side[^1]).Length() > Near)
            {
                side.Add(corner);
            }
        }

        if (side.Count > 1 && (side[0] - side[^1]).Length() <= Near)
        {
            side.RemoveAt(side.Count - 1);
        }

        return side.Count > 2 ? [.. side] : null;
    }
}
