using System.Numerics;

namespace Gametest.Generators;

/// <summary>
/// Stones of the highland place: one that frost has split off and wind and ice have rounded, and a block of the red rock as it breaks along its layers. Each about its own
/// middle and about one metre from there to its sides, in the shape that its number gives. Both are closed.
/// </summary>
public static class HighlandStone
{
    /// <summary>The number of shapes that are told apart; a further number gives one of them again.</summary>
    public const int Shapes = 12;

    // The twelve corners of a body of twenty equal triangles, before they are drawn out to the sphere.
    private const double Golden = 1.6180339887498949;

    private static readonly Vec[] Corners =
    [
        new(-1, Golden, 0), new(1, Golden, 0), new(-1, -Golden, 0), new(1, -Golden, 0), new(0, -1, Golden), new(0, 1, Golden),
        new(0, -1, -Golden), new(0, 1, -Golden), new(Golden, 0, -1), new(Golden, 0, 1), new(-Golden, 0, -1), new(-Golden, 0, 1),
    ];

    private static readonly int[] Sides =
    [
        0, 11, 5, 0, 5, 1, 0, 1, 7, 0, 7, 10, 0, 10, 11, 1, 5, 9, 5, 11, 4, 11, 10, 2, 10, 7, 6, 7, 1, 8,
        3, 9, 4, 3, 4, 2, 3, 2, 6, 3, 6, 8, 3, 8, 9, 4, 9, 5, 2, 4, 11, 6, 2, 10, 8, 6, 7, 9, 8, 1,
    ];

    /// <summary>A rounded stone with flat sides: each time finer has four times as many triangles as the last, from twenty.</summary>
    public static Mesh Rounded(int shape, int finer)
    {
        var planes = Planes(shape % Shapes);
        var ways = Corners.Select(c => c.Unit()).ToList();
        int[] triangles = Sides;
        for (var i = 0; i < finer; i++)
        {
            triangles = Split(ways, triangles);
        }

        var builder = new MeshBuilder();
        foreach (var way in ways)
        {
            var at = way * Reach(way, planes);
            // The side's lean from two points close by.
            var across = Math.Abs(way.Y) < 0.9 ? new Vec(0, 1, 0).Cross(way).Unit() : new Vec(1, 0, 0).Cross(way).Unit();
            var over = way.Cross(across);
            var (a, b) = ((way + (across * 0.06)).Unit(), (way + (over * 0.06)).Unit());
            var (c, d) = ((way - (across * 0.06)).Unit(), (way - (over * 0.06)).Unit());
            var normal = ((a * Reach(a, planes)) - (c * Reach(c, planes))).Cross((b * Reach(b, planes)) - (d * Reach(d, planes))).Unit();
            builder.Vertex((float)at.X, (float)at.Y, (float)at.Z, (float)normal.X, (float)normal.Y, (float)normal.Z);
        }

        for (var t = 0; t < triangles.Length; t += 3)
        {
            builder.Triangle(triangles[t], triangles[t + 1], triangles[t + 2]);
        }

        return builder.Build();
    }

