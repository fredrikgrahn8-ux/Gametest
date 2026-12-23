namespace Gametest.Generators;

/// <summary>
/// Stones of the highland place: one that ice has carried and rounded, and one that has just broken off. Each about its own middle and about one metre from there to its
/// sides, in the shape that its number gives. Both are closed.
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

    /// <summary>A stone that has broken off something larger and lain too short a time to be rounded: flat sides, and sharp edges between them.</summary>
    public static Mesh Broken(int shape)
    {
        var number = shape % Shapes;
        var stone = HighlandFracture.Box(new Vec(-1, -0.8, -0.9), new Vec(1, 0.8, 0.9));
        for (var i = 0; i < 9; i++)
        {
            double Side(int row) => Chance((5 * i) + row, 700 + number) - 0.5;
            var way = new Vec(Side(0), 0.8 * Side(1), Side(2)).Unit();
            var (from, to) = stone.Along(way);
            stone = stone.Behind(way, from + ((to - from) * (0.7 + (0.25 * Chance((5 * i) + 3, 700 + number))))) ?? stone;
        }

        return stone.Moved(stone.Middle * -1).ToMesh();
    }

    /// <summary>A number from 0 to 1 for a place in a row and a seed: PCG's, as in <see cref="WearNoise"/>.</summary>
    internal static double Chance(int number, int seed) => WearNoise.Mixed((uint)number + ((uint)seed * 0x9E3779B9u)) / (double)uint.MaxValue;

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