    /// <summary>A block with broken edges and no right angle, half a metre from its middle to each side.</summary>
    /// <param name="shape">Its number of chance.</param>
    /// <param name="edge">How broad its edges are broken, along x, y and z, in shares of its own sides.</param>
    public static Mesh Block(int shape, Vector3 edge)
    {
        var corners = new Vec[8];
        for (var i = 0; i < 8; i++)
        {
            double Off(int axis) => 0.16 * (Chance((i * 3) + axis, shape) - 0.5);
            corners[i] = new Vec(((i & 1) == 0 ? -0.5 : 0.5) + Off(0), ((i & 2) == 0 ? -0.5 : 0.5) + (0.6 * Off(1)), ((i & 4) == 0 ? -0.5 : 0.5) + Off(2));
        }

        double[] broken = [edge.X, edge.Y, edge.Z];
        var builder = new MeshBuilder();
        // Each corner has a point on each of its three sides, drawn in from the two edges there.
        var points = new int[8, 3];
        var at = new List<Vec>();
        for (var axis = 0; axis < 3; axis++)
        {
            var (one, other) = ((axis + 1) % 3, (axis + 2) % 3);
            for (var up = 0; up < 2; up++)
            {
                var side = new Vec[4];
                int[] of = [.. new[] { (0, 0), (1, 0), (1, 1), (0, 1) }.Select(p => (up << axis) | (p.Item1 << one) | (p.Item2 << other))];
                for (var k = 0; k < 4; k++)
                {
                    var here = corners[of[k]];
                    side[k] = here + ((corners[of[k] ^ (1 << one)] - here) * broken[one]) + ((corners[of[k] ^ (1 << other)] - here) * broken[other]);
                }

                var normal = (side[2] - side[0]).Cross(side[3] - side[1]).Unit() * (up == 1 ? 1 : -1);
                for (var k = 0; k < 4; k++)
                {
                    at.Add(side[k]);
                    points[of[k], axis] = builder.Vertex((float)side[k].X, (float)side[k].Y, (float)side[k].Z, (float)normal.X, (float)normal.Y, (float)normal.Z);
                }

                Quad(points[of[0], axis], points[of[1], axis], points[of[2], axis], points[of[3], axis]);
            }
        }

        for (var axis = 0; axis < 3; axis++)
        {
            // The edges that run along this axis, between the two sides that meet there.
            var (one, other) = ((axis + 1) % 3, (axis + 2) % 3);
            for (var k = 0; k < 4; k++)
            {
                var from = ((k & 1) << one) | ((k >> 1) << other);
                var to = from | (1 << axis);
                Quad(points[from, one], points[to, one], points[to, other], points[from, other]);
            }
        }

        for (var i = 0; i < 8; i++)
        {
            Outwards(points[i, 0], points[i, 1], points[i, 2]);
        }

        return builder.Build();

        void Quad(int a, int b, int c, int d)
        {
            Outwards(a, b, c);
            Outwards(a, c, d);
        }

        // It is round about its middle, so outwards is away from there.
        void Outwards(int a, int b, int c)
        {
            var isOut = (at[b] - at[a]).Cross(at[c] - at[a]).Dot(at[a] + at[b] + at[c]) > 0;
            builder.Triangle(a, isOut ? b : c, isOut ? c : b);
        }
    }

    /// <summary>A mass of bedded rock in its own measures: a box whose sides are none of them quite even, with corners and edges that have broken off.</summary>
    /// <param name="shape">Its number of chance.</param>
    /// <param name="size">Its measures, in metres.</param>
    /// <param name="cells">How many pieces each of its sides is divided into, along either way.</param>
    public static Mesh Crag(int shape, Vector3 size, int cells)
    {
        var half = new Vec(size.X / 2, size.Y / 2, size.Z / 2);
        var planes = new List<(Vec Way, double Out)>();
        foreach (var (axis, i) in new Vec[] { new(1, 0, 0), new(-1, 0, 0), new(0, 1, 0), new(0, -1, 0), new(0, 0, 1), new(0, 0, -1) }.Select((a, i) => (a, i)))
        {
            // The beds' own sides stay nearly level.
            var off = i is 2 or 3 ? 0.1 : 0.3;
            var way = (axis + new Vec(off * (Chance(4 * i, shape) - 0.5), off * (Chance((4 * i) + 1, shape) - 0.5), off * (Chance((4 * i) + 2, shape) - 0.5))).Unit();
            planes.Add((way, Math.Abs(axis.X) * half.X + Math.Abs(axis.Y) * half.Y + Math.Abs(axis.Z) * half.Z));
        }

        for (var i = 0; i < 9; i++)
        {
            double Side(int row) => Chance(30 + (4 * i) + row, shape) - 0.5;
            var way = new Vec(Side(0), 0.8 * Side(1), Side(2)).Unit();
            var corner = Math.Abs(way.X) * half.X + Math.Abs(way.Y) * half.Y + Math.Abs(way.Z) * half.Z;
            planes.Add((way, corner * (0.72 + (0.24 * Chance(33 + (4 * i), shape)))));
        }

        (Vec Way, double Out)[] all = [.. planes];
        var builder = new MeshBuilder();
        var points = new Dictionary<(int, int, int), int>();
        // Closer to the edges the points lie closer.
        double Along(int i)
        {
            var t = (2.0 * i / cells) - 1;
            return Math.Sign(t) * Math.Sqrt(Math.Abs(t));
        }

        int Point(int i, int j, int k)
        {
            if (!points.TryGetValue((i, j, k), out var index))
            {
                var way = new Vec(Along(i) * half.X, Along(j) * half.Y, Along(k) * half.Z);
                var step = 0.02 * way.Length();
                var away = way.Unit();
                var across = Math.Abs(away.Y) < 0.9 ? new Vec(0, 1, 0).Cross(away).Unit() : new Vec(1, 0, 0).Cross(away).Unit();
                var over = away.Cross(across);
                Vec At(Vec to) => to * Reach(to, all);
                var normal = (At(way + (across * step)) - At(way - (across * step))).Cross(At(way + (over * step)) - At(way - (over * step))).Unit();
                var at = At(way);
                points[(i, j, k)] = index = builder.Vertex((float)at.X, (float)at.Y, (float)at.Z, (float)normal.X, (float)normal.Y, (float)normal.Z);
            }

            return index;
        }

        for (var a = 0; a < cells; a++)
        {
            for (var b = 0; b < cells; b++)
            {
                Two(Point(0, a, b), Point(0, a, b + 1), Point(0, a + 1, b + 1), Point(0, a + 1, b));
                Two(Point(cells, a, b), Point(cells, a + 1, b), Point(cells, a + 1, b + 1), Point(cells, a, b + 1));
                Two(Point(a, 0, b), Point(a + 1, 0, b), Point(a + 1, 0, b + 1), Point(a, 0, b + 1));
                Two(Point(a, cells, b), Point(a, cells, b + 1), Point(a + 1, cells, b + 1), Point(a + 1, cells, b));
                Two(Point(a, b, 0), Point(a, b + 1, 0), Point(a + 1, b + 1, 0), Point(a + 1, b, 0));
                Two(Point(a, b, cells), Point(a + 1, b, cells), Point(a + 1, b + 1, cells), Point(a, b + 1, cells));
            }
        }

        return builder.Build();

        void Two(int a, int b, int c, int d)
        {
            builder.Triangle(a, b, c);
            builder.Triangle(a, c, d);
        }
    }

    /// <summary>A number from 0 to 1 for a place in a row and a seed: PCG's, as in <see cref="WearNoise"/>.</summary>
    internal static double Chance(int number, int seed)
    {
        var state = (((uint)number + ((uint)seed * 0x9E3779B9u)) * 747796405u) + 2891336453u;
        var word = ((state >> (int)((state >> 28) + 4)) ^ state) * 277803737u;
        return ((word >> 22) ^ word) / (double)uint.MaxValue;
    }

    private static (Vec Way, double Out)[] Planes(int shape) =>
    [
        .. Enumerable.Range(0, 13).Select(i =>
        {
            // Spread evenly over the sphere, and then moved each its own way.
            var y = 1 - ((2 * i + 1) / 13.0);
            var (sin, cos) = Math.SinCos(2.399963 * i);
            var level = Math.Sqrt(1 - (y * y));
            var moved = new Vec((level * cos) + (0.9 * (Chance(4 * i, shape) - 0.5)), y + (0.9 * (Chance((4 * i) + 1, shape) - 0.5)), (level * sin) + (0.9 * (Chance((4 * i) + 2, shape) - 0.5)));
            return (moved.Unit(), 0.68 + (0.3 * Chance((4 * i) + 3, shape)));
        }),
    ];

    /// <summary>How far out the stone goes along a way: to the nearest of its planes, rounded where two meet.</summary>
    private static double Reach(Vec way, (Vec Way, double Out)[] planes)
    {
        var sum = 0.0;
        foreach (var (normal, far) in planes)
        {
            var near = Math.Max(way.Dot(normal), 0) / far;
            // To the sixteenth, so that all but the nearest are as good as nothing.
            var two = near * near;
            var four = two * two;
            var eight = four * four;
            sum += eight * eight;
        }

        return 1 / Math.Sqrt(Math.Sqrt(Math.Sqrt(Math.Sqrt(sum))));
    }

    private static int[] Split(List<Vec> ways, int[] triangles)
    {
        var halves = new Dictionary<(int, int), int>();
        int Half(int a, int b)
        {
            var key = (Math.Min(a, b), Math.Max(a, b));
            if (!halves.TryGetValue(key, out var index))
            {
                (index, halves[key]) = (ways.Count, ways.Count);
                ways.Add((ways[a] + ways[b]).Unit());
            }

            return index;
        }

        var finer = new List<int>();
        for (var t = 0; t < triangles.Length; t += 3)
        {
            var (a, b, c) = (triangles[t], triangles[t + 1], triangles[t + 2]);
            var (ab, bc, ca) = (Half(a, b), Half(b, c), Half(c, a));
            finer.AddRange([a, ab, ca, b, bc, ab, c, ca, bc, ab, bc, ca]);
        }

        return [.. finer];
    }
}
